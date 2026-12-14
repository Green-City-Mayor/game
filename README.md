## Green City Prototype
# Set-Up/Requirements:
- Install Unity Hub
- Clone master branch into a local repository
- From the Unity Hub homepage, click "Add"->"Add Project From Disk" and select the folder in which you cloned the Repo

# Run on Windows

Close the Unity editor first. The editor and a build cannot use the project at the same time. Install the Unity version named in `ProjectSettings/ProjectVersion.txt` (2022.3.62f3).

- Double-click `build.bat`, or run it from the repo root. It builds `Build\Windows\GreenCityMayor.exe` and starts the game. The first build after a WebGL build reimports assets and takes longer.
- Double-click `play.bat` to start the last Windows build without rebuilding.
- `package.bat` builds the WebGL player and writes an itch.io zip under `Build\`. It does not upload.
- `scripts\open-unity.ps1` opens this project in the editor so you can press Play there.

Built files stay under `Build\`, which is gitignored.

# How To Play:
- Every turn, you will be given a number of actions based on your city's population. You can use these actions to buy policies at the existing buildings
or you can build something new in one of the empty plots.
- These policies will affect your city's resources (CO2, Happiness, income, etc). Your goal is to become a sustainable city by reducing your CO2 production to 0.
- Once you've exhausted your turns, you can press the "End Turn" button to see a summary of what you changed that turn. You will also receive your tax money from
  your citizens (which can be adjusted with the sliders).

# Tests

Close the Unity editor first. From the repo root:

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run-tests.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run-tests.ps1 -Platform PlayMode
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run-tests.ps1 -Platform All
```

The first command runs the edit-mode tests. `-Platform PlayMode` runs the play-mode tests. `-Platform All` runs both. Results are written to `TestResults\`. The first run also imports the project, so it takes longer than the tests themselves.

`playModeTestRunnerEnabled` in `ProjectSettings/ProjectSettings.asset` is 0. Leave that as the default.

Some tests run always, with the flag left at 0. Those are the City Hall and School turn-counter tests in `Assets/_/Tests/Editor` and `Assets/_/Tests/PlayMode`. The other tests, in `Assets/_/Tests/Flagged`, run only when the flag is 1. With the flag at 0 they are left out of the compile.

Set the flag to 1, then run the commands above. The script includes the rest of the tests for that run. Set the flag back to 0 before you build or commit. With the flag at 1, Unity copies the test framework into every Windows and WebGL build.
