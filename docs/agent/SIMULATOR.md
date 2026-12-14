# Python simulator (`sim/`)

The game's rules are small; almost all of the C# is UI, visuals, and scene wiring. `sim/` is a
Python port of only the rules, so you can play thousands of games per second, test balance
ideas, and search for strategies without opening Unity. A parity test proves it still matches
the real game.

Best strategies found so far are in `docs/agent/STRATEGIES.md`.

## Quick start

```powershell
python sim\strategy.py --level Level1 --show              # replay the saved best Level 1 game, turn by turn
python sim\strategy.py --level Level1 --show --events 300 # ...and how often it still wins with random disasters
python sim\strategy.py --level Level2-Costal --minutes 5  # search for a better strategy (5 min budget)
```

Python 3.12, standard library only (no pip installs). Run from the repo root.

Play by hand in Python:

```python
import sys; sys.path.insert(0, "sim")
from greencity import Game, load_level
g = Game(load_level("Level1"), log=True)         # events=False by default (deterministic)
g.set_tax("Resident", 0.2); g.set_tax("Business", 0.0)
print([p.id for p in g.plots])                   # plot ids are Unity hierarchy paths
print([p.name for p in g.offered(g.plots[0])])   # what this plot can start
g.start(g.plots[0].id, "Garden")                 # False if not allowed / not affordable
g.end_turn()                                     # returns "win" / "lose" / None
print(g.turn, g.money, g.value("CO2"), g.log)
```

## Files

| Path | What |
|------|------|
| `sim/greencity/data.py` | Loads `sim/data/*.json` into dataclasses: `Project`, `Objective`, `EventDef`, `PlotDef`, `LevelDef`. `load_level(name)`, `available_levels()` |
| `sim/greencity/engine.py` | `Game`: the turn logic. Each method's docstring names the C# file it was ported from |
| `sim/strategy.py` | Strategy search (simulated annealing) + replay / robustness report |
| `sim/analyze.py` | Diversity / project-usage report over the restarts of the last search |
| `sim/parity.py` | Compares Python against traces recorded in real Unity |
| `sim/greencity/level3.py`, `sim/data/l3_params.json`, `sim/data/l3_profiles.json` | **Level 3** (`Game3`): emissions as a flow, carbon budget as a stock. Port of `Assets/_/Scripts/Level3/EmissionsManager.cs`. Unlike other levels it is built from Level 2's export + the two hand-written JSON files, which are also what `scripts/setup-level3.ps1` writes into Unity. `load_any("Level3")` / `new_game()` pick it up. Design: `docs/design/LEVEL3.md` |
| `sim/data/assets.json` | Every project/event/objective ScriptableObject, exported from Unity. **Generated, don't hand-edit** |
| `sim/data/levels/<Scene>.json` | Per-level scene data: starting resources, plots, managers, tax sliders. **Generated** |
| `sim/parity/plans/*.json` | Action scripts replayed in both Unity and Python (`level*_best.json` are written by strategy.py) |
| `sim/results/<Level>_best.json` | Best strategy found (event-free score). `_robust.json` = best when optimizing vs random events |
| `Assets/Editor/SimExport.cs` | Unity editor exporter that writes `sim/data/` (menu **Tools > Sim > Export Data For Python Simulator**) |
| `Assets/_/Tests/Flagged/PlayMode/ParityTraceTest.cs` | PlayMode test that replays each plan in the real scene and writes `TestResults/parity/<plan>.json` |
| `scripts/export-sim-data.ps1` | Runs the exporter in batch mode (Unity closed, ~15 s) |
| `scripts/check-parity.ps1` | export + parity test + `parity.py` in one go (Unity closed, ~1-2 min) |
| `scripts/setup-level3.ps1` | Regenerates the Unity Level 3 scene/assets from `sim/data/l3_*.json` (Unity closed). Run before parity after changing those files |

## Keeping it in sync (IMPORTANT)

The simulator is only trustworthy while parity passes.

- **Changed data** (a project's cost/yields/turns, starting resources, objectives, plots, which
  policies a building offers) in Unity: run `scripts\export-sim-data.ps1`. Nothing else needed.
- **Changed rules** (any C# under `Assets/_/Scripts/` that affects numbers: revenue, taxes,
  population, progress, plots, objectives, events): port the same change into
  `sim/greencity/engine.py`, then run `scripts\check-parity.ps1`. It must print `PARITY OK`.
- **Changed rules only in Python** (balance experiment): fine, but it no longer describes the
  real game. Say so, and don't commit it as the main engine without the matching C# change.
- Added a new resource/component the exporter doesn't know: add it to the whitelist in
  `SimExport.cs` (components are dumped generically via `SerializedProperty`).

Parity details:
- Random events are disabled in the parity test (`CityEventSelector.SetEventThreshold(0)`), so
  traces are deterministic. Python's event code is a best-effort port and is **not** parity-checked.
