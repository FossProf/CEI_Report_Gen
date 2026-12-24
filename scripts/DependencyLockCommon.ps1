Set-StrictMode -Version Latest

function Get-DependencyLockProjects {
    return @(
        'src/CEI.ReportGenerator.App',
        'src/CEI.ReportGenerator.Core',
        'src/CEI.ReportGenerator.SmokeTests',
        'src/CEI.ReportImporter.App',
        'src/CEI.ReportImporter.Core',
        'tools/UpdateTemplateTags'
    )
}

function Get-DependencyLockPaths {
    param([Parameter(Mandatory = $true)][string]$RepositoryRoot)

    $root = [IO.Path]::GetFullPath($RepositoryRoot)
    return @((Get-DependencyLockProjects) | ForEach-Object {
        [IO.Path]::GetFullPath((Join-Path $root "$_\packages.lock.json"))
        [IO.Path]::GetFullPath((Join-Path $root "$_\packages.win-x64.lock.json"))
    })
}

function Get-DependencyLockName {
    param([ValidateSet('normal', 'win-x64')][string]$Mode)
    if ($Mode -eq 'win-x64') { return 'packages.win-x64.lock.json' }
    return 'packages.lock.json'
}

function Get-DependencyLockRelativePath {
    param(
        [Parameter(Mandatory = $true)][string]$RepositoryRoot,
        [Parameter(Mandatory = $true)][string]$Path
    )
    $root = [IO.Path]::GetFullPath($RepositoryRoot).TrimEnd('\') + '\'
    return ([IO.Path]::GetFullPath($Path)).Substring($root.Length).Replace('\', '/')
}

function Get-DependencyLockFiles {
    param([Parameter(Mandatory = $true)][string]$RepositoryRoot)
    return @(
        Get-ChildItem -LiteralPath ([IO.Path]::GetFullPath($RepositoryRoot)) -Recurse -File -Filter 'packages*.lock.json' |
            ForEach-Object { [IO.Path]::GetFullPath($_.FullName) } |
            Sort-Object
    )
}

function Assert-DependencyLockInventory {
    param(
        [Parameter(Mandatory = $true)][string]$RepositoryRoot,
        [ValidateSet('normal', 'win-x64')][string]$Mode = 'normal'
    )
    $expected = @(Get-DependencyLockPaths -RepositoryRoot $RepositoryRoot)
    $expectedSet = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($path in $expected) { [void]$expectedSet.Add($path) }

    $missing = @($expected | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })
    if ($missing.Count -gt 0) {
        $details = $missing | ForEach-Object { Get-DependencyLockRelativePath -RepositoryRoot $RepositoryRoot -Path $_ }
        throw "Missing required lock file(s) for mode '$Mode': $($details -join ', ')"
    }

    $unexpected = @(Get-DependencyLockFiles -RepositoryRoot $RepositoryRoot | Where-Object { -not $expectedSet.Contains($_) })
    if ($unexpected.Count -gt 0) {
        $details = $unexpected | ForEach-Object { Get-DependencyLockRelativePath -RepositoryRoot $RepositoryRoot -Path $_ }
        throw "Unexpected package lock file(s): $($details -join ', ')"
    }
    return $expected
}

function Get-DependencyLockHashes {
    param([Parameter(Mandatory = $true)][string]$RepositoryRoot)
    $hashes = @{}
    foreach ($path in (Assert-DependencyLockInventory -RepositoryRoot $RepositoryRoot)) {
        $hashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    }
    return $hashes
}

function Assert-DependencyLockPostflight {
    param(
        [Parameter(Mandatory = $true)][string]$RepositoryRoot,
        [Parameter(Mandatory = $true)][hashtable]$BeforeHashes
    )
    $paths = @(Assert-DependencyLockInventory -RepositoryRoot $RepositoryRoot)
    foreach ($path in $paths) {
        $afterHash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        if ($afterHash -ne $BeforeHashes[$path]) {
            throw "Lock file was modified during restore: $(Get-DependencyLockRelativePath -RepositoryRoot $RepositoryRoot -Path $path)"
        }
    }
}

function Get-DependencyLockRestoreProperties {
    param([ValidateSet('normal', 'win-x64')][string]$Mode)
    $properties = @(
        '-p:RestorePackagesWithLockFile=true',
        '-p:RestoreLockedMode=true',
        "-p:NuGetLockFilePath=$(Get-DependencyLockName -Mode $Mode)"
    )
    if ($Mode -eq 'win-x64') { $properties += '-r', 'win-x64' }
    return $properties
}
