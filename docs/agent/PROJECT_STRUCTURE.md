# Project structure

Everything the team wrote lives under **`Assets/_/`** (underscore folder, sorts to the top in
Unity). Everything else under `Assets/` is third-party art/UI/plugin packs. When looking for
game logic, start in `Assets/_/Scripts/`.

## Top level

| Path | Purpose | Edit? |
|------|---------|-------|
| `Assets/_/` | All first-party game content (scripts, scenes, prefabs, data, art) | yes |
| `Assets/Editor/` | Editor-only tools: `BuildScript.cs` (command-line/menu builds), `CityProjectGenerator.cs`, `CityEventGenerator.cs` (CSV -> ScriptableObjects) | yes |
| `Assets/_/Tests/` | NUnit tests: `Editor/` (EditMode logic tests), `PlayMode/` (Level1 smoke test, `ParityTraceTest` for the simulator). See `VERIFY_AND_BUILD.md` | yes |
| `scripts/` | PowerShell: `compile-check`, `run-tests`, `build-windows`, `build-webgl`, `launch-windows`, `serve-webgl`, `open-unity`, `export-sim-data`, `check-parity`. See `VERIFY_AND_BUILD.md` | yes |
| `sim/` | Python copy of the game rules + strategy search. Data in `sim/data/` is exported from Unity (`Assets/Editor/SimExport.cs`). See `SIMULATOR.md` | yes |
| `TestResults/` | Test XML, parity traces, search logs. Regenerated | no (gitignored) |
| `TestResults/` | Test XML output. gitignored | - |
| `Assets/Plugins/` | Third-party code: `SerializedCollections` (AYellowpaper, inspector dictionaries) | no |
| `Assets/_/UI/` | UI kit (own sprites/sounds/scripts, formerly UltimateCleanGUIPack; see docs/open-source/README.md) | yes |
| `Assets/TextMesh Pro/` | TMP essentials | no |
| `Assets/LoafbrrAssets/` | CC0 beach inflatables. The purchased 3D packs are not in this repo | no |
| `Assets/Screenshots/` | gitignored | - |
| `Packages/manifest.json` | Unity package deps (URP 14.0.10, Cinemachine 2.9.7, Input System 1.7.0, TextMeshPro, XCharts via git, Recorder, Timeline, Visual Scripting) | rarely |
| `ProjectSettings/` | Unity project settings. `EditorBuildSettings.asset` = scene list for builds. `ProjectVersion.txt` = editor version | rarely |
| `Build/WebGL/` | Last local WebGL build output (`index.html`, `Build/*.gz`, `TemplateData/`) and an old zip. gitignored | never by hand |
| `README.md` | Original short readme (setup + how to play) | - |
| `AGENT_NOTES.md`, `docs/agent/` | These notes | yes |
| `Library/ Temp/ Logs/ obj/ .vs/ UserSettings/ *.csproj *.sln` | Generated. gitignored | never |

## `Assets/_/` layout

