[CmdletBinding()]
param(
    [ValidateSet('normal', 'win-x64')]
    [string]$Mode = 'normal',

    [ValidateSet('solution', 'utility', 'all')]
    [string]$Target = 'all'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'DependencyLockCommon.ps1')

Push-Location -LiteralPath $repoRoot
try {
    $allExpectedLocks = @(Assert-DependencyLockInventory -RepositoryRoot $repoRoot -Mode $Mode)
    $beforeHashes = Get-DependencyLockHashes -RepositoryRoot $repoRoot

    $restoreTargets = @()
    if ($Target -in @('solution', 'all')) { $restoreTargets += 'CEI_Report_Gen.sln' }
    if ($Target -in @('utility', 'all')) { $restoreTargets += 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj' }

    $nativeExit = $null
    $nativeFailure = $null
    try {
        foreach ($restoreTarget in $restoreTargets) {
            $arguments = @('restore', $restoreTarget) + @(Get-DependencyLockRestoreProperties -Mode $Mode) + @('-v:minimal')

            Write-Host ("dotnet " + ($arguments -join ' '))
            $nativeOutput = & dotnet @arguments 2>&1
            $nativeExit = $LASTEXITCODE
            $nativeOutput | ForEach-Object { Write-Host $_ }
            if ($nativeExit -ne 0) {
                $nativeFailure = "Native locked restore failed with exit code $nativeExit."
                break
            }
        }
    }
    catch {
        $nativeFailure = "Native locked restore invocation or output processing failed: $($_.Exception.Message)"
    }

    $postflightError = $null
    try {
        Assert-DependencyLockPostflight -RepositoryRoot $repoRoot -BeforeHashes $beforeHashes
    }
    catch {
        $postflightError = $_
    }

    $failures = @()
    if ($nativeFailure) { $failures += $nativeFailure }
    if ($postflightError) { $failures += "Postflight lock verification failed: $postflightError" }
    if ($failures.Count -gt 0) { throw ($failures -join [Environment]::NewLine) }
    Write-Host "Locked restore and lock immutability verification passed ($Mode, $Target)."
}
finally {
    Pop-Location
}
