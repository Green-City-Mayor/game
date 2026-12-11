"""Find good strategies for a level with the Python simulator.

A strategy is:
  * order    - priority list of projects (buildings + policies); only the first `cutoff` are used
  * taxes    - (resident, business) slider values for turns < switch_turn, then a second pair
  * reserve  - never start a project if money after paying its upfront cost would drop below this
  * min_net  - never start a project with an ongoing cost if net revenue per turn would drop below this
Each turn the player walks the priority list and starts every project that has a free plot and fits
the money rules. Simulated annealing (many restarts in parallel) searches over all of that.

  python sim/strategy.py --level Level1                   # search, print + save best
  python sim/strategy.py --level Level1 --show            # replay saved best turn by turn
  python sim/strategy.py --level Level1 --show --events 300   # + robustness vs random events
  python sim/strategy.py --level Level2-Costal --minutes 5     # time-boxed search (per restart, all in parallel)
  python sim/strategy.py --level Level1 --robust 20 --init best --minutes 5
      # optimize the average over 20 random-event games, starting from the saved best -> <Level>_robust.json

The search prints nothing until every restart finishes; killing it early loses everything, so
use --minutes to bound it instead. A result is only overwritten if the new one scores better.

Saves sim/results/<Level>_best.json (strategy + score) and sim/parity/plans/<level>_best.json
(the exact actions, replayable in Unity by ParityTraceTest to confirm the result).
"""
from __future__ import annotations

import argparse
import json
import math
import os
import random
import statistics
import sys
import time
from concurrent.futures import ProcessPoolExecutor
from dataclasses import asdict, dataclass, replace
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from greencity import Game, available_levels, load_any as load_level, new_game  # noqa: E402
from greencity.data import LevelDef  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
RESULTS = ROOT / "sim" / "results"
PLANS = ROOT / "sim" / "parity" / "plans"
TAX_STEPS = [round(i / 10, 1) for i in range(10)]  # slider 0.0 .. 0.9


@dataclass(frozen=True)
class Strategy:
    order: tuple
    cutoff: int
    tax1: tuple = (0.2, 0.2)
    tax2: tuple = (0.2, 0.2)
    switch_turn: int = 999
    reserve: float = 0.0
    min_net: float = 0.0
    save: bool = False  # stop spending this turn when a higher-priority project is startable but not yet affordable


@dataclass
class Result:
    outcome: str | None
    turn: int
    score: float
    game: Game
    actions: list


def candidate_projects(level: LevelDef) -> list[str]:
    """Every project the level's plots can ever offer."""
    names = []
    for building, offers in level.default_policies.items():
        for n in offers:
            if n not in names:
                names.append(n)
    return names


def play(level: LevelDef, s: Strategy, *, events=False, seed=None, log=False) -> Result:
    g = new_game(level, events=events, seed=seed, log=log)
    actions: list[dict] = []
    active = s.order[: s.cutoff]
    current_tax = None
    while g.outcome is None:
        tax = s.tax1 if g.turn < s.switch_turn else s.tax2
        if tax != current_tax:
            for t, v in zip(("Resident", "Business"), tax):
                g.set_tax(t, v)
                actions.append({"turn": g.turn, "type": "tax", "target": t, "value": v})
            current_tax = tax
        for name in active:
            p = g.projects[name]
            if p.cost_per_turn > 0 and g.net_revenue() - p.cost_per_turn < s.min_net:
                continue
            if g.money - p.cost < s.reserve:
                if s.save and p.cost > 0 and any(
                        pl.active is None and pl.disable == 0 and any(o.name == name for o in g.offered(pl))
                        for pl in g.plots):
                    break  # save up for this one
                continue
            for plot in g.plots:
                if plot.active is None and plot.disable == 0 and g.can_start(plot, p):
                    g.start(plot.id, name)
                    actions.append({"turn": g.turn, "type": "start", "target": plot.id, "project": name})
                    break
        g.end_turn()
    return Result(g.outcome, g.turn, score(g), g, actions)


def score(g: Game) -> float:
    """Lower is better. A win scores its turn number; anything else scores >= 1000 by distance to the goals."""
    if hasattr(g, "score3"):
        return g.score3()
    if g.outcome == "win":
        return g.turn
    distance = 0.0
    for o in g.level.win:
        v = g.value(o.resource)
        if o.comparison in ("LessThan", "LessThanOrEqual"):
            distance += max(0.0, v - o.target)
        else:
            distance += max(0.0, o.target - v)
    lost_money = g.money < 0
    return 1000 + distance * 10 + (500 if lost_money else 0) - g.turn * 0.1


