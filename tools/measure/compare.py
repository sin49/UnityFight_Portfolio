"""Compare battle measurements by label (AI-written dev tool, 2026-11-30).

Reads docs/measure/battle_metrics_v2.csv (written by BattleMetricsRecorder) and prints a markdown table:
for each label, the average of its last N finished runs ("completed" or "battle ended early"), and the change against the first label.

usage:
  python tools/measure/compare.py                       # labels in file order, last 3 completed runs each
  python tools/measure/compare.py baseline struct-target stage-split final
  python tools/measure/compare.py --runs 3 --action-scale baseline=2 baseline struct-target

--action-scale label=k multiplies that label's bytes-per-action by k. Use baseline=2: before STEP 1 the
recorder's CountAction() ran once per Action_handler entry (2 per action for animated characters,
which is all of them in Main0-0), so the old per-action number is half of the real one.
"""
import argparse
import csv
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_CSV = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "measure", "battle_metrics_v2.csv"))

COLUMNS = [  # (csv column, header, format, lower is better)
    ("avg_frame_ms", "평균 프레임 ms", "{:.1f}", True),
    ("p95_frame_ms", "p95 ms", "{:.1f}", True),
    ("avg_gc_alloc_bytes_per_frame", "GC 할당 B/프레임", "{:,.0f}", True),
    ("avg_gc_alloc_count_per_frame", "할당 횟수/프레임", "{:,.0f}", True),
    ("gc_alloc_bytes_per_action", "B/행동", "{:,.0f}", True),
    ("logs_per_frame", "로그/프레임", "{:.2f}", True),
]


def load(path):
    with open(path, encoding="utf-8-sig", newline="") as f:
        # "stage changed" = left the stage mid-run (not comparable). "battle ended early" = the stage was won
        # before the recorder's full window; the final 11/28 baseline runs are of this kind.
        return [r for r in csv.DictReader(f) if r.get("end_reason") in ("completed", "battle ended early")]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("labels", nargs="*")
    ap.add_argument("--csv", default=DEFAULT_CSV)
    ap.add_argument("--runs", type=int, default=3)
    ap.add_argument("--action-scale", action="append", default=[], metavar="LABEL=K")
    a = ap.parse_args()

    rows = load(a.csv)
    labels = a.labels or list(dict.fromkeys(r["label"] for r in rows))
    scale = {k: float(v) for k, v in (s.split("=", 1) for s in a.action_scale)}

    stats = {}
    for label in labels:
        picked = [r for r in rows if r["label"] == label][-a.runs:]
        if not picked:
            print(f"(no completed runs for label '{label}')", file=sys.stderr)
            continue
        avg = {}
        for col, *_ in COLUMNS:
            vals = [float(r[col]) for r in picked if r.get(col) not in (None, "")]
            avg[col] = sum(vals) / len(vals) if vals else float("nan")
        avg["gc_alloc_bytes_per_action"] *= scale.get(label, 1.0)
        stats[label] = (len(picked), picked[0]["time"], picked[-1]["time"], avg)

    if not stats:
        return 1
    base_label = next(iter(stats))
    base = stats[base_label][3]
    print("| label | 회차 | " + " | ".join(h for _, h, _, _ in COLUMNS) + " |")
    print("|---|---|" + "---|" * len(COLUMNS))
    for label, (n, t0, t1, avg) in stats.items():
        cells = []
        for col, _, fmt, _ in COLUMNS:
            cell = fmt.format(avg[col])
            if label != base_label and base[col] not in (0, float("nan")) and base[col] == base[col]:
                cell += " ({:+.0f}%)".format((avg[col] - base[col]) / base[col] * 100)
            cells.append(cell)
        print(f"| {label} | {n} ({t0[5:16]}~{t1[11:16]}) | " + " | ".join(cells) + " |")
    if scale:
        print("\n" + ", ".join(f"{k}: B/행동 x{v:g}" for k, v in scale.items()) + " (보정, 스크립트 설명 참고)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
