"""Windows loopback closed-loop benchmark of real account handlers. No Unity, DDL or DB writes.
Every timed request is packet 0 (UID lookup); ordered response UIDs are checked.
"""
import argparse
import ctypes
from ctypes import wintypes
import json
import math
import os
from pathlib import Path
import random
import socket
import statistics
import struct
import subprocess
import threading
import time
from concurrent.futures import ThreadPoolExecutor

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / ".online-recovery/packetqueue"
REPORT = Path(__file__).resolve().parent


def text(value):
    raw = value.encode("utf-16-le")
    return struct.pack("<H", len(raw)) + raw


def take_text(data, offset=0):
    length, = struct.unpack_from("<H", data, offset)
    end = offset + 2 + length
    return data[offset + 2:end].decode("utf-16-le"), end


def exact(sock, length):
    parts = bytearray()
    while len(parts) < length:
        block = sock.recv(length - len(parts))
        if not block:
            raise RuntimeError("Unexpected disconnect")
        parts.extend(block)
    return parts


def response(sock, uid):
    size, = struct.unpack("<H", exact(sock, 2))
    data = exact(sock, size - 2)
    packet_id, = struct.unpack_from("<H", data)
    if packet_id != 3:
        raise RuntimeError("Expected account response, got packet " + str(packet_id))
    message, offset = take_text(data, 2)
    actual_uid, _ = take_text(data, offset)
    if message != "account Load Complete" or actual_uid != uid:
        raise RuntimeError("Response missing, corrupt or out of input order")


def connect(port):
    sock = socket.create_connection(("127.0.0.1", port), timeout=15)
    sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
    return sock


class CpuClock:
    def __init__(self, pid):
        self.api = ctypes.WinDLL("kernel32", use_last_error=True)
        self.api.OpenProcess.restype = wintypes.HANDLE
        self.api.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
        self.api.GetProcessTimes.argtypes = [wintypes.HANDLE] + [ctypes.POINTER(wintypes.FILETIME)] * 4
        self.api.CloseHandle.argtypes = [wintypes.HANDLE]
        self.handle = self.api.OpenProcess(0x1000, False, pid)
        if not self.handle:
            raise ctypes.WinError(ctypes.get_last_error())

    def read(self):
        values = [wintypes.FILETIME() for _ in range(4)]
        if not self.api.GetProcessTimes(self.handle, *(ctypes.byref(v) for v in values)):
            raise ctypes.WinError(ctypes.get_last_error())
        return sum((v.dwHighDateTime << 32) | v.dwLowDateTime for v in values[2:]) / 10_000_000

    def close(self):
        self.api.CloseHandle(self.handle)


def run_one(backend, variant, clients, pipeline, seconds, repeat, port, uids):
    process = subprocess.Popen([
        "dotnet", str(WORK / variant / "Benchmark.dll"), "--storage", backend,
        "--data-root", str(WORK / "data"), "--port", str(port)],
        cwd=WORK, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    cpu = None
    try:
        deadline = time.perf_counter() + 15
        while True:
            if process.poll() is not None:
                raise RuntimeError(process.stderr.read().decode(errors="replace"))
            try:
                with connect(port):
                    break
            except OSError:
                if time.perf_counter() > deadline:
                    raise RuntimeError("Server startup timeout")
                time.sleep(.05)
        packets = [struct.pack("<HH", len(text(uid)) + 4, 0) + text(uid) for uid in uids]
        # JIT/connection-pool warmup is excluded from measured CPU and request samples.
        with connect(port) as sock:
            warm_until = time.perf_counter() + .6
            i = 0
            while time.perf_counter() < warm_until:
                sock.sendall(packets[i % 2])
                response(sock, uids[i % 2])
                i += 1
        cpu = CpuClock(process.pid)
        gate = threading.Barrier(clients + 1)
        stop_at = [0.0]

        def worker(index):
            samples = []
            errors = []
            with connect(port) as sock:
                gate.wait(timeout=20)
                sequence = index
                try:
                    while time.perf_counter() < stop_at[0]:
                        pending = []
                        for _ in range(pipeline):
                            choice = sequence % 2
                            stamp = time.perf_counter()
                            sock.sendall(packets[choice])
                            pending.append((choice, stamp))
                            sequence += 1
                        for choice, stamp in pending:
                            response(sock, uids[choice])
                            samples.append((time.perf_counter() - stamp) * 1000)
                except Exception as error:
                    errors.append(type(error).__name__ + ": " + str(error))
            return samples, errors

        with ThreadPoolExecutor(max_workers=clients) as pool:
            jobs = [pool.submit(worker, i) for i in range(clients)]
            cpu_start = cpu.read()
            start = time.perf_counter()
            stop_at[0] = start + seconds
            gate.wait(timeout=20)
            values = [job.result(timeout=seconds + 25) for job in jobs]
            elapsed = time.perf_counter() - start
            cpu_seconds = cpu.read() - cpu_start
        samples = sorted(value for group, _ in values for value in group)
        errors = [value for _, group in values for value in group]
        if not samples:
            raise RuntimeError("No completed samples: " + repr(errors))
        return dict(backend=backend, variant=variant, clients=clients, pipeline=pipeline,
                    repeat=repeat, elapsed_s=elapsed, requests=len(samples),
                    rps=len(samples) / elapsed, mean_ms=statistics.mean(samples),
                    p95_ms=samples[math.ceil(len(samples) * .95) - 1],
                    cpu_one_core_pct=100 * cpu_seconds / elapsed,
                    cpu_machine_pct=100 * cpu_seconds / elapsed / os.cpu_count(),
                    errors=errors)
    finally:
        if cpu:
            cpu.close()
        if process.poll() is None:
            process.terminate()
        process.wait(timeout=10)
        process.stderr.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--backend", choices=["file", "mysql"], required=True)
    parser.add_argument("--seconds", type=float, default=3)
    parser.add_argument("--repeats", type=int, default=3)
    args = parser.parse_args()
    data = WORK / "data/DBprototype"
    (data / "DataTemplet").mkdir(parents=True, exist_ok=True)
    template = (ROOT / "Server/01Server/DBprototype/DataTemplet/AccountTemplet.json").read_bytes()
    (data / "DataTemplet/AccountTemplet.json").write_bytes(template)
    uids = ["981b7eaed63f", "35c3894579d2"]
    if args.backend == "file":
        for uid in uids:
            account = json.loads(template.decode("utf-8-sig"))
            account["_uid"] = uid
            (data / (uid + ".json")).write_text(json.dumps(account), encoding="utf-8")
    elif not os.environ.get("UNITYFIGHT_DB_PASSWORD"):
        raise RuntimeError("Set UNITYFIGHT_DB_PASSWORD; no secret is stored by this benchmark")
    cases = [(v, c, p, repeat) for repeat in range(args.repeats)
             for c, p in [(1, 1), (8, 1), (8, 8)] for v in ["direct", "global", "session"]]
    random.Random(20261019).shuffle(cases)
    results = []
    for variant, clients, pipeline, repeat in cases:
        row = run_one(args.backend, variant, clients, pipeline, args.seconds, repeat, 17981, uids)
        results.append(row)
        (REPORT / (args.backend + "-raw.json")).write_text(json.dumps(results, indent=2), encoding="utf-8")
        print(json.dumps(row), flush=True)
        time.sleep(.15)


if __name__ == "__main__":
    main()