def random_strategy(rng: random.Random, names: list[str], max_turns: int) -> Strategy:
    order = names[:]
    rng.shuffle(order)
    return Strategy(
        order=tuple(order), cutoff=rng.randint(len(order) // 3, len(order)),
        tax1=(rng.choice(TAX_STEPS), rng.choice(TAX_STEPS)), tax2=(rng.choice(TAX_STEPS), rng.choice(TAX_STEPS)),
        switch_turn=rng.randint(2, max_turns), reserve=rng.choice([0, 0, 1e6, 2e6, 5e6]),
        min_net=rng.choice([-1e9, 0, 0, 5e5, 1e6]), save=rng.random() < 0.5,
    )


def mutate(rng: random.Random, s: Strategy, max_turns: int) -> Strategy:
    order = list(s.order)
    n = len(order)
    kind = rng.random()
    if kind < 0.30:
        i, j = rng.randrange(n), rng.randrange(n)
        order[i], order[j] = order[j], order[i]
        return replace(s, order=tuple(order))
    if kind < 0.55:
        i, j = rng.randrange(n), rng.randrange(n)
        order.insert(j, order.pop(i))
        return replace(s, order=tuple(order))
    if kind < 0.65:
        return replace(s, cutoff=min(n, max(1, s.cutoff + rng.choice([-2, -1, 1, 2]))))
    if kind < 0.85:
        which = rng.choice(["tax1", "tax2"])
        pair = list(getattr(s, which))
        k = rng.randrange(2)
        pair[k] = min(0.9, max(0.0, round(pair[k] + rng.choice([-0.1, 0.1, -0.2, 0.2]), 1)))
        return replace(s, **{which: tuple(pair)})
    if kind < 0.93:
        return replace(s, switch_turn=min(max_turns + 1, max(1, s.switch_turn + rng.randint(-5, 5))))
    if kind < 0.96:
        return replace(s, reserve=max(0.0, s.reserve + rng.choice([-1e6, 1e6, -5e5, 5e5])))
    if kind < 0.98:
        return replace(s, save=not s.save)
    return replace(s, min_net=rng.choice([-1e9, -5e5, 0, 2.5e5, 5e5, 1e6, 2e6]))


def evaluate(level: LevelDef, s: Strategy, robust: int) -> float:
    """robust=0: one deterministic game (no random events). robust=N: mean score over N event games
    with fixed seeds 0..N-1 (same seeds for every candidate, so comparisons are fair)."""
    if robust <= 0:
        return play(level, s).score
    return sum(play(level, s, events=True, seed=k).score for k in range(robust)) / robust


def anneal(args) -> tuple[float, dict]:
    level_name, iters, seed, robust, init, seconds = args
    start = time.time()
    level = load_level(level_name)
    rng = random.Random(seed)
    names = candidate_projects(level)
    if init:
        cur = strategy_from_dict(init)
        for _ in range(rng.randint(0, 3)):
            cur = mutate(rng, cur, level.max_turns)
    else:
        cur = random_strategy(rng, names, level.max_turns)
    cur_score = evaluate(level, cur, robust)
    best, best_score = cur, cur_score
    t0, t1 = 30.0, 0.3
    i = 0
    while True:
        # with a time budget the cooling schedule follows elapsed time instead of the step count
        frac = (time.time() - start) / seconds if seconds > 0 else i / max(1, iters - 1)
        if frac >= 1 or (seconds <= 0 and i >= iters):
            break
        i += 1
        temp = t0 * (t1 / t0) ** frac
        cand = mutate(rng, cur, level.max_turns)
        sc = evaluate(level, cand, robust)
        if sc <= cur_score or rng.random() < math.exp((cur_score - sc) / temp):
            cur, cur_score = cand, sc
            if sc < best_score:
                best, best_score = cand, sc
    return best_score, asdict(best)


def strategy_from_dict(d: dict) -> Strategy:
    return Strategy(order=tuple(d["order"]), cutoff=d["cutoff"], tax1=tuple(d["tax1"]), tax2=tuple(d["tax2"]),
                    switch_turn=d["switch_turn"], reserve=d["reserve"], min_net=d["min_net"],
                    save=d.get("save", False))


def describe(level: LevelDef, s: Strategy, res: Result) -> str:
    g = res.game
    lines = [f"{level.name}: outcome={res.outcome} at turn {res.turn} (limit {level.max_turns})",
             f"  taxes: resident/business {s.tax1[0]:.0%}/{s.tax1[1]:.0%}"
             + (f" until turn {s.switch_turn}, then {s.tax2[0]:.0%}/{s.tax2[1]:.0%}" if s.switch_turn <= res.turn and s.tax2 != s.tax1 else ""),
             (f"  reserve ${s.reserve:,.0f}, min net revenue for new upkeep ${s.min_net:,.0f}" if s.min_net > -1e8 else f"  reserve ${s.reserve:,.0f}")
             + (", saves up for higher-priority projects" if s.save else ""),
             "  priority (used part): " + ", ".join(s.order[: s.cutoff])]
    lines.append("  turn-by-turn:")
    lines += ["    " + x for x in g.log]
    l3 = "CarbonBudget" in g.res
    head = "CarbonBudget / Emissions / PerCapita [transport buildings electricity industry]" if l3 else "CO2"
    ocean = "MarineHealth" if l3 else "OceanHealth"
    lines.append(f"  resources by turn (turn: {head} / Money / Pop / Awareness / ResHap / BusHap" +
                 (" / Ocean)" if ocean in g.res else ")"))
    for h in g.history:
        r = h["resources"]
        if l3:
            s = h.get("sectors")
            bars = f" [{s['transport']:.2f} {s['buildings']:.2f} {s['electricity']:.2f} {s['industry']:.2f}]" if s else ""
            lead = (f"budget {r.get('CarbonBudget', 0):6.0f} | em {r.get('Emissions', 0):6.1f}"
                    f" | pc {r.get('EmissionsPerCapita', 0):4.2f}{bars}")
        else:
            lead = f"CO2 {r.get('CO2', 0):6.1f}"
        row = (f"    {h['turn']:>3}: {lead} | ${r.get('Money', 0):>13,.0f} | pop {r.get('Population', 0):>9,.0f}"
               f" | aw {r.get('Awareness', 0):5.1f} | rh {r.get('ResidentialHappiness', 0):5.1f} | bh {r.get('BusinessHappiness', 0):5.1f}")
        if ocean in r:
            row += f" | ocean {r[ocean]:5.1f}"
        lines.append(row)
    if l3 and getattr(g, "why", None):
        lines.append(f"  ended: {g.why}")
    return "\n".join(lines)


def robustness(level: LevelDef, s: Strategy, n: int) -> str:
    outcomes, turns = {"win": 0, "lose": 0}, []
    for seed in range(n):
        r = play(level, s, events=True, seed=seed)
        outcomes[r.outcome] = outcomes.get(r.outcome, 0) + 1
        if r.outcome == "win":
            turns.append(r.turn)
    txt = f"  with random events ({n} games): win {outcomes['win']}/{n}"
    if turns:
        txt += f", win turn median {statistics.median(turns):.0f} (min {min(turns)}, max {max(turns)})"
    return txt


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--level", default="Level1")
    ap.add_argument("--iters", type=int, default=3000, help="annealing steps per restart")
    ap.add_argument("--restarts", type=int, default=os.cpu_count() or 8)
    ap.add_argument("--seed", type=int, default=0)
    ap.add_argument("--show", action="store_true", help="replay saved result instead of searching")
    ap.add_argument("--events", type=int, default=0, help="also test the strategy against N random-event games")
    ap.add_argument("--robust", type=int, default=0,
                    help="optimize the mean over N random-event games instead of the event-free game; "
                         "saves as <Level>_robust.json")
    ap.add_argument("--init", choices=["random", "best", "robust"], default="random",
                    help="start every restart from a saved result instead of a random strategy")
    ap.add_argument("--minutes", type=float, default=0,
                    help="time budget per restart (restarts run in parallel, one per CPU); overrides --iters")
    args = ap.parse_args()

    level = load_level(args.level)
    RESULTS.mkdir(parents=True, exist_ok=True)
    kind = "robust" if args.robust else "best"
    out = RESULTS / f"{args.level}_{kind}.json"

    if args.show:
        s = strategy_from_dict(json.loads(out.read_text())["strategy"])
    else:
        t = time.time()
        init = None
        if args.init != "random":
            init = json.loads((RESULTS / f"{args.level}_{args.init}.json").read_text())["strategy"]
        jobs = [(args.level, args.iters, args.seed * 1000 + i, args.robust, init, args.minutes * 60)
                for i in range(args.restarts)]
        with ProcessPoolExecutor() as pool:
            results = sorted(pool.map(anneal, jobs), key=lambda x: x[0])
        best_score, best = results[0]
        s = strategy_from_dict(best)
        (RESULTS / f"{args.level}_restarts.json").write_text(json.dumps(
            [{"score": sc, "strategy": st} for sc, st in results], indent=1))
        print(f"searched {args.restarts} restarts in {time.time() - t:.0f}s; "
              f"restart scores: {[round(r[0], 1) for r in results]}")
        prev = json.loads(out.read_text()) if out.exists() else None
        if prev and prev.get("search_score", prev["score"]) <= best_score:
            print(f"(previous saved {kind} {prev.get('search_score', prev['score'])} is as good or better; keeping it)")
            s = strategy_from_dict(prev["strategy"])
            best_score = prev.get("search_score", prev["score"])

    res = play(level, s, log=True)
    print(describe(level, s, res))
    if args.events:
        print(robustness(level, s, args.events))

    search_score = evaluate(level, s, args.robust)
    out.write_text(json.dumps({"level": args.level, "score": res.score, "search_score": search_score,
                               "robust_games": args.robust, "outcome": res.outcome, "turn": res.turn,
                               "strategy": asdict(s)}, indent=2))
    saved = f"saved {out.relative_to(ROOT)}"
    if args.level in available_levels():  # only levels that exist in Unity can be replayed by ParityTraceTest
        plan = {"level": args.level, "turns": res.turn - level.start_turn + 1, "actions": res.actions}
        plan_name = args.level.split("-")[0].lower() + f"_{kind}.json"
        (PLANS / plan_name).write_text(json.dumps(plan, indent=1))
        saved += f" and {(PLANS / plan_name).relative_to(ROOT)}"
    print(saved)
    return 0


if __name__ == "__main__":
    sys.exit(main())
