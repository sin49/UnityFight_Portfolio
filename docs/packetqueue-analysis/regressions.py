"""Run the existing account create/save/reload/reconnect test against every isolated variant."""
import argparse
import json
import os
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "docs/online-recovery"))
import test_file_roundtrip as test


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--backend", choices=["file", "mysql"], required=True)
    args = parser.parse_args()
    if args.backend == "mysql" and not os.environ.get("UNITYFIGHT_DB_PASSWORD"):
        raise RuntimeError("Set UNITYFIGHT_DB_PASSWORD")
    records = []
    original_reply = test.account_reply
    for variant in ["direct", "global", "session"]:
        uids = set()

        def checked_reply(sock, message):
            result = original_reply(sock, message)
            uids.add(result[1])
            return result

        test.account_reply = checked_reply
        test.SERVER = ROOT / ".online-recovery/packetqueue" / variant / "Benchmark.dll"
        sys.argv = ["test_file_roundtrip.py", "--storage", args.backend, "--data-root",
                    str(ROOT / ".online-recovery/packetqueue" / ("regression-" + args.backend + "-" + variant)),
                    "--port", "17982"]
        test.main()
        records.append(dict(backend=args.backend, variant=variant, uids=sorted(uids),
                            result="PASS create/save/reload/reconnect"))
        print(json.dumps(records[-1]), flush=True)
    (Path(__file__).resolve().parent / (args.backend + "-regressions.json")).write_text(
        json.dumps(records, indent=2), encoding="utf-8")
