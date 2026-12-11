# Verify and build: the scripts in `scripts/`

Everything an agent needs to check its work and hand the user a playable build, without
clicking in the Unity editor. All scripts are PowerShell; run them from the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\<name>.ps1 [options]
```

They print `COMPILE OK` / `TESTS OK` / `BUILD OK` in green on success and exit 0; anything
else is a failure and the exit code is non-zero. Logs go to `Logs/` (gitignored).

## The rule that matters most

**Unity allows one editor instance per project.** Anything that launches `Unity.exe`
(`run-tests`, `build-windows`, `build-webgl`, `open-unity`) fails if the user has Unity open
on this project. The scripts detect this and stop with a clear message. Only
`compile-check.ps1`, `launch-windows.ps1`, and `serve-webgl.ps1` work while Unity is open.

Before running a Unity-launching script: check `Get-Process Unity -ErrorAction SilentlyContinue`.
If Unity is open, ask the user to close it (File > Exit) and wait; do not kill the process.

## Tiers, fastest first

| Tier | Script | Needs Unity closed? | Time | Catches |
|------|--------|---------------------|------|---------|
| 1 | `compile-check.ps1` | no | ~5 s | C# compile errors in game + editor code |
| 2a | `run-tests.ps1` (EditMode) | yes | ~25 s | logic bugs in pure classes (`Assets/_/Tests/Editor`) |
| 2b | `run-tests.ps1 -Platform PlayMode` | yes | ~25 s | Level1 fails to load / throws / turns don't advance (`Assets/_/Tests/PlayMode`) |
| 3a | `build-windows.ps1 [-Launch]` | yes | ~1-2 min | build breaks; produces a playable .exe |
| 3b | `build-webgl.ps1 [-Serve]` | yes | 5-15 min | the deployable artifact |
| sim | `check-parity.ps1 [-SkipExport]` | yes | ~1-2 min | Python simulator (`sim/`) drifted from the real game rules/data |

Default loop after a code change: Tier 1 always. Tier 2 (`-Platform All`) when logic or a scene
changed. Tier 3a when the user wants to try it. Tier 3b only before a deploy.

## Script reference

### `compile-check.ps1 [-ShowWarnings]`
Runs MSBuild on Unity's generated `Assembly-CSharp*.csproj`, pointing it at the .NET 4.7.1
reference assemblies bundled inside Unity (`Editor\Data\MonoBleedingEdge\lib\mono\4.7.1-api`),
because the Windows .NET Framework targeting pack isn't installed. Unity's csproj lists files
explicitly, so the script also scans `Assets/**/*.cs` and appends any file Unity hasn't seen yet
(new files you just created) to a temporary `*.agentcheck.csproj`, which it deletes afterwards.
Prints the names of such added files so you know they were included.
Not covered: `Assets/_/Tests` (needs NUnit; use run-tests), scenes, prefabs, data.
Needs: Visual Studio 2022 Community MSBuild at the default path (see `_common.ps1`).

### `run-tests.ps1 [-Platform EditMode|PlayMode|All] [-Filter <name>]`
Unity Test Framework in batch mode. Results in `TestResults/<Platform>.xml` (gitignored), a
per-test pass/fail list is printed, failure messages too. Unity exit codes: 0 ok, 2 tests
failed, 3 run error (compile error, bad package resolve, ...). On non-zero the script greps the
Unity log for relevant lines. The PlayMode run is not `-nographics` because the real scenes
need a GPU device.

Test code lives in `Assets/_/Tests/Editor/*.cs` (EditMode) and `Assets/_/Tests/PlayMode/*.cs`.
They are plain NUnit classes wrapped in `#if UNITY_INCLUDE_TESTS` and compile into the main
game assemblies (there's no asmdef in this project; `playModeTestRunnerEnabled: 1` in
`ProjectSettings/ProjectSettings.asset` makes that work for PlayMode). Add new tests next to
the existing ones. The `Level1SmokeTest` ends 3 turns and asserts money changed and the turn
counter advanced; any `Debug.LogError`/exception during the run fails it automatically.

The user can also run the same tests inside Unity: Window > General > Test Runner > Run All.

### `build-windows.ps1 [-Development] [-Launch]`
Calls `BuildScript.BuildWindows` (in `Assets/Editor/BuildScript.cs`) with `-buildTarget Win64`.
Output: `Build/Windows/GreenCityMayor.exe` (+ `_Data`, ~150 MB, gitignored). First build after
a WebGL session re-imports for the Windows target and takes longer; measured 1:08 total.
`-Launch` starts the game afterwards.

### `launch-windows.ps1 [-Wait]`
Starts the last Windows build. Prints the path of the game's log:
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Green_City_Prototype\Player.log`. Read that
file after the user plays to see `Debug.Log` output and any exceptions. `-Wait` blocks until
the game is closed and prints the log tail.

### `build-webgl.ps1 [-Development] [-Serve]`
Calls `BuildScript.BuildWebGL` with `-buildTarget WebGL`. Output: `Build/WebGL/` (`index.html`,
`Build/*.gz`, `TemplateData/`). This is what gets zipped and uploaded for deployment.
Leaves the project's active build target on WebGL, which is where it should stay.

### `serve-webgl.ps1 [-Port 8060]`
Python `http.server` with `Content-Encoding: gzip` for `*.gz` (the build uses gzip with
decompression fallback off, so a plain static server won't load it). Open
http://localhost:8060. Runs until Ctrl+C. An agent can open this URL in its browser tool,
screenshot it, and read `console.log` (Unity's `Debug.Log` goes there in WebGL).

### `open-unity.ps1 [-Scene Level1] [-BuildTarget WebGL|Win64]`
Starts the editor for the user (returns immediately; Unity takes ~1 min). Defaults the active
target back to WebGL, because `build-windows.ps1` leaves it on Win64 and the next editor open
would otherwise re-import for Windows. Use after a Windows build if the user wants the editor.

### `export-sim-data.ps1`
Runs `SimExport.ExportBatch` (`Assets/Editor/SimExport.cs`) in batch mode, ~15 s. Rewrites
`sim/data/assets.json` and `sim/data/levels/*.json` from the ScriptableObjects and level scenes.
Run after changing any game data. Same thing in the editor: Tools > Sim > Export Data For Python Simulator.

### `check-parity.ps1 [-SkipExport]`
Export, then the PlayMode `ParityTraceTest` (replays every `sim/parity/plans/*.json` in the real
scene with random events off, writes `TestResults/parity/<plan>.json`), then `python sim/parity.py`
which replays the same plans in Python and compares every resource every turn. Must end with
`PARITY OK`. Run after changing game rules in C# or `sim/greencity/engine.py`. See `SIMULATOR.md`.

### `_common.ps1`
Shared helpers (paths, `Invoke-Unity`, Unity-open detection). Reads the editor version from
`ProjectSettings/ProjectVersion.txt`, so the scripts follow a future editor upgrade automatically.

## Typical "ship me something to try" sequence

```powershell
# user has closed Unity
scripts\compile-check.ps1
scripts\run-tests.ps1 -Platform All
scripts\build-windows.ps1 -Launch     # game window appears for the user
# ... user plays, reports back; agent reads Player.log for errors ...
scripts\open-unity.ps1 -Scene Level1  # if the user wants the editor back
```

## Known gotchas

- "Unity is currently running" from a script: the user has the editor open. Ask them to close it.
- Stale `Temp/UnityLockfile` with no Unity process (after a crash): the scripts warn and continue.
- `Project has invalid dependencies ... Permission denied (publickey)`: a git package URL in
  `Packages/manifest.json` uses ssh. Switch it to https.
- PlayMode test fails with `NullReferenceException` in `Tooltip.Update`: `Pointer.current` is
  null in headless runs; a null guard was added in `Tooltip.cs`. Similar guards may be needed if
  other scripts read input devices in `Update`.
- `build-windows` switches the active target to Win64 and `Library/` re-imports (~1 min). Opening
  Unity afterwards re-imports again for WebGL unless you use `open-unity.ps1` (which passes
  `-buildTarget WebGL`). Harmless, just slow.
- MSBuild prints ~120 warnings from third-party code. Ignore unless `-ShowWarnings` and you're
  looking for something specific.
