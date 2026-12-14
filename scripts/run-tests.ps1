<#
.SYNOPSIS
  Runs Unity Test Framework tests in batch mode. REQUIRES UNITY TO BE CLOSED on this project.

.DESCRIPTION
  EditMode and PlayMode tests under Assets/_/Tests.
  playModeTestRunnerEnabled is 0 in the repo. Some tests run at 0. Set it to 1 to run the rest, then set it back to 0. See the README.
  Results: TestResults/<Platform>.xml (NUnit 3 format). Log: Logs/tests-<platform>.log.
  Exit codes from Unity: 0 = all passed, 2 = some tests failed, 3 = run error (compile error etc).

.EXAMPLE
  .\scripts\run-tests.ps1                       # EditMode
  .\scripts\run-tests.ps1 -Platform PlayMode
  .\scripts\run-tests.ps1 -Platform All
  .\scripts\run-tests.ps1 -Filter ResourceManagerTests
#>
param(
    [ValidateSet('EditMode', 'PlayMode', 'All')] [string] $Platform = 'EditMode',
    [string] $Filter = ''
)
. "$PSScriptRoot\_common.ps1"

$resultsDir = Join-Path $RepoRoot 'TestResults'
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

# Tests under Assets/_/Tests/Flagged are compiled only with this symbol. The editor defines
# UNITY_INCLUDE_TESTS even when playModeTestRunnerEnabled is 0, and those files then fail to
# compile because the test framework is not referenced. The symbol stays off in the repo.
# This script turns it on for the run when the flag is 1, then turns it off again.
$fullTestSymbol = 'GREENCITY_FULL_TESTS'
$projectSettings = Join-Path $RepoRoot 'ProjectSettings\ProjectSettings.asset'

function Test-PlayModeRunnerEnabled {
    $text = [System.IO.File]::ReadAllText($projectSettings)
    return $text -match 'playModeTestRunnerEnabled: 1'
}

function Set-FullTestSymbol([bool]$Enabled) {
    $symbol = $fullTestSymbol
    $text = [System.IO.File]::ReadAllText($projectSettings)
    $pattern = '(?m)^(?<indent>    )(?<name>[^:\r\n]+):(?<value>[^\r\n]*)'
    $updated = [regex]::Replace($text, $pattern, {
        param($m)
        if ($m.Index -lt $text.IndexOf('scriptingDefineSymbols:') -or $m.Index -gt $text.IndexOf('additionalCompilerArguments:')) { return $m.Value }
        $value = $m.Groups['value'].Value.Trim()
        $parts = @()
        if ($value) { $parts = @($value.Split(';') | ForEach-Object { $_.Trim() } | Where-Object { $_ -and $_ -ne $symbol }) }
        if ($Enabled) { $parts += $symbol }
        $joined = ($parts -join ';')
        $joined = ' ' + $joined
        return $m.Groups['indent'].Value + $m.Groups['name'].Value + ':' + $joined
    })
    if ($updated -ne $text) {
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [System.IO.File]::WriteAllText($projectSettings, $updated, $utf8)
    }
}

function Show-Results([string]$xmlPath) {
    if (-not (Test-Path $xmlPath)) { Write-Host "    (no results file written: $xmlPath)" -ForegroundColor Red; return }
    [xml]$xml = Get-Content $xmlPath
    $run = $xml.'test-run'
    Write-Host ("    total={0} passed={1} failed={2} skipped={3} duration={4}s" -f $run.total, $run.passed, $run.failed, $run.skipped, $run.duration)
    $cases = $xml.SelectNodes('//test-case')
    foreach ($c in $cases) {
        $color = if ($c.result -eq 'Passed') { 'Green' } elseif ($c.result -eq 'Failed') { 'Red' } else { 'Yellow' }
        Write-Host ("    [{0}] {1}" -f $c.result, $c.fullname) -ForegroundColor $color
        if ($c.result -eq 'Failed') {
            $msg = $c.failure.message.'#cdata-section'
            if ($msg) { ($msg -split "`n" | Select-Object -First 6) | ForEach-Object { Write-Host "        $_" -ForegroundColor DarkRed } }
        }
    }
}

$platforms = if ($Platform -eq 'All') { @('EditMode', 'PlayMode') } else { @($Platform) }
$worst = 0
$includeFlagged = Test-PlayModeRunnerEnabled
if ($includeFlagged) { Write-Host "playModeTestRunnerEnabled is 1; including Assets/_/Tests/Flagged for this run." }
Set-FullTestSymbol $includeFlagged
try {
foreach ($p in $platforms) {
    $xml = Join-Path $resultsDir "$p.xml"
    if (Test-Path $xml) { Remove-Item $xml -Force }
    $unityArgs = @('-batchmode', '-runTests', '-testPlatform', $p, '-testResults', "`"$xml`"")
    if ($p -eq 'EditMode') { $unityArgs += '-nographics' }   # PlayMode needs a graphics device for the real scenes
    if ($Filter) { $unityArgs += @('-testFilter', $Filter) }
    $code = Invoke-Unity -UnityArgs $unityArgs -LogName "tests-$($p.ToLower()).log"
    Write-Step "$p results"
    Show-Results $xml
    if ($code -ne 0) { Show-UnityLogErrors "tests-$($p.ToLower()).log" }
    if ($code -gt $worst) { $worst = $code }
}

if ($worst -eq 0) { Write-Host "TESTS OK" -ForegroundColor Green } else { Write-Host "TESTS FAILED (exit $worst)" -ForegroundColor Red }
exit $worst
} finally {
    Set-FullTestSymbol $false
}
