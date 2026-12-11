<#
.SYNOPSIS
  Builds the WebGL player to Build/WebGL (index.html + Build/*.gz). REQUIRES UNITY TO BE CLOSED.

.DESCRIPTION
  Uses Assets/Editor/BuildScript.cs (BuildScript.BuildWebGL). Slow: 5-15 min (IL2CPP + wasm).
  This is the deployable artifact (zip the contents of Build/WebGL for itch.io-style hosts).
  Pass -Serve to start a local HTTP server afterwards (see serve-webgl.ps1); file:// does not work for WebGL.

.EXAMPLE
  .\scripts\build-webgl.ps1 -Serve
#>
param(
    [switch] $Development,
    [switch] $Serve
)
. "$PSScriptRoot\_common.ps1"

$unityArgs = @('-batchmode', '-buildTarget', 'WebGL', '-executeMethod', 'BuildScript.BuildWebGL')
if ($Development) { $unityArgs += '-development' }
$code = Invoke-Unity -UnityArgs $unityArgs -LogName 'build-webgl.log'
Show-UnityLogErrors 'build-webgl.log' 15

$index = Join-Path $RepoRoot 'Build\WebGL\index.html'
if ($code -eq 0 -and (Test-Path $index)) {
    Write-Host "BUILD OK -> $index" -ForegroundColor Green
    if ($Serve) { & "$PSScriptRoot\serve-webgl.ps1" }
    exit 0
}
Write-Host "BUILD FAILED (exit $code). See Logs\build-webgl.log" -ForegroundColor Red
exit 1
