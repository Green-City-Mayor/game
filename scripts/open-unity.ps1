<#
.SYNOPSIS
  Opens the Unity editor on this project (optionally on a specific scene) so the user can press Play.

.DESCRIPTION
  Returns immediately; Unity takes ~1 min to start. Defaults the active build target back to WebGL
  (the project's real target) because build-windows.ps1 leaves it on Windows.
  While Unity is open, only compile-check.ps1 works; run-tests / build-* need it closed.

.EXAMPLE
  .\scripts\open-unity.ps1
  .\scripts\open-unity.ps1 -Scene Level1
  .\scripts\open-unity.ps1 -Scene MainMenu -BuildTarget Win64
#>
param(
    [string] $Scene = '',
    [ValidateSet('WebGL', 'Win64')] [string] $BuildTarget = 'WebGL'
)
. "$PSScriptRoot\_common.ps1"
Assert-UnityInstalled
if (Test-UnityOpenOnProject) { Write-Host "Unity is already open."; exit 0 }

$unityArgs = @('-projectPath', "`"$RepoRoot`"", '-buildTarget', $BuildTarget)
if ($Scene) {
    $scenePath = Get-ChildItem -Path (Join-Path $RepoRoot 'Assets\_\Scenes') -Recurse -Filter "$Scene.unity" | Select-Object -First 1
    if (-not $scenePath) { throw "Scene '$Scene' not found under Assets\_\Scenes (try MainMenu, Tutorial, Level1, Level2-Costal)." }
    $rel = $scenePath.FullName.Substring($RepoRoot.Length + 1).Replace('\', '/')
    $unityArgs += @('-openfile', "`"$rel`"")
}
Write-Step "Starting Unity $UnityVersion ($($unityArgs -join ' '))"
Start-Process -FilePath $UnityExe -ArgumentList $unityArgs | Out-Null
Write-Host "Unity is starting; give it about a minute."
