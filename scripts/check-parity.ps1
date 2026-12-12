<#
.SYNOPSIS
  Proves the Python simulator (sim/) still matches the real game. REQUIRES UNITY TO BE CLOSED. ~1 min.

.DESCRIPTION
  1. export-sim-data.ps1 (skip with -SkipExport): refresh sim/data from Unity assets and scenes
  2. PlayMode ParityTraceTest: replays sim/parity/plans/*.json in real Unity (events off) and writes
     TestResults/parity/<plan>.json with every resource after every turn
  3. python sim/parity.py: replays the same plans in Python and compares every value
  Run after ANY change to game logic (C#) or to sim/greencity/engine.py.

.EXAMPLE
  .\scripts\check-parity.ps1
  .\scripts\check-parity.ps1 -SkipExport
#>
param(
    [switch] $SkipExport
)
. "$PSScriptRoot\_common.ps1"

if (-not $SkipExport) {
    & "$PSScriptRoot\export-sim-data.ps1"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
& "$PSScriptRoot\run-tests.ps1" -Platform PlayMode -Filter ParityTraceTest
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Step "python sim\parity.py"
& python (Join-Path $RepoRoot 'sim\parity.py')
exit $LASTEXITCODE
