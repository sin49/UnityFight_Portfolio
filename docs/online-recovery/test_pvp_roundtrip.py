"""Async PvP round trip against a real server (AI-written test tool).
Two test accounts: B saves a defense deck, A finds B, A reports win/lose; B gets a bot
because A has no deck; an empty deck is rejected. Lobby: own deck/score + 3 opponents,
and a result moves both scores (+20 winner / -10 loser). Deletes its accounts afterwards.

  python test_pvp_roundtrip.py --storage mysql [--server-dll path\\to\\Server.dll]
  (mysql mode needs UNITYFIGHT_DB_PASSWORD in the environment)
"""
import argparse
import os
import pathlib
import socket
import struct
import subprocess
import threading
import time

from test_file_roundtrip import ROOT, SERVER, text, take_text

C_SAVE, S_SAVED, C_FIND, S_OPP, C_REPORT, S_RECORD, C_LOBBY, S_LOBBY = 12, 13, 14, 15, 16, 17, 18, 19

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

def player(cid, lv=3, grade=1):
    # PlayerData.Write: id, LV, Grade | EXP, skillLV(count+ints), SpecialLV, characterlock(bool)
    return text(cid) + struct.pack("<iii", lv, grade, 0) + struct.pack("<Hi", 1, 1) + struct.pack("<i?", 1, False)

def read_player(buf, off):
    cid, off = take_text(buf, off)
    lv, grade, exp = struct.unpack_from("<iii", buf, off); off += 12
    n, = struct.unpack_from("<H", buf, off); off += 2 + 4 * n
    off += 4 + 1
    return (cid, lv, grade), off

def deck(ids):
    return struct.pack("<H", len(ids)) + b"".join(player(i) for i in ids)

def read_deck(buf, off):
    n, = struct.unpack_from("<H", buf, off); off += 2
    out = []
    for _ in range(n):
        m, off = read_player(buf, off); out.append(m)
    return out, off

def lobby(sock, uid):
    send(sock, C_LOBBY, text(uid))
    pid, b = recv_packet(sock)
    assert pid == S_LOBBY, pid
    ok, score = struct.unpack_from("<?i", b); off = 5
    mine, off = read_deck(b, off)
    n, = struct.unpack_from("<i", b, off); off += 4
    opps = {}
    for _ in range(n):
        bot = b[off + 1] == 1; off += 2
        ouid, off = take_text(b, off)
        name, off = take_text(b, off)
        d, off = read_deck(b, off)
        oscore, = struct.unpack_from("<i", b, off); off += 4
        opps[ouid] = (bot, name, [m[0] for m in d], oscore)
    assert off == len(b), "trailing bytes in lobby packet"
    return ok, score, [m[0] for m in mine], opps

def create(port, name):
    s = socket.create_connection(("127.0.0.1", port), timeout=5)
    s.settimeout(10)
    send(s, 4, text(name))
    pid, payload = recv_packet(s)
    assert pid == 3, f"create -> {pid}"
    _, off = take_text(payload)
    uid, _ = take_text(payload[off:])
    return s, uid

