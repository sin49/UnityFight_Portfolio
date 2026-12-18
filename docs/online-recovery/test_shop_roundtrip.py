"""Shop stock round trip against a real server (AI-written test tool).
New account -> shop request returns an empty list (no saved shop yet) -> save a stock list
(with the account, as the client does after a purchase) -> request again in a new TCP session
-> the saved stock comes back. Deletes its account and shop row afterwards (mysql mode).

  python test_shop_roundtrip.py --storage mysql [--server-dll path\\to\\Server.dll]
  (mysql mode needs UNITYFIGHT_DB_PASSWORD in the environment)
"""
import argparse
import os
import pathlib
import socket
import struct
import subprocess
import tempfile
import threading
import time

from test_file_roundtrip import ROOT, SERVER, text, take_text, receive, send, account_reply

C_REQUEST_SHOP, C_SAVE_SHOP, S_LOAD_SHOP, S_MESSAGE = 7, 11, 6, 5


def shop_item(itemid, amount, need, price):
    # ShopItem.Write: itemid, Amount(ushort), Needitemid, price(int)
    return text(itemid) + struct.pack("<H", amount) + text(need) + struct.pack("<i", price)


def read_shop(payload):
    message, off = take_text(payload)
    shopid, reroll = struct.unpack_from("<ii", payload, off); off += 8
    count, = struct.unpack_from("<H", payload, off); off += 2
    items = []
    for _ in range(count):
        itemid, off = take_text(payload, off)
        amount, = struct.unpack_from("<H", payload, off); off += 2
        need, off = take_text(payload, off)
        price, = struct.unpack_from("<i", payload, off); off += 4
        items.append((itemid, amount, need, price))
    return message, items


def request_shop(sock, uid):
    send(sock, C_REQUEST_SHOP, text(uid) + struct.pack("<i", 0))
    pid, payload = receive(sock)
    assert pid == S_LOAD_SHOP, pid
    return read_shop(payload)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--storage", choices=["file", "mysql"], default="mysql")
    p.add_argument("--port", type=int, default=17881)
    p.add_argument("--server-dll", default=str(SERVER))
    p.add_argument("--mysql-client", default="D:/mariadb/bin/mysql.exe")
    a = p.parse_args()

    data_root = pathlib.Path(tempfile.mkdtemp(prefix="shop_rt_"))
    template = data_root / "DBprototype/DataTemplet/AccountTemplet.json"
    template.parent.mkdir(parents=True, exist_ok=True)
    template.write_bytes((ROOT / "Server/01Server/DBprototype/DataTemplet/AccountTemplet.json").read_bytes())

    proc = subprocess.Popen(["dotnet", a.server_dll, "--storage", a.storage, "--data-root", str(data_root),
                             "--host", "127.0.0.1", "--port", str(a.port)], cwd=str(ROOT),
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            text=True, encoding="utf-8", errors="replace")
    log = []
    threading.Thread(target=lambda: [log.append(l.rstrip()) for l in proc.stdout], daemon=True).start()
    uid = None
    try:
        deadline = time.monotonic() + 12
        while True:
            try:
                sock = socket.create_connection(("127.0.0.1", a.port), timeout=0.3); break
            except OSError:
                if time.monotonic() > deadline or proc.poll() is not None:
                    raise AssertionError("server did not listen: " + "\n".join(log[-8:]))
                time.sleep(0.1)
        sock.settimeout(8)
        with sock:
            send(sock, 4, text("shop_rt_" + str(int(time.time()))))
            account, uid, name, _ = account_reply(sock, "account create Complete")

            msg, items = request_shop(sock, uid)
            assert msg == "ShopList Load Complete" and items == [], items
            print("PASS new account gets an empty shop (client then starts from shop_basic.json)")

            stock = [("i02", 99, "i01", 100)]
            payload = text(uid) + struct.pack("<iiH", 0, 0, len(stock)) + b"".join(shop_item(*s) for s in stock) + account
            send(sock, C_SAVE_SHOP, payload)
            pid, reply = receive(sock)
            assert pid == S_MESSAGE and take_text(reply)[0] == "ShopList Save Compete", (pid, reply[:40])
            print("PASS save stock 99 (first save inserts the row)")

        with socket.create_connection(("127.0.0.1", a.port), timeout=3) as sock2:
            sock2.settimeout(8)
            msg, items = request_shop(sock2, uid)
            assert items == stock, items
            print("PASS new TCP session reads stock 99 back")

            stock2 = [("i02", 98, "i01", 100)]
            payload = text(uid) + struct.pack("<iiH", 0, 0, 1) + shop_item(*stock2[0]) + account
            send(sock2, C_SAVE_SHOP, payload); receive(sock2)
            assert request_shop(sock2, uid)[1] == stock2
            print("PASS second save updates the row (98)")

        errors = [l for l in log if "Exception" in l or "error" in l.lower()]
        assert not errors, errors[:3]
        print("ALL PASS")
    finally:
        proc.terminate()
        try: proc.wait(timeout=5)
        except subprocess.TimeoutExpired: proc.kill()
        if a.storage == "mysql" and uid and uid.isalnum():
            pw = os.environ.get("UNITYFIGHT_DB_PASSWORD")
            if pw:
                sql = (f"DELETE FROM accountinfojson WHERE uid='{uid}'; DELETE FROM accountdailyshopdb WHERE UID='{uid}';"
                       " SELECT ROW_COUNT();")
                r = subprocess.run([a.mysql_client, "-u", "root", "-h", "127.0.0.1", "-D", "01database", "-N", "-e", sql],
                                   env={**os.environ, "MYSQL_PWD": pw}, capture_output=True, text=True)
                print("cleanup: account + shop row deleted", r.stderr.strip())


if __name__ == "__main__":
    main()
