# Shared helpers for the scripts in this folder. Dot-source it: . "$PSScriptRoot\_common.ps1"
$ErrorActionPreference = 'Stop'

$script:RepoRoot = Split-Path -Parent $PSScriptRoot

# Editor version comes from the project, so the scripts follow it if it ever changes.
$versionLine = Get-Content (Join-Path $RepoRoot 'ProjectSettings\ProjectVersion.txt') | Where-Object { $_ -like 'm_EditorVersion:*' }
$script:UnityVersion = ($versionLine -split ':', 2)[1].Trim()
$script:UnityEditorDir = "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor"
$script:UnityExe = Join-Path $UnityEditorDir 'Unity.exe'
# .NET Framework 4.7.1 reference assemblies shipped inside Unity's Mono (used by compile-check.ps1).
$script:MonoApiDir = Join-Path $UnityEditorDir 'Data\MonoBleedingEdge\lib\mono\4.7.1-api'
$script:MSBuildExe = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'

$script:LogsDir = Join-Path $RepoRoot 'Logs'
New-Item -ItemType Directory -Force -Path $LogsDir | Out-Null

function Write-Step([string]$Message) {
    Write-Host "==> $Message" -ForegroundColor Cyan
}

# Unity allows one editor instance per project. Batch-mode commands fail if the editor is open.
function Test-UnityOpenOnProject {
    $procs = Get-Process -Name 'Unity' -ErrorAction SilentlyContinue
    foreach ($p in $procs) {
        # Title looks like: "mayor - Level1 - WebGL - Unity 2022.3.62f3 <DX11>"
        if ($p.MainWindowTitle -like 'mayor - *' -or $p.MainWindowTitle -eq '') { return $true }
    }
    return $false
}

function Assert-UnityClosed {
    if (Test-UnityOpenOnProject) {
        throw "Unity is currently running. Close the Unity editor (File > Exit) and re-run. Batch-mode commands need the project unlocked."
    }
    if (Test-Path (Join-Path $RepoRoot 'Temp\UnityLockfile')) {
        Write-Warning "Temp\UnityLockfile exists but no Unity process was found (stale lock from a crash?). Continuing."
    }
}

function Assert-UnityInstalled {
    if (-not (Test-Path $UnityExe)) {
        throw "Unity $UnityVersion not found at $UnityExe. Install it via Unity Hub."
    }
}

# Runs Unity.exe synchronously with -projectPath and -logFile already set. Returns the exit code.
function Invoke-Unity {
    param(
        [Parameter(Mandatory)] [string[]] $UnityArgs,
        [Parameter(Mandatory)] [string] $LogName
    )
    Assert-UnityInstalled
    Assert-UnityClosed
    $log = Join-Path $LogsDir $LogName
    if (Test-Path $log) { Remove-Item $log -Force }
    $allArgs = @('-projectPath', "`"$RepoRoot`"", '-logFile', "`"$log`"") + $UnityArgs
    Write-Step "Unity $UnityVersion $($allArgs -join ' ')"
    Write-Host "    log: $log"
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $proc = Start-Process -FilePath $UnityExe -ArgumentList $allArgs -Wait -PassThru -NoNewWindow
    $sw.Stop()
    Write-Host ("    finished in {0:mm\:ss} with exit code {1}" -f $sw.Elapsed, $proc.ExitCode)
    return $proc.ExitCode
}

# Prints the last error-looking lines of a Unity log; useful when a batch command fails.
function Show-UnityLogErrors([string]$LogName, [int]$Max = 40) {
    $log = Join-Path $LogsDir $LogName
    if (-not (Test-Path $log)) { return }
    $hits = Select-String -Path $log -Pattern 'error CS|\w+Exception: |\[BuildScript\]|Build failed|Aborting batchmode|Scripts have compiler errors|invalid dependencies' |
        Select-Object -Last $Max
    if ($hits) {
        Write-Host "--- relevant log lines ($LogName) ---" -ForegroundColor Yellow
        $hits | ForEach-Object { Write-Host $_.Line }
    }
}