- Tolerance: relative 2e-4 or absolute 0.05 (Unity uses float32, Python float64).
- **Listener order is not fixed.** On `TurnEndEvent`, `PopulationManager` and the plots react in
  an order that differs between runs of the real game (GameEvent calls listeners in reverse
  registration order, and registration order varies). It shifts happiness/population effects by
  a fraction of a turn. Each trace records the order used (`turnEndOrder`) and `parity.py`
  replays that exact order (`--order trace`, the default). Strategy search uses
  `population_first`. Results can differ slightly in Unity for the other order; replaying the
  plan in Unity (below) is the real confirmation.
- The parity test ignores error logs (`LogAssert.ignoreFailingMessages`) because a decorative
  NPC NavMesh error appears intermittently.

To confirm a strategy in real Unity: `strategy.py` already wrote `sim/parity/plans/<level>_best.json`;
run `scripts\check-parity.ps1 -SkipExport` and open `TestResults/parity/<level>_best.json`. Its last
records show the turn and resources; `parity.py` checks Python matches it.

## Mechanics (as implemented, confirmed by parity)

Numbers come from the data; formulas from code. Where these contradict
`GAMEPLAY_ARCHITECTURE.md`, this section wins (it was measured).

- **Tax value** = base rate 1 x slider value (0.0 to 0.9 in 0.1 steps; every level starts at 0.2).
- **Revenue per turn** = floor((pop x 15 x residentTax x resModifier + pop x 15 x businessTax x busModifier) / 2).
  Modifiers are 1 unless a random event changed them.
- **Tax happiness**: each tax subtracts 33.333 x taxValue from its happiness (resident tax -> resident happiness).
- **Population growth** per turn = pop x average(residentHappiness, businessHappiness) / 100.
  Negative happiness shrinks the city. A capacity penalty grows with population:
  round(pop / 1e6 x baseHappiness x 10) / 10, subtracted from happiness.
- **Project progress per turn** = (1 + awareness / 100) x temp modifier. Awareness is read once at
  turn start. Higher awareness = everything finishes faster.
- **Policies** apply their yields gradually while in progress (yield x completion fraction).
  **Buildings** apply yields only when complete.
- **Upkeep (cost per turn)**: a policy's is paid every turn from the moment it starts, forever
  (including after completion). A building's is paid only after it is completed.
- One active project per plot. Each building type can exist only once per city. A project can be
  started only if money - cost >= 0.
- **Lose** when money < 0. The turn-limit loss (`turn >= maxTurns`) is checked **before** the win check.
  Exception: Level 3 (`GameManager.winAtTurnLimit`) checks lose objectives first and only decides the
  win at the turn limit. In Python that is `Game._decide_outcome`, overridden by `Game3`; the
  per-turn emissions step is `Game._before_turn_start` (empty for Levels 1-2).
- **Random events**: 10% chance per turn, 8-turn cooldown after one fires. They cost money,
  change resources, slow progress, or damage buildings / cancel policies.

## Level summary

| Level | Start | Win | Turn limit | Plots |
|-------|-------|-----|-----------|-------|
| `Level1` | $8M, pop 100k, CO2 80 | CO2 <= 0 | 50 | 5 empty + Government, Residential, School, Business |
| `Level2-Costal` | $25M, pop 25k, CO2 80, awareness 15, ocean 30 | OceanHealth >= 100 and CO2 <= 0 | 60 | the same + 5 ocean plots |

| `Level3` | $25M, pop 25k, awareness 15, ocean 50, carbon budget 10,000 kt | survive to turn 40 with pop >= 25k; graded A/B/C | 40 | same as Level 2 |

All lose on money < 0. Check `sim/data/levels/*.json` (`objectives`) for the exact values; Level 3's are
in `level3.py` / `sim/data/l3_params.json`.

## Strategy search (`sim/strategy.py`)

A strategy is a priority list of projects (only the first `cutoff` used) + two tax settings with a
switch turn + `reserve` (never let money drop below this when starting something) + `min_net`
(don't add upkeep if net revenue per turn would fall below this) + `save` (stop spending for the turn
when a higher-priority project is startable but not yet affordable). Each turn the player walks the
list and starts everything that fits. Simulated annealing over that, one restart per CPU core.
The search also writes `sim/results/<Level>_restarts.json` (every restart's result) for `analyze.py`.

Score (lower is better): win turn; otherwise 1000 + distance to goals (+500 if bankrupt).

| Flag | Meaning |
|------|---------|
| `--level NAME` | `Level1`, `Level2-Costal`, `Tutorial`, or `Level3` |
| `--minutes M` | time budget per restart; restarts run in parallel. **Use this**: nothing is printed or saved until all restarts finish, and killing the process loses everything |
| `--iters N` | step budget instead of time (default 3000) |
| `--restarts N` | default = CPU count |
| `--robust N` | optimize the mean score over N random-event games (seeds 0..N-1), saves `_robust.json` |
| `--init best\|robust` | start every restart from a saved result instead of random |
| `--show` | don't search; replay the saved result |
| `--events N` | after search/replay, report win rate over N random-event games |

A saved result is only replaced by a strictly better score. Write output to a file with
`cmd /c "python ... > file.txt 2>&1"` (PowerShell `>` writes UTF-16, and piping into
`Select-Object -First` kills Python before it saves).
