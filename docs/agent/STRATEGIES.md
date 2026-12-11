# Best known strategies

Found with the Python simulator (`docs/agent/SIMULATOR.md`), random events off unless stated.
Full turn-by-turn replays: `python sim\strategy.py --level <Level> --show`. The exact action lists
are in `sim/parity/plans/level1_best.json` and `level2_best.json`.

Status: found in the simulator. Not yet replayed in real Unity (`scripts\check-parity.ps1 -SkipExport`
does that).

## General insights (both levels)

- **Grow first, then tax.** Population growth is proportional to happiness, and taxes cost
  happiness (33 points per 100% tax). Keep taxes low early so the city grows quickly,
  then raise them hard later. Revenue scales with population, so the late high tax pays far more.
  The city shrinks once happiness goes negative, but by then the money is in.
- **Awareness is a speed multiplier.** Progress per turn = 1 + awareness/100, so awareness
  projects (education, Youth Climate Summit, Board of Environmental Awareness) make every
  later project finish faster.
- **Start many things on turn 1.** Projects run in parallel, one per plot. Plots sitting idle are wasted turns.
- **Policy upkeep never stops**, even after the policy is complete. Cheap upfront cost + high
  upkeep policies drain money for the rest of the game.
- **Random events are the main risk.** One costs up to ~$1M or more, and money < 0 loses instantly.
  Fast strategies keep very little cash, so test with `--events 300`.

## Level 1: win on turn 26 (limit 50)

Win condition: CO2 <= 0. Start: $8M, pop 100k, CO2 80.

- Taxes: **resident 20%, business 0% until turn 16, then 80% / 60%.**
- Keep at least $1M cash. Don't add upkeep if net revenue per turn would drop below $250k.
- Moves:
  - T1: E-Bike Service Funding (Government), Solar Roofing Mandate (Residential), Garden (empty plot),
    Business Appliance Replacement Mandate (Business). This spends ~$7M of the $8M.
  - T4: Bike Lane Mandate (Government). T6: Intercropping Incentive (on the Garden).
  - T11: Improved Home Insulation Mandate (Residential).
  - T16 (raise taxes): EV Charging Station Requirement (Government), Government and Economics
    Education Requirement (School), Business Appliance Replacement Credit (Business).
  - T18: Wind Energy Plant (empty plot, $8M). T20: Grass Park (empty plot).
  - T21: Solar Power Tax Credit (Residential), EV Tax Credit (Government). T23: Wildlife Deterrents (on the Wind plant).
  - T26: CO2 hits 0, win.
- Population peaks around 515k at turn 16, then falls to ~200k after the tax hike.
- **Fragile with random events: wins 160 of 300 games** (median win turn 26). Money stays at
  $1-3M for most of the game, so one disaster can bankrupt the city. A safer version (bigger
  reserve) is the next thing to search: `python sim\strategy.py --level Level1 --robust 20 --init best --minutes 5`.

## Level 2 (Costal): win on turn 15 (limit 60)

Win condition: OceanHealth >= 100 and CO2 <= 0. Start: $25M, pop 25k, CO2 80, awareness 15, ocean 30.

Found by a 9-minute search (`--minutes 9`). An earlier 1-minute search found a turn-21 win
(20%/30% taxes until T15, then 90%/50%, $4M reserve).

- Taxes: **0% / 0% until turn 8, then 90% / 90%.** No tax income at all for 7 turns: happiness
  climbs to ~40, population grows 25k -> 166k, then the max tax harvests it.
- Keep at least $0.5M cash.
- Moves:
  - T1 (spend ~$14M of $25M): Beach Restoration Fund (Government), Sustainable Seafood Cert (Business),
    Youth Climate Summit (School), Electrification Incentive (Residential), Garden and Grass Park
    (empty plots), Coral Bed (ocean plot).
  - T4: Bike Lane Mandate. T5: Intercropping Incentive (Garden).
  - T6: EV Charging Station Requirement (Government), Energy Efficient Lighting Mandate (Residential).
  - T8 (raise taxes): Gender Equality in Education Act (School), Eco-Hotel (Business), Public Playground (Grass Park).
  - T10: EV Tax Credit. T12: Plant-Based Cafeteria. T13: Greywater Subsidy, Circular Packaging Grant.
  - T14: Marine Protected Area. T15: Marine Biology K-12. Win on T15 (ocean 101, CO2 -1.2).
- Ocean policies first (Beach Restoration, Seafood Cert, Coral Bed on T1) because Ocean Health is the slower goal.
  Awareness climbs 15 -> 86, so late projects finish fast.
- **Robust: wins 300 of 300 games with random events** (median turn 15, worst 37).

## Level 3 "Nerdy Grid"

Level 3 is in planning. The Unity level is not in this repo yet; the notes below are from the simulator.

Different rules: emissions are a flow, there is a carbon budget, nothing subtracts CO2, and the only
win is surviving 40 turns, graded A/B/C. Best found so far (grade A, in the simulator's
`level3_best` plan): a 47k town at 40%/30% tax that electrifies homes and cars, builds one wind
farm, bikes, and protects the ocean, ending at 34% of starting per-capita emissions within budget.
Many other city sizes also win. Doing nothing loses at turn 23 (budget exhausted).

## How to improve these

```powershell
python sim\strategy.py --level Level1 --minutes 5 --events 300                  # faster event-free win
python sim\strategy.py --level Level1 --robust 20 --init best --minutes 5 --events 300  # safer vs events
```

Then update this file with the new numbers and replay the plan in Unity.
