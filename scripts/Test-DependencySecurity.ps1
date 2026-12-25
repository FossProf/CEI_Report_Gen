# Audit both restore graphs. Finish with normal assets for Build and the release clean step.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'DependencyLockCommon.ps1')

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$beforeHashes = Get-DependencyLockHashes -RepositoryRoot $repoRoot

function Assert-AuditCounts([string]$Path, [int]$Expected) {
    $json = Get-Content -LiteralPath $Path -Raw
    if ($json -notmatch '^\s*\{') { throw 'Expected MSBuild audit result object.' }
    $counts = ($json | ConvertFrom-Json).Properties
    if ($counts -is [array] -or
        ![object]::Equals($counts.RestoreProjectCount, "$Expected") -or
        ![object]::Equals($counts.RestoreSkippedCount, '0') -or
        ![object]::Equals($counts.RestoreProjectsAuditedCount, "$Expected")) {
        throw "Incomplete NuGet audit. Expected $Expected projects, none skipped. Check vulnerability data availability."
    }
    Write-Host "NuGet audited $Expected/$Expected projects including project references."
}

function Invoke-AuditRestore([string]$Target, [string]$Graph, [int]$Expected) {
    Write-Host "Auditing $Target ($Graph, direct and transitive)"
    $options = @(
        'msbuild', $Target, '-target:Restore', '-verbosity:quiet',
        '-property:RestoreForce=true', '-property:RestoreNoCache=true',
        '-property:RestorePackagesWithLockFile=true', '-property:RestoreLockedMode=true',
        "-property:NuGetLockFilePath=$(Get-DependencyLockName -Mode $Graph)",
        '-property:NuGetAudit=true', '-property:NuGetAuditMode=all', '-property:NuGetAuditLevel=low',
        '-warnAsError:NU1900,NU1903,NU1904,NU1905'
    )
    if ($Graph -eq 'win-x64') { $options += '-property:RuntimeIdentifier=win-x64' }

    # MSBuild cannot query properties on a solution. Check the covering project roots separately.
    if ($Expected) {
        $result = [IO.Path]::GetTempFileName()
        $options += '-getProperty:RestoreProjectCount,RestoreSkippedCount,RestoreProjectsAuditedCount'
        $options += "-getResultOutputFile:$result"
    }
    $nativeFailure = $null
    $cleanupFailure = $null
    $postflightFailure = $null
    try {
        # Do not echo raw source URLs, credentials or machine configuration from restore errors.
        $output = & dotnet @options 2>&1
        $status = $LASTEXITCODE
        foreach ($line in $output) {
            if ("$line" -match '\b(NU\d{4}|MSB\d{4}|NETSDK\d{4})\b') {
                $code = $Matches[1]
                $advisory = [regex]::Match("$line", 'GHSA-[a-z0-9-]{14}').Value
                Write-Host "$Target $code $advisory"
            }
        }
        if ($status -ne 0) {
            $nativeFailure = "NuGet audit restore failed for $Target ($Graph, exit $status)."
        }
        elseif ($Expected) {
            Assert-AuditCounts $result $Expected
        }
    }
    catch { if (-not $nativeFailure) { $nativeFailure = $_.Exception.Message } }
    if ($Expected) {
        try { Remove-Item -LiteralPath $result -Force }
        catch { $cleanupFailure = "Audit-result cleanup failed: $($_.Exception.Message)" }
    }
    try { Assert-DependencyLockPostflight -RepositoryRoot $repoRoot -BeforeHashes $beforeHashes }
    catch { $postflightFailure = $_.Exception.Message }

    $failures = @()
    if ($nativeFailure) { $failures += $nativeFailure }
    if ($cleanupFailure) { $failures += $cleanupFailure }
    if ($postflightFailure) { $failures += "Lock verification failed: $postflightFailure" }
    if ($failures.Count -gt 0) { throw ($failures -join [Environment]::NewLine) }
}

Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    Write-Host 'NU1901 low and NU1902 moderate warn. NU1903 high, NU1904 critical and NU1900/NU1905 audit failures block.'
    foreach ($graph in 'win-x64', 'normal') {
        Invoke-AuditRestore 'CEI_Report_Gen.sln' $graph 0
        # Smoke covers Generator.App, Generator.Core and Importer.Core. Importer.App completes the solution.
        Invoke-AuditRestore 'src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj' $graph 4
        Invoke-AuditRestore 'src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj' $graph 3
        Invoke-AuditRestore 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj' $graph 2
        Write-Host "Dependency audit passed for all six projects ($graph)."
    }
}
finally {
    Pop-Location
}
