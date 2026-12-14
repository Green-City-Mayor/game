# Unity workflow notes

For agents that are not Unity experts, and for a user who isn't either.

## Editor

- Open via **Unity Hub** > project `mayor` > editor **2022.3.62f3**. Do not switch editor
  versions (see `AGENT_NOTES.md`). Editor install: `C:\Program Files\Unity\Hub\Editor\2022.3.62f3\`.
- First open after a `Library/` wipe takes several minutes (asset import). Normal.
- Scenes to play-test: `Assets/_/Scenes/MainMenu.unity` (full flow) or open `Level1.unity`
  directly and press Play. `Tutorial.unity` for the tutorial. `Scenes/Dev/*` are sandboxes.
- The Unity console (Window > General > Console) shows `Debug.Log` output and errors. Editor
  log file: `%LOCALAPPDATA%\Unity\Editor\Editor.log`. Project `Logs/` has shader/compile logs.
- The user has confirmed (2026-10-24) that Build & Run and Play mode both work on this machine.

## Editing C# safely

- Scripts: `Assets/_/Scripts/**/*.cs`. Unity recompiles automatically when the editor regains
  focus; compile errors appear in the Console and block Play mode.
- **After every C# edit run `.\scripts\compile-check.ps1`** (5 s, works with Unity open).
  Then run tests / build with the other scripts. Full details: `docs/agent/VERIFY_AND_BUILD.md`.
- Tests live in `Assets/_/Tests/` (EditMode logic tests + a PlayMode Level1 smoke test).
- Don't rename public fields marked `[SerializeField]` without adding `[FormerlySerializedAs]`,
  or scene/prefab references to that field are lost silently.
- Don't rename or move classes/files casually: a `.cs` file's `.meta` GUID is what scenes
  reference; moving the file *with its .meta* is fine, deleting and recreating it is not.
- Don't reorder enum members that are serialized (`ResourceType`, `BuildingType`, `TaxType`,
  `SceneIndex`); only append.

## `.meta` files

Every file and folder under `Assets/` has a sibling `X.meta` holding its GUID. Rules:
- Creating a new file: Unity generates the `.meta` the next time it focuses. Commit both.
- Moving/renaming: move the `.meta` too (or do it inside Unity).
- Deleting: delete the `.meta` too, or Unity warns about orphans.
- Never edit GUIDs by hand.

## Editing data assets (ScriptableObjects, prefabs, scenes) as text

`.asset`, `.prefab`, `.unity` are Unity YAML. Editing them with a text editor is possible
for small scalar changes (a number, a string) but risky for structure. Prefer changing values
in the Unity Inspector. If editing as text:
- Keep the `%YAML 1.1` header and `--- !u!114 &...` document markers intact.
- `SerializedDictionary` fields serialize as `_serializedList:` of `{Key:, Value:}` entries.
- Object references look like `{fileID: 11400000, guid: <32 hex>, type: 2}`; the guid is the
  target asset's `.meta` GUID.
- Scene files are large; grep for a GUID or `m_Name:` to find a component.

## Scene list / build order

`ProjectSettings/EditorBuildSettings.asset` (also File > Build Settings in Unity):
0 MainMenu, 1 Tutorial, 2 Level1, 3 Level2-Costal. Must match the `SceneIndex` enum in
`Assets/_/Scripts/SceneLoader/SceneTransitionManager.cs`. Adding a level = add scene here,
add enum value, add a `LevelPoint` in the main-menu globe (`Scripts/MainMenu/`).

## Building for WebGL (primary target)

Scripted: `.\scripts\build-webgl.ps1` (Unity must be closed; see `VERIFY_AND_BUILD.md`).
Manual equivalent:

1. Unity: File > Build Settings > Platform = WebGL (switching platform re-imports, slow).
2. Player Settings relevant bits: product `Green_City_Prototype`, company `DefaultCompany`,
   WebGL template Default, compression format 1 = Gzip (`webGLCompressionFormat: 1`),
   1920x1080 default. Change product/company name in Edit > Project Settings > Player.
3. Build to `Build/WebGL/` (existing output there; folder is gitignored). Output:
   `index.html`, `Build/WebGL.{data,wasm,framework.js}.gz`, `Build/WebGL.loader.js`,
   `TemplateData/`.
4. Gzip output needs the host to serve `.gz` with `Content-Encoding: gzip` (itch.io handles it).
   Decompression Fallback is currently OFF (`webGLDecompressionFallback: 0`), so on a plain
   static host that doesn't set the header the game will fail to load; either enable
   Decompression Fallback in Player Settings > Publishing Settings or set compression to Disabled.
5. Testing locally: `.\scripts\serve-webgl.ps1` then open http://localhost:8060 (or Unity's
   "Build And Run"). Opening `index.html` from disk via `file://` does NOT work for WebGL.
6. Previous public deploy: a zip `Build/WebGL/GreenCityMayor_WebGL_8Feb2026.zip` was uploaded
   (itch.io-style upload, exact platform TBC with the user). For itch: zip the contents of
   `Build/WebGL/` (index.html at zip root), upload as HTML game, set viewport 1920x1080 or
   enable fullscreen button.

## Editor tools in this project

- `Tools > Build > Windows 64-bit` / `Tools > Build > WebGL` (`Assets/Editor/BuildScript.cs`):
  same builds the scripts do, from inside the editor. Output under `Build/`.
- `Tools > CityProjectGenerator`: imports a semicolon-separated CSV (as a TextAsset) and
  creates/updates `BuildingProjectSO` / `PolicyProjectSO` assets under
  `Assets/_/ScriptableObjects/CityProjects/`. Column order in `Assets/Editor/CityProjectGenerator.cs`.
- `Tools > Generate City Events` (`Assets/Editor/CityEventGenerator.cs`): reads the fixed path
  `Assets/Editor/CSVs/CityEventData.csv` (not in git: `*.csv` is gitignored) and
  creates/updates `CityEventSO` / `BuildingEventSO` assets. 29 semicolon-separated columns;
  order is in the consts at the top of the file.
- Runtime debug: `CityEventSystem/Debug/CityEventOverride.cs` + `CityEventDebugUI` let you load
  custom events from a CSV in Play mode (the file picker is the editor's, so editor only).

## Packages that need network on first import

`Packages/manifest.json` pulls XCharts from GitHub over **https**, pinned to a commit
(3.12.0). XCharts-Daemon was dropped: it has no license and only fixes compile defines after
XCharts upgrades. If `Library/` is wiped, Unity needs network to resolve XCharts; otherwise
the graphs UI will show missing scripts.
`Packages/packages-lock.json` is regenerated by Unity; commit it together with manifest changes.

## Git etiquette for this repo (see AGENT_NOTES.md hard rules)

- Commit `Assets/`, `Packages/`, `ProjectSettings/`, docs. Never `Library/`, `Build/`, etc.
- Opening Unity dirties a few URP pipeline assets and `EditorBuildSettings.asset`; ignore unless
  the user explicitly changed quality settings or the scene list.
- `.gitignore` also excludes `*.csv` and `*.psd` under Assets.