def check(cond, msg):
    print(("PASS " if cond else "FAIL ") + msg, flush=True)
    return cond

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--storage", choices=["file", "mysql"], default="mysql")
    p.add_argument("--port", type=int, default=17880)
    p.add_argument("--server-dll", default=str(SERVER))
    p.add_argument("--data-root", default=str(ROOT / ".online-recovery/pvp-data"))
    p.add_argument("--mysql-client", default="D:/mariadb/bin/mysql.exe")
    a = p.parse_args()

    data_root = pathlib.Path(a.data_root).resolve()
    tpl = data_root / "DBprototype/DataTemplet/AccountTemplet.json"
    tpl.parent.mkdir(parents=True, exist_ok=True)
    if not tpl.exists():
        tpl.write_bytes((ROOT / "Server/01Server/DBprototype/DataTemplet/AccountTemplet.json").read_bytes())

    log = []
    proc = subprocess.Popen(["dotnet", a.server_dll, "--storage", a.storage, "--data-root", str(data_root),
                             "--host", "127.0.0.1", "--port", str(a.port)], cwd=str(ROOT),
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            text=True, encoding="utf-8", errors="replace")
    threading.Thread(target=lambda: [log.append(l.rstrip()) for l in proc.stdout], daemon=True).start()
    uids = []
    ok = True
    try:
        t0 = time.monotonic()
        while not any("LISTEN" in l for l in log):
            if proc.poll() is not None or time.monotonic() - t0 > 12:
                raise SystemExit("server did not start:\n" + "\n".join(log[-10:]))
            time.sleep(0.1)

        run = str(int(time.time()))
        sa, uid_a = create(a.port, "pvp_a_" + run); uids.append(uid_a)
        sb, uid_b = create(a.port, "pvp_b_" + run); uids.append(uid_b)

        # 1) empty deck rejected
        send(sb, C_SAVE, text(uid_b) + deck([]))
        pid, pl = recv_packet(sb)
        ok &= check(pid == S_SAVED and pl[0] == 0, "empty defense deck is rejected")

        # 2) B saves a defense deck
        send(sb, C_SAVE, text(uid_b) + deck(["p01", "p02", "p03"]))
        pid, pl = recv_packet(sb)
        msg, _ = take_text(pl, 1)
        ok &= check(pid == S_SAVED and pl[0] == 1, f"B saves defense deck ({msg})")

        # 3) A finds B (A is excluded from its own search; B is the only real deck)
        send(sa, C_FIND, text(uid_a))
        pid, pl = recv_packet(sa)
        found, is_bot = pl[0] == 1, pl[1] == 1
        off = 2
        opp_uid, off = take_text(pl, off)
        opp_name, off = take_text(pl, off)
        n, = struct.unpack_from("<H", pl, off); off += 2
        members = []
        for _ in range(n):
            m, off = read_player(pl, off); members.append(m)
        ok &= check(pid == S_OPP and found and not is_bot and opp_uid == uid_b,
                    f"A finds B as opponent (name={opp_name}, deck={[m[0] for m in members]})")
        ok &= check([m[0] for m in members] == ["p01", "p02", "p03"] and all(m[1] == 3 for m in members),
                    "opponent deck keeps ids and levels (snapshot)")

        # 3-1) lobby before any battle
        good, score, mine, opps = lobby(sa, uid_a)
        ok &= check(good and score == 1000 and mine == [] and len(opps) == 3 and uid_a not in opps,
                    f"A lobby: score {score}, no deck, 3 opponents {[(v[1], v[3]) for v in opps.values()]}")
        ok &= check(a.storage != "file" or opps[uid_b][3] == 1000, "B is listed with score 1000")
        ok &= check(all("p04" not in v[2] for v in opps.values()), "no p04 in any opponent deck")
        good, score, mine, opps = lobby(sb, uid_b)
        ok &= check(good and mine == ["p01", "p02", "p03"] and uid_b not in opps, "B lobby shows its own defense deck")

        # 4) A reports win then lose -> record 1-0 then 1-1
        send(sa, C_REPORT, text(uid_a) + text(uid_b) + b"\x01")
        pid, pl = recv_packet(sa)
        ok &= check(pid == S_RECORD and struct.unpack("<ii", pl[:8]) == (1, 0), f"A record after win {struct.unpack('<ii', pl[:8])}")
        ok &= check(struct.unpack("<iii", pl[8:]) == (1020, 20, 990), f"A score after win, with opponent score {struct.unpack('<iii', pl[8:])}")
        ok &= check(lobby(sb, uid_b)[1] == 990, "B score drops to 990 when its defense deck loses")
        send(sa, C_REPORT, text(uid_a) + text(uid_b) + b"\x00")
        pid, pl = recv_packet(sa)
        ok &= check(pid == S_RECORD and struct.unpack("<ii", pl[:8]) == (1, 1), f"A record after lose {struct.unpack('<ii', pl[:8])}")
        ok &= check(struct.unpack("<iii", pl[8:]) == (1010, -10, 1010), f"A score after lose, with opponent score {struct.unpack('<iii', pl[8:])}")
        ok &= check(lobby(sb, uid_b)[1] == 1010, "B score rises to 1010 when its defense deck wins")
        send(sa, C_REPORT, text(uid_a) + text("bot0") + b"\x01")
        pid, pl = recv_packet(sa)
        ok &= check(struct.unpack("<iiiii", pl) == (2, 1, 1030, 20, -1), f"A beats a bot, bot score unchanged {struct.unpack('<iiiii', pl)}")

        # 5) B searches: A has only a record (empty deck) -> no real opponent unless other decks exist -> bot or another user
        send(sb, C_FIND, text(uid_b))
        pid, pl = recv_packet(sb)
        opp_uid, _ = take_text(pl, 2)
        ok &= check(pid == S_OPP and pl[0] == 1 and opp_uid != uid_a and opp_uid != uid_b,
                    f"B never gets itself or an empty deck (got {'bot' if pl[1] else opp_uid})")
        sa.close(); sb.close()

        errs = [l for l in log if "실패" in l or "exception" in l.lower()]
        ok &= check(not errs, f"no server errors ({len(errs)})")
        for l in errs[:5]:
            print("  server:", l)
        print("ALL PASS" if ok else "SOME FAILED")
    finally:
        proc.terminate()
        try: proc.wait(5)
        except subprocess.TimeoutExpired: proc.kill()
        cleanup(a, data_root, uids)

def cleanup(a, data_root, uids):
    if not uids:
        return
    if a.storage == "file":
        for uid in uids:
            for f in (data_root / "DBprototype" / (uid + ".json"), data_root / "DBprototype" / "pvp" / (uid + ".json")):
                if f.exists():
                    f.unlink()
        print("cleanup: removed test files")
        return
    pw = os.environ.get("UNITYFIGHT_DB_PASSWORD")
    if not pw:
        print("cleanup skipped: UNITYFIGHT_DB_PASSWORD not set"); return
    ids = ",".join("'" + u + "'" for u in uids if u.isalnum())
    sql = (f"DELETE FROM account WHERE uid IN ({ids}); "             # v2 (CASCADE -> pvp_defense)
           f"DELETE FROM accountinfojson WHERE uid IN ({ids}); SELECT ROW_COUNT();")
    r = subprocess.run([a.mysql_client, "-u", "root", "-h", "127.0.0.1", "-D", "01database", "-N", "-e", sql],
                       env={**os.environ, "MYSQL_PWD": pw}, capture_output=True, text=True)
    print("cleanup: deleted", r.stdout.strip() or "?", "v1 accounts (+ v2 rows)", r.stderr.strip())

if __name__ == "__main__":
    main()
