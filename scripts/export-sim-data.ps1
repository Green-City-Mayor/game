<#
.SYNOPSIS
  Exports game data (ScriptableObjects + level scene settings) to sim/data/*.json for the Python
  simulator. REQUIRES UNITY TO BE CLOSED. ~30 s.

.DESCRIPTION
  Runs SimExport.ExportBatch (Assets/Editor/SimExport.cs). Re-run after changing any building,
  policy, event, objective asset or level scene, then commit sim/data with the change.
  Inside the editor the same thing is Tools > Sim > Export Data For Python Simulator.

.EXAMPLE
  .\scripts\export-sim-data.ps1
#>
. "$PSScriptRoot\_common.ps1"

$code = Invoke-Unity -UnityArgs @('-batchmode', '-nographics', '-executeMethod', 'SimExport.ExportBatch') -LogName 'export-sim-data.log'
Select-String -Path (Join-Path $LogsDir 'export-sim-data.log') -Pattern '\[SimExport\]' | ForEach-Object { Write-Host "    $($_.Line)" }
if ($code -eq 0) { Write-Host "EXPORT OK -> sim\data" -ForegroundColor Green } else {
    Show-UnityLogErrors 'export-sim-data.log'
    Write-Host "EXPORT FAILED (exit $code)" -ForegroundColor Red
}
exit $code
