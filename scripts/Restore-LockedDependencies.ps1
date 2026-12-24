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
$lockName = if ($Mode -eq 'win-x64') { 'packages.win-x64.lock.json' } else { 'packages.lock.json' }
$projects = @(
    'src/CEI.ReportGenerator.App',
    'src/CEI.ReportGenerator.Core',
    'src/CEI.ReportGenerator.SmokeTests',
    'src/CEI.ReportImporter.App',
    'src/CEI.ReportImporter.Core',
    'tools/UpdateTemplateTags'
)
$allExpectedLocks = @($projects | ForEach-Object {
    [IO.Path]::GetFullPath((Join-Path $repoRoot "$_\packages.lock.json"))
    [IO.Path]::GetFullPath((Join-Path $repoRoot "$_\packages.win-x64.lock.json"))
})
$expectedSet = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($path in $allExpectedLocks) { [void]$expectedSet.Add($path) }

function Get-RelativePath([string]$path) {
    $path.Substring($repoRoot.Length + 1).Replace('\', '/')
}

function Get-LockFiles {
    @(Get-ChildItem -LiteralPath $repoRoot -Recurse -File -Filter 'packages*.lock.json' |
        ForEach-Object { [IO.Path]::GetFullPath($_.FullName) } |
        Sort-Object)
}

function Assert-LockInventory {
    param([switch]$AfterRestore)

    $missing = @($allExpectedLocks | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })
    if ($missing.Count -gt 0) {
        $details = $missing | ForEach-Object { Get-RelativePath $_ }
        throw "Missing required lock file(s) for mode '$Mode': $($details -join ', ')"
    }

    $unexpected = @(Get-LockFiles | Where-Object { -not $expectedSet.Contains($_) })
    if ($unexpected.Count -gt 0) {
        $details = $unexpected | ForEach-Object { Get-RelativePath $_ }
        throw "Unexpected package lock file(s): $($details -join ', ')"
    }
}

Push-Location -LiteralPath $repoRoot
try {
    Assert-LockInventory

    $beforeHashes = @{}
    foreach ($path in $allExpectedLocks) {
        $beforeHashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    }

    $restoreTargets = @()
    if ($Target -in @('solution', 'all')) { $restoreTargets += 'CEI_Report_Gen.sln' }
    if ($Target -in @('utility', 'all')) { $restoreTargets += 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj' }

    $nativeExit = $null
    $nativeFailure = $null
    try {
        foreach ($restoreTarget in $restoreTargets) {
            $arguments = @(
                'restore', $restoreTarget,
                '-p:RestorePackagesWithLockFile=true',
                '-p:RestoreLockedMode=true',
                "-p:NuGetLockFilePath=$lockName",
                '-v:minimal'
            )
            if ($Mode -eq 'win-x64') { $arguments += @('-r', 'win-x64') }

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
        Assert-LockInventory -AfterRestore
        foreach ($path in $allExpectedLocks) {
            $afterHash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
            if ($afterHash -ne $beforeHashes[$path]) {
                throw "Lock file was modified during restore: $(Get-RelativePath $path)"
            }
        }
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
