<#
.SYNOPSIS
  Starts the last Windows build (Build/Windows/GreenCityMayor.exe) so the user can play it immediately.

.DESCRIPTION
  Does not need Unity. Prints where the game writes its log (Player.log) so an agent can read it
  afterwards. Pass -Wait to block until the game window is closed, then print the log tail.

.EXAMPLE
  .\scripts\launch-windows.ps1
  .\scripts\launch-windows.ps1 -Wait
#>
param(
    [switch] $Wait
)
. "$PSScriptRoot\_common.ps1"

$exe = Join-Path $RepoRoot 'Build\Windows\GreenCityMayor.exe'
if (-not (Test-Path $exe)) { throw "No build at $exe. Run scripts\build-windows.ps1 first." }

# companyName / productName from ProjectSettings decide the log folder.
$settings = Get-Content (Join-Path $RepoRoot 'ProjectSettings\ProjectSettings.asset')
$company = (($settings | Where-Object { $_ -like '  companyName:*' }) -split ':', 2)[1].Trim()
$product = (($settings | Where-Object { $_ -like '  productName:*' }) -split ':', 2)[1].Trim()
$playerLog = Join-Path $env:USERPROFILE "AppData\LocalLow\$company\$product\Player.log"

Write-Step "Launching $exe"
Write-Host "    Player.log: $playerLog"
$proc = Start-Process -FilePath $exe -PassThru
if ($Wait) {
    $proc.WaitForExit()
    Write-Step "Game closed (exit $($proc.ExitCode)). Last lines of Player.log:"
    if (Test-Path $playerLog) { Get-Content $playerLog -Tail 40 }
}
