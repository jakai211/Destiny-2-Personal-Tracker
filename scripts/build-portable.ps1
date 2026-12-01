[CmdletBinding()]
param([switch]$RunChecks)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $projectRoot 'artifacts\win-x64'
$projectFile = Join-Path $projectRoot 'src\DestinyCompanion\DestinyCompanion.csproj'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK to build this project. The published app needs no separate runtime.'
}
& dotnet publish $projectFile -p:PublishProfile=Portable -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'Portable build failed.' }
$appFile = Join-Path $publishDir 'DestinyCompanion.exe'
if (-not (Test-Path -LiteralPath $appFile)) { throw 'Published executable was not found.' }
if ($RunChecks) {
    $checkDir = Join-Path $projectRoot ('artifacts\checks-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $checkDir -Force | Out-Null
    $process = Start-Process -FilePath $appFile -ArgumentList ('--self-test "' + $checkDir + '"') -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Packaged checks failed with exit code $($process.ExitCode)." }
    $report = Join-Path $checkDir 'tests.txt'
    if (-not (Test-Path -LiteralPath $report)) { throw 'Packaged checks did not produce a report.' }
    Get-Content -LiteralPath $report
}
$archive = Join-Path $projectRoot 'artifacts\Destiny-2-Personal-Tracker-win-x64.zip'
Compress-Archive -LiteralPath $appFile -DestinationPath $archive -Force
Get-FileHash -LiteralPath $appFile -Algorithm SHA256 | Format-List
Write-Host "Portable executable: $appFile"
Write-Host "Shareable ZIP: $archive"
