
# Gameplay architecture

All paths below are relative to `Assets/_/Scripts/`.

## One-paragraph summary

The player is a mayor. The city is a set of **plots** (`PlotController`), each holding a
**building** (`BuildingProjectSO`). Each turn the player may start **projects** on plots:
either construct a building on an empty plot or enact a **policy** (`PolicyProjectSO`) on an
existing building. Projects take N turns to complete and then add their **yields** to the
city's **resources** (Money, CO2, Population, Awareness, ResidentialHappiness,
BusinessHappiness, OceanHealth). The player also sets two **tax** sliders. Pressing End Turn
runs the turn pipeline: collect revenue, grow population, advance all projects, check
**objectives** (win/lose), maybe fire a random **city event** (disaster), start next turn.
Running out of turns or meeting a lose objective ends the game.

## Core data types

| Type | File | Notes |
|------|------|-------|
| `ResourceType` enum | `Resources/ResourcesUI.cs` (yes, it's declared in that UI file) | Money, CO2, Population, Awareness, ResidentialHappiness, BusinessHappiness, OceanHealth |
| `CityProjectSO` (abstract SO) | `CityProject/ScriptableObject/CityProjectSO.cs` | displayName, description, turns, cost, costPerTurn, yields (dict ResourceType->int), unlocks |
| `BuildingProjectSO : CityProjectSO` | `.../BuildingProjectSO.cs` | + prefab, constructionPhases. Create menu: CityProjectSO/Building |
| `PolicyProjectSO : CityProjectSO` | `.../PolicyProjectSO.cs` | + buildingProject (which building it belongs to). Also declares `BuildingType` and `HappinessType` enums. Create menu: CityProjectSO/Policy |
| `CityProjectInstance` | `CityProject/Instances/CityProjectInstance.cs` | Runtime state of a project on a plot: timeActive, Tick(), Complete() applies yields, Cancel() reverts them, PayTurnCost() |
| `PolicyProjectInstance` | `.../PolicyProjectInstance.cs` | Policy-specific instance |
| `CityEventSO` | `CityEventSystem/CityEventSO/CityEventSO.cs` | City-wide random event: resourceChange, revenueModifier (per TaxType), globalProgressModifer, eventWeights. Also declares `TempModifier {value,time}` and `BuildingDamageType` |
| `BuildingEventSO : CityEventSO` | `.../BuildingEventSO.cs` | Targets specific buildings: disable, damage visual, cancel/revert policies, slow progress, animation prefab |
| `ObjectiveDefinition` (abstract SO) + subclasses | `Objectives/ObjectiveDefinition.cs`, `Objectives/Definitions/*.cs` | CO2, Money, Revenue, Population, PopulationGrowth, Awareness, OceanHealth, Res/BusHappiness objectives. Comparison (>, <, ...) vs target value |
| `ObjectivesConfig` SO | `Objectives/ObjectivesConfig.cs` | winObjectives[], loseObjectives[] — one per level |
| `GameEvent` SO + `GameEventListener` | `EventSystem/` | ScriptableObject event channel pattern. Assets in `ScriptableObjects/Events/`. Listeners are components in scenes wired via UnityEvents in the Inspector |

## Scene singletons (one per level scene)

Most managers are `MonoBehaviour` singletons with a static `Instance`, living on GameObjects in
each level scene (`Level1`, `Level2-Costal`, `Tutorial`). They find each other via
`Instance` or `FindFirstObjectByType`. If you add a manager, put it in every level scene.

| Class | File | Role |
|-------|------|------|
| `GameManager` | `GameManager.cs` | currentTurn / maxTurns; `BeforeTurnStart()` checks win/lose, increments turn, raises `CityEventTriggerEvent` (or `TurnStartEvent` if no event manager) |
| `CityResources` | `City/Resources/CityResources.cs` | The resource store. `defaultValue` dict = starting values. Each resource is a `ResourceManager` (base + named additive modifiers, multipliers). Fires `resourceValueUpdateEvent` |
| `ResourceManager` | `Resources/ResourceManager.cs` | Plain class: `GetValue() = base*mult + sum(modifier*modMult)` |
| `CityResourceBreakdown` | `City/Resources/CityResourceBreakdown.cs` | Per-source breakdown for tooltips |
| `TurnTransitionHandler` | `City/TurnTransitionHandler.cs` | `EndTurn()` coroutine: raises BeforeTurnEnd -> (0.5s) TurnEnd -> (0.5s) BeforeTurnStart |
| `TurnProgressManager` | `City/Managers/TurnProgressManager.cs` | Global project speed: `(base + awareness/100) * tempModifier` |
| `RevenueManager` | `City/Managers/RevenueManager.cs` | `CalculateRevenue()` = floor of the average of pop * 15 * taxValue for Resident and Business, with temp modifiers (multiplier is serialized in the scene; measured value 15). `CalculateNetRevenue()` adds per-turn costs and Money modifiers |
| `PopulationManager` | `City/Managers/PopulationManager.cs` | Growth = pop * avg(happiness)/100; happiness consumed as pop approaches `maxPopulation` (logistic-ish). Floors at `minPopulation` |
| `TaxManager` | `City/Taxes/TaxManager.cs` | Two taxes (`TaxType.Resident`, `TaxType.Business`): baseTaxRate * taxModifier. Fires `taxUpdateEvent` |
| `TaxHappinessManager` | `City/Taxes/TaxHappinessManager.cs` | Taxes lower happiness |
| `CityProjectManager` | `CityProject/CityProjectManager.cs` | Dict building -> list of available policies (`defaultPolicies`, set in Inspector). `NonDestructableBuildings` |
| `CityBuildingsManager` | `CityProject/CityBuildingsManager.cs` | All `PlotController`s in scene; `teardownCost`; `buildBuildings` (which buildings can be built on empty plots); uniqueness check `CanBuildBuilding` |
| `CityEventManager` | `CityEventSystem/CityEventManager.cs` | On `CityEventTriggerEvent`: picks an event via `CityEventSelector`, runs it via `CityEventExecutor`, else raises `TurnStartEvent` |
| `CityEventSelector` | `CityEventSystem/CityEventSelector.cs` | `eventThreshold` (default 5%/turn), weighted by normalized CO2/awareness/happiness, cooldowns |
| `CityEventExecutor` | `CityEventSystem/CityEventExecutor.cs` | Applies resource changes (won't push money below 0), temp modifiers, building effects + animation, shows `CityEventUI` popup |
| `ObjectivesManager` | `Objectives/ObjectivesManager.cs` | Builds runtime objectives from `ObjectivesConfig`, subscribes to resource updates, `EvaluateHasWon/Lost()` |
| `SceneTransitionManager` | `SceneLoader/SceneTransitionManager.cs` | `DontDestroyOnLoad`; `SceneIndex` enum {MainMenu=0, Tutorial=1, Level1=2, Level2=3}; async load with loading screen |
| `NPCSpawner` / `NPCController` | `NPC/` | Decorative walking NPCs (NavMesh), capacity 50 |
| `TutorialManager` | `Tutorial/TutorialManager.cs` | Scripted sequence via `DialogueManager`; Space advances dialogue |
| `SoundManager`, `SoundMixerManager`, `PlaySound`, `VolumeControl` | `Sound/` | Audio via `PlaySFXEvent` / `SwitchMusicEvent` GameEvents |

## Plot / project flow

`Plot/PlotController.cs` (the biggest script, ~280 lines) is the per-plot brain:

- Owns a `CityProjectController` (`Plot/ProjectController/`) which tracks `ActiveProject`
  (one at a time) and `CompletedProjects`.
- `Projects()` = policies for current building minus completed ones.
- `StartProject(so)`: charges `Cost` immediately; if it's a building, hides current visual and
  shows `ConstructionVisual` phases.
- `ExcuteTurn(progress)` (sic): handles disabled turns, temp progress modifier, then
  `projectController.Execute(progress)` which ticks the active instance. Policies apply their
  yields progressively (yield x completion fraction each tick) and their per-turn cost is paid
  every turn from the start, forever. Buildings apply yields and start upkeep only on completion.
  On completion visuals swap (`BuildingVisualController.ApplyUpgrade`
  for policies, new prefab for buildings).
- `CancelProject()` refunds only if 0 turns elapsed. `RevertProject()` undoes a completed policy.
  `TearDown()` replaces building with `emptyPlotProject`.
- Right-click on a plot (`OnMouseOver` + mouse button 1) raises `OpenPolicyListEvent` with the
  plot as payload -> `PolicyListManager.Init` opens the policy panel.
- Visual helpers in `Plot/Visuals/`: `BuildingVisualController` (upgrade/damage swaps),
  `ConstructionVisual`, `BuildingDamageManager`, `BuildingUpgradeManager`.

## Turn pipeline (who listens to which GameEvent)

Wiring is done in the scene via `GameEventListener` components, so the exact responders are
in the scene, not code. The intended order (from the comment in `GameManager.cs`) is below.
**Within one event the listener order is not fixed**: `GameEvent.Raise` calls listeners in reverse
registration order, and that varies between runs (e.g. PopulationManager vs plots on TurnEnd;
measured by the parity test, see `SIMULATOR.md`).

```
Player clicks End Turn  -> PlayerEndTurnEvent -> TurnTransitionHandler.EndTurn()
  BeforeTurnEndEvent    -> RevenueManager.BeforeTurnEnd (add tax money)
                           TurnProgressManager.BeforeTurnEnd (tick temp modifier)
  TurnEndEvent          -> PopulationManager.OnTurnEnd (grow pop, update happiness penalty)
                           each PlotController.ExcuteTurn (advance projects, pay per-turn costs)
  BeforeTurnStartEvent  -> GameManager.BeforeTurnStart (win/lose check, turn++)
  CityEventTriggerEvent -> CityEventManager.TriggerEvent (maybe a disaster; shows popup)
  TurnStartEvent        -> TurnProgressManager.OnNewTurnStart, UI refresh, etc.
  GameWinEvent / GameLoseEvent -> EndScreen UI
```

To find who responds to an event: in Unity, select the GameEvent asset and use
"Find References In Scene", or grep the `.unity` file for the asset's GUID (from its `.meta`).

## UI

`UI/` is mostly thin MonoBehaviours bound in prefabs under `Assets/_/Prefabs/UI/`:
`PolicyListUI/` (policy panel: `PolicyListManager`, `PolicyInfoUI`, `ActivePolicyUI`, buttons),
`TaxSlider/`, `Graph/` (XCharts resource history), `Objectives/`, `GeneralInfoPage/`,
`ProgressBar/`, `EndScreen`, `CityEventUI` (disaster popup), `CityResourcesUI` (top bar),
`TurnUI`. `TooltipSystem/` provides hover tooltips (`TooltipTrigger`, `ResourceTooltipTrigger`).

## Known quirks (don't "fix" casually)

- Typos baked into public API: `ExcuteTurn`, `Commerical`, `Staduim`, `Shadders` folder,
  `Level2-Costal`. Renaming breaks scene/prefab serialization; leave them.
- `ResourceType` enum lives in `ResourcesUI.cs`. Reordering enum members would corrupt every
  serialized dictionary that uses it. Only append.
- `PlotController.BuildingYields()` does `yields[item.Key] += ...` on a fresh dictionary,
  which throws `KeyNotFoundException` if ever called. Appears unused.
- `CityEventExecutor.ExecuteEvent` "avoid bankrupting" clamp has its sign inverted: it checks
  `amount - value < 0`, which never triggers for a negative (loss) `value` and instead caps
  positive *gains* at the player's current money. Latent bug; fix only if asked (and test).
- Several scripts `using static UnityEngine.Rendering.DebugUI;` — unused, harmless.

### Rule quirks a player could notice (measured; not fixed, fix only if asked)

If you fix any of these, make the same change in `sim/greencity/engine.py` and run
`scripts\check-parity.ps1` (see `SIMULATOR.md`).

- **TurnEnd order is random per session.** `PopulationManager` (grows pop from current happiness)
  and each `PlotController` (advances projects, which changes happiness) both listen to
  `TurnEndEvent`; their order depends on registration order, which varies between runs. Effect:
  a happiness change from a project lands in this turn's growth or next turn's. Identical moves
  can give slightly different population/money in two sessions. Invisible in normal play; only
  matters for razor-thin finishes (money near $0, CO2 just reaching 0). Fix would be an explicit
  order (e.g. population on its own event after plots).
- **Reaching the goal on the last turn is a loss.** `GameManager.BeforeTurnStart` checks the
  `turn >= maxTurns` loss before the win check. Clearly a bug.
- **Awareness speeds projects one turn late.** `TurnProgressManager` caches awareness at turn start.
- **Policy upkeep never ends.** A policy's cost per turn is charged every turn from start, also
  after completion. Possibly intended, but players may expect it to stop.
- **Disaster "don't bankrupt" clamp does nothing** (sign inverted, see `CityEventExecutor` above),
  so a disaster can push money below 0 and end the game instantly.
- Legacy input calls (`Input.GetMouseButtonDown`, `Input.GetKeyDown`) coexist with the new
  Input System package. Works because Player Settings `activeInputHandler: 2` (= Both).
  Don't switch it to "Input System Package (New)" only, or right-click-on-plot and the
  tutorial's Space key stop working.
