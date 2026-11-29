"""Concurrent account create/save/load against the real server (AI-written test tool).
Reproduces / verifies the shared-MySqlConnection problem (db-review D1).
Each worker creates one uniquely named test account ("concurrent_<run>_<n>").

  python test_concurrent_save.py --storage mysql --clients 8 --rounds 5
  (mysql mode needs UNITYFIGHT_DB_PASSWORD in the environment)
"""
import argparse
import pathlib
import struct
import socket
import subprocess
import threading
import time

from test_file_roundtrip import ROOT, SERVER, text, take_text

def recv_packet(sock):
    def exact(n):
        data = b""
        while len(data) < n:
            part = sock.recv(n - len(data))
            if not part:
                raise ConnectionError("server closed")
            data += part
        return data
    size, = struct.unpack("<H", exact(2))
    data = exact(size - 2)
    pid, = struct.unpack_from("<H", data)
    return pid, data[2:]

def send(sock, pid, payload):
    sock.sendall(struct.pack("<HH", len(payload) + 4, pid) + payload)

def worker(idx, run_id, rounds, port, barrier, results, created):
    ok = fail = 0
    errors = []
    try:
        with socket.create_connection(("127.0.0.1", port), timeout=5) as s:
            s.settimeout(10)
            barrier.wait()                                   # everyone creates at the same moment
            send(s, 4, text(f"concurrent_{run_id}_{idx}"))
            pid, payload = recv_packet(s)
            if pid != 3:
                raise AssertionError(f"create -> packet {pid}: {take_text(payload)[0] if payload else ''}")
            _, off = take_text(payload)
            account = payload[off:]
            uid, _ = take_text(account)
            created.append(uid)
            for r in range(rounds):
                barrier.wait()                               # everyone saves at the same moment
                try:
                    send(s, 1, account)
                    pid, payload = recv_packet(s)
                    if pid != 5:
                        raise AssertionError(f"save -> packet {pid}: {take_text(payload)[0] if payload else ''}")
                    send(s, 0, text(uid))
                    pid, payload = recv_packet(s)
                    if pid != 3:
                        raise AssertionError(f"load -> packet {pid}: {take_text(payload)[0] if payload else ''}")
                    ok += 1
                except Exception as e:                       # keep going: count every failed round
                    fail += 1
                    errors.append(str(e))
    except Exception as e:
        fail += 1
        errors.append("session: " + str(e))
        try:
            barrier.abort()
        except Exception:
            pass
    results[idx] = (ok, fail, errors)

def cleanup(a, data_root, uids):
    """Delete only the accounts this run created (by UID)."""
    if not uids:
        return
    if a.storage == "file":
        removed = 0
        for uid in uids:
            f = data_root / "DBprototype" / (uid + ".json")
            if f.exists():
                f.unlink(); removed += 1
        print(f"cleanup: removed {removed} test account files")
        return
    import os
    pw = os.environ.get("UNITYFIGHT_DB_PASSWORD")
    if not pw:
        print("cleanup skipped: UNITYFIGHT_DB_PASSWORD not set")
        return
    ids = ",".join("'" + u + "'" for u in uids if u.isalnum())   # UIDs are 12 hex chars
    sql = f"DELETE FROM accountinfojson WHERE uid IN ({ids}); SELECT ROW_COUNT();"
    r = subprocess.run([a.mysql_client, "-u", "root", "-h", "127.0.0.1", "-D", "01database", "-N", "-e", sql],
                       env={**os.environ, "MYSQL_PWD": pw}, capture_output=True, text=True)
    print("cleanup: deleted", r.stdout.strip() or "?", "test accounts", ("(" + r.stderr.strip() + ")") if r.returncode else "")

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--storage", choices=["file", "mysql"], default="mysql")
    p.add_argument("--clients", type=int, default=8)
    p.add_argument("--rounds", type=int, default=5)
    p.add_argument("--port", type=int, default=17879)
    p.add_argument("--data-root", default=str(ROOT / ".online-recovery/concurrent-data"))
    p.add_argument("--keep-accounts", action="store_true", help="do not delete the test accounts afterwards")
    p.add_argument("--mysql-client", default="D:/mariadb/bin/mysql.exe")
    a = p.parse_args()

    data_root = pathlib.Path(a.data_root).resolve()
    template = data_root / "DBprototype/DataTemplet/AccountTemplet.json"
    template.parent.mkdir(parents=True, exist_ok=True)
    if not template.exists():
        template.write_bytes((ROOT / "Server/01Server/DBprototype/DataTemplet/AccountTemplet.json").read_bytes())

    log = []
    proc = subprocess.Popen(["dotnet", str(SERVER), "--storage", a.storage, "--data-root", str(data_root),
                             "--host", "127.0.0.1", "--port", str(a.port)], cwd=str(ROOT),
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            text=True, encoding="utf-8", errors="replace")
    threading.Thread(target=lambda: [log.append(l.rstrip()) for l in proc.stdout], daemon=True).start()
    try:
        deadline = time.monotonic() + 12
        while not any("LISTEN" in l for l in log):
            if proc.poll() is not None or time.monotonic() > deadline:
                raise SystemExit("server did not start:\n" + "\n".join(log[-10:]))
            time.sleep(0.1)

        run_id = str(int(time.time()))
        barrier = threading.Barrier(a.clients, timeout=20)
        results = [None] * a.clients
        created = []
        threads = [threading.Thread(target=worker, args=(i, run_id, a.rounds, a.port, barrier, results, created))
                   for i in range(a.clients)]
        for t in threads: t.start()
        for t in threads: t.join(60)

        total_ok = sum(r[0] for r in results if r)
        total_fail = sum(r[1] for r in results if r)
        expected = a.clients * a.rounds
        print(f"storage={a.storage} clients={a.clients} rounds={a.rounds}")
        print(f"save+load OK {total_ok}/{expected}, failed {total_fail}")
        errs = [e for r in results if r for e in r[2]]
        for e in sorted(set(errs))[:8]:
            print("  client error:", e)
        server_errs = [l for l in log if "fail" in l.lower() or "exception" in l.lower() or "error" in l.lower()]
        print(f"server error lines: {len(server_errs)}")
        for l in sorted(set(server_errs))[:8]:
            print("  server:", l[:200])
        print("PASS" if total_ok == expected and not server_errs else "FAIL")
        if not a.keep_accounts:
            cleanup(a, data_root, created)
    finally:
        proc.terminate()
        try: proc.wait(5)
        except subprocess.TimeoutExpired: proc.kill()

if __name__ == "__main__":
    main()
