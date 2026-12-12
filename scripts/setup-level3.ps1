<#
.SYNOPSIS
  (Re)builds Level 3 "Nerdy Grid" in Unity from Level 2 + sim/data/l3_params.json + sim/data/l3_profiles.json.
  REQUIRES UNITY TO BE CLOSED. ~1-2 min.

.DESCRIPTION
  Runs Level3Setup.RebuildBatch (Assets/Editor/Level3Setup.cs). It regenerates Assets/_/Scenes/Level3.unity,
  Assets/_/ScriptableObjects/Level3/*, the Level 3 point in MainMenu.unity, and the build-settings entry.
  Run it after editing either JSON file, then scripts/check-parity.ps1. Levels 1-2 are not touched.
  Any hand edits to Level3.unity are lost on the next run: put changes in the JSON or in Level3Setup.cs.

.EXAMPLE
  .\scripts\setup-level3.ps1
#>
. "$PSScriptRoot\_common.ps1"

$code = Invoke-Unity -UnityArgs @('-batchmode', '-nographics', '-executeMethod', 'Level3Setup.RebuildBatch') -LogName 'setup-level3.log'
Select-String -Path (Join-Path $LogsDir 'setup-level3.log') -Pattern '\[Level3Setup\]' | ForEach-Object { Write-Host "    $($_.Line)" }
if ($code -eq 0) { Write-Host "LEVEL 3 SETUP OK" -ForegroundColor Green } else {
    Show-UnityLogErrors 'setup-level3.log'
    Write-Host "LEVEL 3 SETUP FAILED (exit $code)" -ForegroundColor Red
}
exit $code
