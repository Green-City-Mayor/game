# Level 3 "The Nerdy Grid": stocks, flows, and a carbon budget

Status: **playable in Unity** (scene `Assets/_/Scenes/Level3.unity`, build index 4, a third pin on the
main-menu globe) and in the simulator (`sim/greencity/level3.py`). Both run the same model and are
checked against each other by `scripts/check-parity.ps1` (plans `level3_best`, `level3_idle`).
Balance numbers below are v11. The early "decarbonised" win is **moved to a future Level 4**; Level 3 is
won only at the end of the term and graded A/B/C (see "Win / lose").

Story shown in the in-level briefing: the council has hired real carbon accountants. The score-style CO2
of Levels 1-2 is replaced by a budget that every resident draws on every turn. The briefing explains the
seven rules: a budget, not a score; nothing removes carbon; electricity is only as clean as the grid;
transit works when people ride it; building has a carbon cost; growth cuts both ways; the ocean heals slowly.

Try it: play it from the Windows build, or `python sim\strategy.py --level Level3 --show` (replay the
best strategy), `--minutes 5` (search), `python sim\analyze.py --level Level3` (diversity/usage report).

## How it is wired (read this before changing anything)

| Piece | Where | Notes |
|-------|-------|-------|
| Parameters | `sim/data/l3_params.json` | Single source for the sim **and** Unity |
| Per-project effects | `sim/data/l3_profiles.json` | Keyed by existing asset name; unknown keys or names fail the setup |
| Scene/assets generator | `Assets/Editor/Level3Setup.cs`, run by `scripts/setup-level3.ps1` (Unity closed) | Regenerates `Level3.unity` from `Level2-Costal.unity` on every run, so **hand edits to Level3.unity are lost**. Also writes `Assets/_/ScriptableObjects/Level3/*`, the menu pin and the build-settings entry |
| Model | `Assets/_/Scripts/Level3/EmissionsManager.cs` = `Game3` in `level3.py` | Runs at `GameManager.BeforeOutcomeCheck`; embodied carbon via `PlotController.ProjectStarted` |
| UI | `Level3HUD.cs` (built in code: carbon panel, briefing, result) | `PolicyInfoUI` appends each project's carbon effect and hides the CO2/Ocean bars, but only when an `EmissionsManager` exists |
| Rules | `GameManager.winAtTurnLimit` (only true in Level 3), `ResourceObjective` assets | `GameManager.GameEnded(bool)` is raised for every level |

Changes to existing code are all no-ops for Levels 1-2: new `ResourceType` members are appended, the new
events have no subscribers there, and `winAtTurnLimit` defaults to false. This is verified by
`level1_*`/`level2_*` parity staying OK.

To change balance: edit the JSON, run `scripts/setup-level3.ps1`, then `python sim\strategy.py --level Level3 --show`
(it rewrites `sim/parity/plans/level3_best.json`) and `scripts/check-parity.ps1`.

## Why

Levels 1-2 model CO2 as a number that projects subtract from. That teaches the wrong thing: nothing in
a city removes carbon; things emit more or less. Level 3 is the moment the game drops the
simplification ("your advisors were reporting a score; here is the real emissions dashboard").

Three ideas, one per lens:
- **Systems thinking:** CO2 is a *stock* (the carbon budget); emissions are a *flow* you can only slow.
- **Ministry for the Future:** harm is cumulative; you can be improving every turn and still lose because you started late.
- **Eco-civilization:** winning is a maintained state, not crossing a line once.

## Constraints

- Existing projects, policies, scenes and data are **not modified**. Level 3 reads its own profile per
  project (`l3_profiles.json`, keyed by existing asset name). Happiness and awareness yields are kept
  from the original assets; CO2 and OceanHealth yields are ignored.
- Level 3 reuses Level 2's plots (5 city, 5 ocean, Government/Residential/School/Business) and offers
  the union of Level 1 and Level 2 projects.
- One new mental model. No lagged damage, tipping points or legitimacy loops yet.

## Resources

Population, Money, ResidentialHappiness, BusinessHappiness, Awareness (unchanged mechanics), plus:

| Resource | Kind | Meaning |
|----------|------|---------|
| `Emissions` | flow (kt/turn) | population x per-capita intensity + embodied carbon of construction started this turn |
| `EmissionsPerCapita` | derived | per-capita intensity, sum of 4 sector bars (top bar's CO2 slot shows it as "t/res") |
| `CarbonBudget` | stock (kt) | carbon budget remaining; `CarbonBudget -= Emissions` every turn |
| `MarineHealth` | stock (0..100) | `+= recovery - harm` every turn (top bar's ocean slot) |

Names are the Unity `ResourceType` members. The Level 3 scene has no `CO2` or `OceanHealth` resource, so
the existing assets' CO2/OceanHealth yields do nothing there: `CityResources` ignores resources a scene
doesn't have. That is why the ocean is a separate `MarineHealth`.

## Equations

Per-capita intensity, four sectors. Start values give **4.44** per person, 111 kt/turn at 25k people.

```
grid      = 0.05 + 0.95 * (1 - clean_share)
clean_share = min(1, sum(plant.clean_cap) / electricity_demand_people + sum(rooftop.clean_frac))
electricity_demand_people = pop * (elec_demand_mult + 0.6*electrified_buildings + 0.5*ev_share*car_share)
            -> electrifying heat and cars raises grid demand; plants cover a *share*, so a plant that
               powered the whole city at 50k people powers a third of it at 150k.

transport = car_share * car_int + transit_share * transit_int
  transit_share = min(0.75, 0.10 + sum(transit_cap_i * ridership(pop, k_i)))   ridership = pop / (pop + k)
  active_share  = min(0.30, 0.10 + sum(active_i))          (bike, walk, e-bike)
  car_share     = 1 - transit_share - active_share
  car_int       = 2.0 * car_mult * ((1 - ev_share) + ev_share * 0.35 * grid)
  transit_int   = (0.15 + 0.25 * grid) * transit_int_mult
            -> a Subway is capacity; its effect is proportional to ridership, which depends on city
               size. At 25k people it is an empty train with a 90 kt embodied bill.

buildings = 1.0 * bld_demand_mult * ((1 - electrified) + electrified * 0.6 * grid)
electricity = 1.0 * elec_demand_mult * grid
industry  = 0.8 * product(ind_mult)

per_capita = transport + buildings + electricity + industry
emissions  = pop / 1000 * per_capita + embodied_started_this_turn
```

Embodied carbon: buildings charge `2 kt per $1M` of cost (Subway 90 kt, Nuclear 50 kt, Garden 1 kt) to
the budget the turn construction starts. Policies have none.

Ocean: `harm = pop/1000 * 0.02 * runoff_mult + tourism_harm`, `recovery = 1.0 + sum(ocean_recovery)`.
Improves slowly at 25k people with no action; a 200k city needs +3/turn of protection or it dies.

## Win / lose

Checked every turn after the emissions update, lose first (`GameManager.CheckOutcomeAtTurnLimit`):
- **Lose (any turn):** `Money < 0`, `CarbonBudget <= 0`, `MarineHealth <= 0`, or population below 20,000
  ("residents left, you were recalled": forbids the Level 2 trick of taxing at 90% and letting the
  city shrink).
- **At the turn limit (40):** win if population >= 25,000, otherwise lose ("the city shrank").
  There is no mid-game win.
- **Grade:** final per-capita / starting per-capita: **A** <= 40%, **B** <= 55%, otherwise **C**. Shown on
  the result panel; the HUD shows the grade you would get now.
- **Level 4 (future):** the early "decarbonised" win (per-capita <= 1/3 of start for 5 turns).

Parameters (`sim/data/l3_params.json`): budget **10,000 kt**, turn limit 40, start money $25M,
population 25k, awareness 15, ocean 50, personal income 45 (Level 2: 15; a Level 3 city cannot grow
10x like Level 2's), land cap 600k (capacity penalty on happiness).

## Project -> effect mapping

See `sim/data/l3_profiles.json`. Fields:

| Field | Effect |
|-------|--------|
| `transit`, `k` | transit share capacity, half-effective at population `k` |
| `active` | active-travel share |
| `ev` | EV share of cars |
| `car_mult` | car intensity multiplier (ParkingLot > 1, WalkableCity < 1) |
| `bld_demand`, `elec_demand`, `ind` | sector demand multipliers (stack multiplicatively) |
| `electrify` | fraction of building energy moved to the grid |
| `clean_cap` | people-equivalents of clean electricity (plants) |
| `clean_frac` | fraction of demand covered regardless of size (rooftop solar) |
| `transit_int_mult` | ElectricBusses |
| `ocean_recovery`, `runoff`, `tourism`, `tourism_mult` | ocean stock/flow |
| `embodied` | kt charged at start (default 2 x cost/$1M for buildings) |

Nothing has a negative emissions number.

## Acceptance criteria and results (v11, 5-minute search, 32 restarts; `TestResults/l3_v11*.txt`)

| Criterion | Result |
|-----------|--------|
| Random play wins < 10% | **9.4%** (47/500 random priority-list strategies; do-nothing loses at turn 23, budget exhausted) |
| 2-3 materially different top strategies | **Yes.** Top 12 all win; cities from 47k to 134k people; mean Jaccard distance between project sets 0.60; e.g. #0 small town (47k, ocean 100), #3 110k city with 5,700 kt to spare, #11 134k city at 90% tax |
| Most projects used, none mandatory | **43 of 59 used.** Always used: `ElectrificationIncentive`, `ElectricVehicleChargingStationRequirement` ("electrify everything" is the real-world consensus, acceptable). Never used (16): the tourism traps (ThemePark, WaterPark, Stadium, Boardwalk, Eco-Hotel), the big plants (Nuclear, OffshoreWind, Wave: one $8M wind farm covers 120k people), the $2M/turn awareness policy, LEED/Subway add-ons |
| Losses explicable | Yes: every loss names its cause and the sector bars show which flow did it |
| Robust to random events | Best strategy wins 287/300; the 13 losses are the recall rule after an event removes 2,000 people from a ~26k city |

**Not achieved: the early "decarbonised" win.** Best per-capita reached is 1.52 (34% of start) at turn 40;
the threshold is 1.48. With unlimited money the model reaches 1.05 by turn 17 (big transit city) or
1.28 by turn 25 (small town), so the model allows it; the real economy plus 10-15-turn build times for
plants and subway make it very tight, and the greedy search player (static priority list) may simply be
too weak to find the sequencing.

**Decision (taken):** option (b). Level 3 drops the early win and grades the end win (A/B/C by final
per-capita); the early win becomes Level 4. The best strategy (pc 1.52 = 34%) gets an A in both the sim and Unity.

## What the search taught (useful for the Unity design regardless)

- **The grid is the keystone.** Electrifying heat and cars before cleaning the grid moves emissions
  from the buildings bar to the electricity bar. Players will see this happen.
- **Small cities are cheap to decarbonise but poor; big cities are rich but need transit, big plants,
  and ocean protection.** Both can win. That is the intended diversity.
- **Growth before decarbonisation burns the budget; decarbonisation before growth has no money.**
  The window between the two is the game.
- Upkeep-heavy policies (EV tax credit $500k/turn) are late-game items here, not openers.

## Iteration log

| v | Change | What the search did |
|---|--------|---------------------|
| 1 | budget 2500, pop >= start at end | Crashed city to 10k with 90% tax, regrew in last 7 turns. Degenerate |
| 2 | + recall rule (pop >= 80% of start), land cap 250k, budget 5000 | Held city flat at 22k, half the budget unused, per-capita 2.1 |
| 3 | end-win scored by per-capita instead of budget left, budget 8000 | Grew to 116k, spent whole budget, ocean nearly collapsed, pc 1.38 |
| 4-5 | income 30 then 45 (economy had 1/3 of what decarbonising costs) | **10/12 decarbonised** (turns 17-34), but EVs at 70% + one wind farm made transit and big plants pointless |
| 6 | EV share capped 40%, smaller plants, electric buses matter | Overshot: no decarbonisation, cities < 72k |
| 7-8 | land cap 600k, income 30, budget 12000 | Budget was not binding (4-9k left); money and ocean were |
| 9 | ocean runoff halved, income 45, budget 10000 | Cities 46k-307k, nuclear/wave appear, 44/59 used |
| 10 | search can "save up" for expensive projects | Diversity 0.65, offshore wind and bus networks appear |
| 11 | plants between v5/v6 sizes, early-win 1/3 | Current. Stable: pc 1.52-1.73, 43/59 used |

| 12 | Unity version: early win removed (-> Level 4), graded end win, resources renamed to Unity enum names | Same numbers; Unity parity OK |

## Known limits of the Unity version

- Plain UI (one code-built panel); no tutorial beyond the briefing. The CO2/ocean tooltips on the top bar
  show only the value, not a breakdown.
- Random events still come from Level 2. Their CO2/OceanHealth effects do nothing here, and event odds that depend on CO2 see 0.
- The menu pin's position is a 25-degree rotation of Level 2's pin (`Level3Setup.AddMenuPoint`).
- `TestResults/l3_*.png` are rendered by `Level3ScreenshotTest` (PlayMode) for checking the layout.