```
Assets/_/
  Scenes/
    MainMenu.unity          build index 0   (SceneIndex.MainMenu)
    Tutorial.unity          build index 1   (SceneIndex.Tutorial)
    Level1.unity            build index 2   (SceneIndex.Level1)
    Level2-Costal.unity     build index 3   (SceneIndex.Level2)  -- coastal/ocean level
    Dev/                    test scenes, NOT in build (CameraTesting, CityEventsTest, DialogueSystem,
                            HighlightTest, NPCTesting, Prefabs, WaterShader, UI/*)
  Scripts/                  all C# gameplay code (~110 files). See GAMEPLAY_ARCHITECTURE.md
  ScriptableObjects/        all game DATA (balance lives here, not in code)
    CityProjects/Buildings/     27 BuildingProjectSO: Residential, Business, Government, School,
                                EmptyPlot, EmptyOceanPlot, Garden, GrassPark, ParkingLot, Stadium,
                                Subway, ThemePark, BusStationNetwork, NuclearEnergyPlant,
                                SolarEnergyPlant, WindEnergyPlant, OffshoreWindFarm,
                                WaveEnergyHarvesting, DesalinationPlant, Boardwalk, WaterPark,
                                CoralBed, KelpForest, SeagrassMeadow, MarineResearchCenter,
                                PlasticRecovery, SustainableFishery
    CityProjects/Policies/<BuildingName>/   PolicyProjectSO per building (Residential 10,
                                Government 9, School 7, Business 6, others 1 each)
    CityEvents/                 CityEventSO (city-wide) and CityEvents/Building/ BuildingEventSO
                                (Earthquake, Mass Flooding, Obstructionist Citizen Group)
    Objectives/                 ObjectivesConfig per level (Level_01, Level_02, Tutorial) and
                                Objectives/General/ individual ObjectiveDefinition assets
    Events/                     GameEvent assets (ScriptableObject event channels), grouped:
                                TurnRelated/, Building/, SceneLoading/, Sound/, GameWin/GameLose
    Lighting/                   LightingPreset
  Prefabs/
    Buildings/PlotBuildings/    27 building visual prefabs (one per BuildingProjectSO)
    Buildings/BasePlot/         the plot prefab(s) + Presets/
    Buildings/Damaged/          damaged variants (rubble/fire/flood)
    Buildings/WIP - Earthquake/ work in progress
    Buildings/_Old/             legacy, unused
    UI/                         UI prefabs by feature (PolicyList, Tax, Tooltip, EndScreens,
                                Objectives, GeneralInfo, DialogSystem, MainMenu, Audio, ...)
    Camera/, NPC/, MainMenu/
  Settings/
    URP/Pipelines/              quality tiers (Very Low .. Very High) + global settings
    Input/Controls.inputactions + generated Controls.cs (new Input System)
    GlobalPostProcessing Profile.asset
  Art/  (Animations, Materials, Models, Shadders[sic], Sprites)
  Audio/ (Background, Business, Construction, Government, Policies, Residential, School)
  Fonts/
```

## Where to look for common tasks

| Task | Where |
|------|-------|
| Change a building/policy's cost, turns, yields, description | The `.asset` in `Assets/_/ScriptableObjects/CityProjects/...` (edit in Unity Inspector, or carefully edit the YAML) |
| Add a new policy to a building | Create a `PolicyProjectSO` asset (right-click > Create > CityProjectSO > Policy), set its Building Project, then add it to the building's list in the `CityProjectManager` component in each level scene |
| Change starting resources (money, CO2, population...) | `CityResources` component in the level scene (`defaultValue` dictionary) |
| Change win/lose conditions for a level | `Assets/_/ScriptableObjects/Objectives/Level_0X_Objectives.asset` |
| Change max turns | `GameManager` component in the level scene (`maxTurns`) |
| Change tax -> revenue formula | `Scripts/City/Managers/RevenueManager.cs` |
| Change population growth / happiness decay | `Scripts/City/Managers/PopulationManager.cs` |
| Random disasters/events | `Scripts/CityEventSystem/` + `ScriptableObjects/CityEvents/` |
| Main menu / level select | `Scripts/MainMenu/`, scene `MainMenu.unity` |
| Scene loading / order | `Scripts/SceneLoader/SceneTransitionManager.cs` (`SceneIndex` enum must match `ProjectSettings/EditorBuildSettings.asset` order) |
| Tutorial script | `Scripts/Tutorial/TutorialManager.cs` + `Scripts/DialogSystem/` |
| UI for a plot's policies | `Scripts/UI/PolicyListUI/PolicyListManager.cs` |
| Bulk-import buildings/policies from a spreadsheet | Unity menu `Tools > CityProjectGenerator` (semicolon-separated CSV; see `Assets/Editor/CityProjectGenerator.cs` for column order) |
