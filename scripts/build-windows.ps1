<#
.SYNOPSIS
  Builds the Windows 64-bit player to Build/Windows/GreenCityMayor.exe. REQUIRES UNITY TO BE CLOSED.

.DESCRIPTION
  Uses Assets/Editor/BuildScript.cs (BuildScript.BuildWindows). First run after a WebGL session
  re-imports assets for the Windows target (several minutes); later runs are ~1-3 min.
  Pass -Development for a development build (profiler, better error messages).
  Pass -Launch to start the game when the build succeeds (same as launch-windows.ps1).

.EXAMPLE
  .\scripts\build-windows.ps1 -Launch
#>
param(
    [switch] $Development,
    [switch] $Launch
)
. "$PSScriptRoot\_common.ps1"

$unityArgs = @('-batchmode', '-buildTarget', 'Win64', '-executeMethod', 'BuildScript.BuildWindows')
if ($Development) { $unityArgs += '-development' }
$code = Invoke-Unity -UnityArgs $unityArgs -LogName 'build-windows.log'
Show-UnityLogErrors 'build-windows.log' 15

$exe = Join-Path $RepoRoot 'Build\Windows\GreenCityMayor.exe'
if ($code -eq 0 -and (Test-Path $exe)) {
    Write-Host "BUILD OK -> $exe" -ForegroundColor Green
    if ($Launch) { & "$PSScriptRoot\launch-windows.ps1" }
    exit 0
}
Write-Host "BUILD FAILED (exit $code). See Logs\build-windows.log" -ForegroundColor Red
exit 1
