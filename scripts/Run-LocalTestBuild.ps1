[CmdletBinding()]
param(
    [string]$OutputRoot = '',
    [int]$LaunchTimeoutSeconds = 30
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot

function Invoke-Checked {
    param([string]$FilePath, [string[]]$Arguments)
    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$FilePath exited with code $LASTEXITCODE."
    }
}

function Get-LockHashes {
    $hashes = @{}
    foreach ($path in (git ls-files '*packages.lock.json' '*packages.win-x64.lock.json')) {
        if ([string]::IsNullOrWhiteSpace($path)) { continue }
        $hashes[$path] = (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash
    }
    return $hashes
}

function Assert-SameHashes {
    param([hashtable]$Before)
    $after = Get-LockHashes
    if ($Before.Count -ne 12 -or $after.Count -ne 12) {
        throw "Expected twelve dependency locks; before=$($Before.Count), after=$($after.Count)."
    }
    foreach ($path in $Before.Keys) {
        if (!$after.ContainsKey($path) -or $Before[$path] -ne $after[$path]) {
            throw "Dependency lock changed: $path"
        }
    }
}

$branch = (git branch --show-current).Trim()
$commit = (git rev-parse HEAD).Trim()
if ($branch -ne 'feature/application-modernization') {
    throw "Expected feature/application-modernization, found '$branch'."
}

$appProject = Join-Path $repoRoot 'src\CEI.ReportGenerator.App\CEI.ReportGenerator.App.csproj'
$projectText = Get-Content -LiteralPath $appProject -Raw
if ($projectText -notmatch '<OutputType>WinExe</OutputType>' -or
    $projectText -notmatch '<TargetFramework>net10\.0-windows</TargetFramework>') {
    throw 'Generator project is not the expected WinExe net10.0-windows project.'
}

$locksBefore = Get-LockHashes
$artifactManifest = Join-Path $repoRoot 'docs\verification\Release-Artifact-Preservation-Baseline.json'
$artifactManifestHashBefore = (Get-FileHash -Algorithm SHA256 -LiteralPath $artifactManifest).Hash
$sdk = (& dotnet --version).Trim()

Write-Host 'BUILD: starting locked restore'
Invoke-Checked (Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe') @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repoRoot 'scripts\Restore-LockedDependencies.ps1'), '-Mode', 'win-x64', '-Target', 'solution')
Assert-SameHashes $locksBefore

Write-Host 'BUILD: starting Release build'
Invoke-Checked 'dotnet' @('build', 'CEI_Report_Gen.sln', '--configuration', 'Release', '--no-restore', '-p:TreatWarningsAsErrors=true')

if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ')
    $OutputRoot = Join-Path $repoRoot "artifacts\test-build\SPINgen-F1.4-$($commit.Substring(0,8))-$stamp-win-x64"
}
$publishDir = [IO.Path]::GetFullPath($OutputRoot)
if (Test-Path -LiteralPath $publishDir) {
    throw "Refusing to overwrite existing test-build directory: $publishDir"
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

Write-Host 'PUBLISH: starting self-contained win-x64 publish'
Invoke-Checked 'dotnet' @('publish', $appProject, '--configuration', 'Release', '--runtime', 'win-x64', '--self-contained', 'true', '--no-restore', '--output', $publishDir)
Assert-SameHashes $locksBefore

$exe = Join-Path $publishDir 'CEI.ReportGenerator.App.exe'
if (!(Test-Path -LiteralPath $exe)) { throw "Published executable was not created: $exe" }
$fileInfo = Get-ChildItem -LiteralPath $publishDir -File -Recurse
$exeHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $exe).Hash
$manifest = [ordered]@{
    productName = 'SPINgen'
    sourceCommit = $commit
    branch = $branch
    configuration = 'Release'
    targetFramework = 'net10.0-windows'
    runtimeIdentifier = 'win-x64'
    selfContained = $true
    sdkVersion = $sdk
    buildTimestampUtc = (Get-Date).ToUniversalTime().ToString('o')
    executablePath = $exe
    publishedFileCount = $fileInfo.Count
    publishedBytes = [int64](($fileInfo | Measure-Object -Property Length -Sum).Sum)
    executableSha256 = $exeHash
}
$manifestPath = Join-Path $publishDir 'SPINgen-F1.4-TestBuild-Manifest.json'
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

$existing = @(Get-Process -Name 'CEI.ReportGenerator.App' -ErrorAction SilentlyContinue)
if ($existing.Count -gt 0) {
    Write-Host 'Existing SPINgen processes detected (not terminated):'
    $existing | ForEach-Object { Write-Host "  PID=$($_.Id) Path=$($_.Path) Window=$($_.MainWindowTitle)" }
}

$profileStamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ')
$profileRoot = Join-Path ([IO.Path]::GetTempPath()) "spingen-f14-test-profile-$($commit.Substring(0,8))-$profileStamp"
New-Item -ItemType Directory -Force -Path (Join-Path $profileRoot 'Local'), (Join-Path $profileRoot 'Roaming') | Out-Null
$start = [Diagnostics.Stopwatch]::StartNew()
$previousLocalAppData = $env:LOCALAPPDATA
$previousAppData = $env:APPDATA
$env:LOCALAPPDATA = Join-Path $profileRoot 'Local'
$env:APPDATA = Join-Path $profileRoot 'Roaming'
try {
    $process = Start-Process -FilePath $exe -WorkingDirectory $publishDir -WindowStyle Normal -PassThru
}
finally {
    $env:LOCALAPPDATA = $previousLocalAppData
    $env:APPDATA = $previousAppData
}

$verified = $false
while ($start.Elapsed.TotalSeconds -lt $LaunchTimeoutSeconds) {
    Start-Sleep -Milliseconds 250
    if ($process.HasExited) { break }
    $process.Refresh()
    if ($process.MainWindowHandle -ne [IntPtr]::Zero) {
        $verified = $true
        break
    }
}
$start.Stop()
Assert-SameHashes $locksBefore
$artifactManifestHashAfter = (Get-FileHash -Algorithm SHA256 -LiteralPath $artifactManifest).Hash
if ($artifactManifestHashBefore -ne $artifactManifestHashAfter) { throw 'Artifact preservation manifest changed.' }
if (!$verified) {
    $state = if ($process.HasExited) { "exited with code $($process.ExitCode)" } else { 'remained alive without a main window' }
    throw "LAUNCH: FAIL; $state after $([math]::Round($start.Elapsed.TotalSeconds,2)) seconds."
}
Start-Sleep -Seconds 2
$process.Refresh()
if ($process.HasExited -or $process.MainWindowHandle -eq [IntPtr]::Zero) {
    throw 'LAUNCH: FAIL; the new process did not retain its main window after initialization.'
}

Write-Host 'BUILD: PASS'
Write-Host 'PUBLISH: PASS'
Write-Host 'LAUNCH: PASS'
Write-Host 'WINDOW: PASS'
Write-Host "TEST BUILD: $publishDir"
Write-Host "EXECUTABLE: $exe"
Write-Host "MANIFEST: $manifestPath"
Write-Host "PID: $($process.Id)"
Write-Host "WINDOW TITLE: $($process.MainWindowTitle)"
Write-Host "MAIN WINDOW HANDLE: $($process.MainWindowHandle)"
Write-Host "LAUNCH ELAPSED: $([math]::Round($start.Elapsed.TotalSeconds,2)) seconds"
Write-Host 'PRODUCT-OWNER UAT: READY'
