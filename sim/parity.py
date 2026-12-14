"""Compare the Python simulator against traces recorded in real Unity.

  1. scripts/run-tests.ps1 -Platform PlayMode -Filter ParityTraceTest   (writes TestResults/parity/*.json)
  2. python sim/parity.py                                               (replays sim/parity/plans/*.json)
scripts/check-parity.ps1 does both. Exit code 0 = every value matches.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from greencity import load_any, new_game  # noqa: E402
from greencity.engine import TURN_END_ORDERS, Game  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
PLANS = ROOT / "sim" / "parity" / "plans"
TRACES = ROOT / "TestResults" / "parity"
REL_TOL, ABS_TOL = 2e-4, 0.05


def close(a: float, b: float) -> bool:
    return abs(a - b) <= max(ABS_TOL, REL_TOL * max(abs(a), abs(b)))


def compare_snapshot(game: Game, rec: dict, where: str, problems: list):
    for k, uv in rec["resources"].items():
        pv = game.value(k)
        if not close(pv, uv):
            problems.append(f"{where}: {k} unity={uv:,.3f} python={pv:,.3f} (diff {pv - uv:+,.3f})")
    if rec["turn"] != game.turn:
        problems.append(f"{where}: turn unity={rec['turn']} python={game.turn}")
    if "progressRate" in rec and not close(game.progression_rate(), rec["progressRate"]):
        problems.append(f"{where}: progressRate unity={rec['progressRate']} python={game.progression_rate()}")
    for up in rec.get("plots", []):
        pp = game.plot_by_id.get(up["id"])
        if pp is None:
            problems.append(f"{where}: plot {up['id']} missing in python")
            continue
        pa = pp.active.proj.name if pp.active else None
        if pp.current.name != up["building"] or pa != up["active"]:
            problems.append(f"{where}: plot {pp.short} unity=({up['building']}, {up['active']}) python=({pp.current.name}, {pa})")
        elif pp.active and not close(pp.active.time, up["activeTime"]):
            problems.append(f"{where}: plot {pp.short} activeTime unity={up['activeTime']} python={pp.active.time}")
        pc = sorted(i.proj.name for i in pp.completed)
        if pc != sorted(up["completed"]):
            problems.append(f"{where}: plot {pp.short} completed unity={sorted(up['completed'])} python={pc}")


def replay(trace: dict, plan: dict, order: str) -> list[str]:
    level = load_any(plan["level"])
    sequence = trace.get("turnEndOrder") if order == "trace" else None
    game = new_game(level, events=False, turn_end_order="population_first" if order == "trace" else order,
                turn_end_sequence=sequence)
    problems: list[str] = []
    if order == "trace" and sequence and game.turn_end_sequence is None:
        problems.append(f"trace turnEndOrder doesn't match the level's plots: {sequence}")
    for rec in trace["records"]:
        where = f"turn {rec['turn']} {rec['phase']}"
        if rec["phase"] == "afterActions":
            for a in rec["actions"]:
                if a["type"] == "tax":
                    game.set_tax(a["target"], a["value"])
                    ok = True
                elif a["type"] == "start":
                    ok = game.start(a["target"], a["project"])
                elif a["type"] == "cancel":
                    ok = game.cancel(a["target"])
                elif a["type"] == "teardown":
                    ok = game.teardown(a["target"])
                else:
                    raise ValueError(a["type"])
                if ok != a["ok"]:
                    problems.append(f"{where}: action {a['type']} {a['project'] or a['target']} unity_ok={a['ok']} python_ok={ok}")
        elif rec["phase"] in ("afterEndTurn", "end"):
            game.end_turn()
        compare_snapshot(game, rec, where, problems)
    if (game.outcome or None) != trace["outcome"]:
        problems.append(f"outcome unity={trace['outcome']} python={game.outcome}")
    return problems


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--order", choices=("trace",) + TURN_END_ORDERS, default="trace",
                    help="'trace' = replay with the listener order Unity recorded in that run")
    ap.add_argument("--max-problems", type=int, default=15)
    args = ap.parse_args()

    plans = sorted(PLANS.glob("*.json"))
    failed = False
    for plan_file in plans:
        trace_file = TRACES / plan_file.name
        if not trace_file.exists():
            print(f"[MISSING] {plan_file.stem}: no Unity trace at {trace_file}. Run the ParityTraceTest first.")
            failed = True
            continue
        plan = json.loads(plan_file.read_text(encoding="utf-8"))
        trace = json.loads(trace_file.read_text(encoding="utf-8"))
        problems = replay(trace, plan, args.order)
        status = "OK" if not problems else f"{len(problems)} MISMATCHES"
        print(f"[{status}] {plan_file.stem} ({len(trace['records'])} snapshots, outcome={trace['outcome']})")
        for p in problems[: args.max_problems]:
            print("   ", p)
        failed |= bool(problems)
    print("PARITY OK" if not failed else "PARITY FAILED")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
