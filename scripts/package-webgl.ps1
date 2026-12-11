<#
.SYNOPSIS
  Builds the WebGL player and packs an itch.io zip. Does not upload.

.DESCRIPTION
  Runs scripts/build-webgl.ps1, then zips the contents of Build/WebGL so index.html is at the
  zip root and every path uses forward slashes (itch.io rejects a zip made by Compress-Archive).
  Any .zip already sitting in Build/WebGL, including the old February archive, is left out.
  The archive is written next to that folder: Build/GreenCityMayor_WebGL_<date>.zip.
  Close the Unity editor first. Pass -ZipOnly to pack the WebGL folder that is already there.

.EXAMPLE
  .\scripts\package-webgl.ps1
  .\scripts\package-webgl.ps1 -ZipOnly
#>
param(
    [switch] $Development,
    [switch] $ZipOnly
)
. "$PSScriptRoot\_common.ps1"

if (-not $ZipOnly) {
    $buildArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'build-webgl.ps1'))
    if ($Development) { $buildArgs += '-Development' }
    & powershell @buildArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$webgl = Join-Path $RepoRoot 'Build\WebGL'
$index = Join-Path $webgl 'index.html'
if (-not (Test-Path $index)) { throw "No WebGL build at $index." }

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$stamp = (Get-Date).ToString('ddMMMyyyy', [Globalization.CultureInfo]::InvariantCulture)
$zipPath = Join-Path $RepoRoot "Build\GreenCityMayor_WebGL_$stamp.zip"
$suffix = 'b'
while (Test-Path $zipPath) {
    $zipPath = Join-Path $RepoRoot "Build\GreenCityMayor_WebGL_$stamp$suffix.zip"
    $suffix = [char]([int][char]$suffix + 1)
}

Write-Step "Packing $zipPath"
$archive = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    $files = Get-ChildItem $webgl -Recurse -File | Where-Object { $_.Extension -ne '.zip' }
    foreach ($file in $files) {
        $entry = $file.FullName.Substring($webgl.Length).TrimStart('\', '/').Replace('\', '/')
        $level = if ($file.Extension -eq '.gz') {
            [System.IO.Compression.CompressionLevel]::NoCompression
        } else {
            [System.IO.Compression.CompressionLevel]::Optimal
        }
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry, $level)
    }
}
finally {
    $archive.Dispose()
}

$check = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $names = @($check.Entries | ForEach-Object { $_.FullName })
}
finally {
    $check.Dispose()
}
$bad = @($names | Where-Object { $_ -match '\\' -or $_.ToLower().EndsWith('.zip') })
if ($bad.Count -gt 0) { throw "Zip has entries itch.io will reject: $($bad -join ', ')" }
if ($names -notcontains 'index.html') { throw "index.html is not at the zip root." }

$mb = [math]::Round((Get-Item $zipPath).Length / 1MB, 1)
Write-Host "PACKAGE OK -> $zipPath ($mb MB, $($names.Count) files)" -ForegroundColor Green
Write-Host "Upload that zip to itch.io as an HTML game. This script does not upload it."
