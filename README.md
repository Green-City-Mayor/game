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
