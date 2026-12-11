"""Diversity / usage report over the restarts of the last strategy search.

  python sim/analyze.py --level Level3 [--top 12]

Replays the top-N restart strategies and prints: outcome + per-capita per strategy, which projects
each actually started, how different the strategies are from each other (Jaccard of project sets),
and how often every offered project is used. This is how the Level 3 acceptance criteria
(docs/design/LEVEL3.md) are checked.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from greencity import load_any  # noqa: E402
from strategy import RESULTS, candidate_projects, play, strategy_from_dict  # noqa: E402


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--level", default="Level3")
    ap.add_argument("--top", type=int, default=12)
    args = ap.parse_args()
    level = load_any(args.level)
    restarts = json.loads((RESULTS / f"{args.level}_restarts.json").read_text())[: args.top]
    names = candidate_projects(level)

    sets, rows = [], []
    for k, r in enumerate(restarts):
        s = strategy_from_dict(r["strategy"])
        res = play(level, s)
        used = [a["project"] for a in res.actions if a["type"] == "start"]
        sets.append(set(used))
        g = res.game
        extra = ""
        if "CarbonBudget" in g.res:
            extra = (f" pc {g.last['per_capita']:.2f} pop {g.value('Population'):>7,.0f} budget {g.value('CarbonBudget'):6.0f}"
                     f" ocean {g.value('MarineHealth'):5.1f} [{getattr(g, 'why', '')}]")
        rows.append(f"#{k:<2} score {r['score']:7.1f} {res.outcome:4} T{res.turn:<3} tax {s.tax1[0]:.0%}/{s.tax1[1]:.0%}"
                    f"->{s.tax2[0]:.0%}/{s.tax2[1]:.0%}@{s.switch_turn:<3}{extra}")
        rows.append("     " + ", ".join(used))
    print("\n".join(rows))

    print("\npairwise Jaccard distance of project sets (1 = nothing in common):")
    n = len(sets)
    print("     " + "".join(f"{j:>5}" for j in range(n)))
    for i in range(n):
        line = f"{i:>4} "
        for j in range(n):
            u = sets[i] | sets[j]
            d = 1 - len(sets[i] & sets[j]) / len(u) if u else 0
            line += f"{d:5.2f}"
        print(line)
    dists = [1 - len(sets[i] & sets[j]) / len(sets[i] | sets[j]) for i in range(n) for j in range(i + 1, n) if sets[i] | sets[j]]
    if dists:
        print(f"mean distance {sum(dists) / len(dists):.2f}, max {max(dists):.2f}")

    print("\nproject usage across these strategies:")
    counts = {nm: sum(nm in s for s in sets) for nm in names}
    for nm, c in sorted(counts.items(), key=lambda x: -x[1]):
        print(f"  {c:>3}/{n}  {nm}")
    always = [nm for nm, c in counts.items() if c == n]
    never = [nm for nm, c in counts.items() if c == 0]
    print(f"\nused by ALL top strategies ({len(always)}): {', '.join(always) or '-'}")
    print(f"used by NONE ({len(never)}/{len(names)}): {', '.join(never) or '-'}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
