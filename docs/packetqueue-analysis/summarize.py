"""Aggregate repeated trials without inventing a pooled p95 from per-run percentiles."""
import json
from pathlib import Path
import statistics

HERE = Path(__file__).resolve().parent
groups = []
for backend in ["file", "mysql"]:
    rows = json.loads((HERE / (backend + "-raw.json")).read_text())
    assert len(rows) == 27, (backend, len(rows))
    for clients, pipeline in [(1, 1), (8, 1), (8, 8)]:
        for variant in ["direct", "global", "session"]:
            trials = [r for r in rows if (r["clients"], r["pipeline"], r["variant"]) ==
                      (clients, pipeline, variant)]
            assert len(trials) == 3
            assert all(not r["errors"] for r in trials), trials
            group = dict(backend=backend, clients=clients, pipeline=pipeline, variant=variant,
                         requests=sum(r["requests"] for r in trials),
                         rps_min=min(r["rps"] for r in trials),
                         rps_max=max(r["rps"] for r in trials))
            for metric in ["rps", "mean_ms", "p95_ms", "cpu_one_core_pct", "cpu_machine_pct"]:
                group[metric] = statistics.median(r[metric] for r in trials)
            groups.append(group)
(HERE / "summary.json").write_text(json.dumps(groups, indent=2), encoding="utf-8")
lines = ["| 저장 | Client / 동시 요청 | 방식 | 요청/초 | 평균 ms | p95 ms | 서버 CPU % |",
         "| --- | --- | --- | ---: | ---: | ---: | ---: |"]
for g in groups:
    lines.append(f"| {g['backend']} | {g['clients']} / {g['pipeline']} | {g['variant']} | "
                 f"{g['rps']:,.0f} | {g['mean_ms']:.3f} | {g['p95_ms']:.3f} | {g['cpu_machine_pct']:.2f} |")
(HERE / "table.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
print("Trials:", 54, "validated replies:", sum(g["requests"] for g in groups), "errors: 0")
print("\n".join(lines))
