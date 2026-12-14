# SPINgen M4 — Configuration-specific smoke invocation

14 December 2026 · `modernization/net10` · Clean starting commit `3a7732015ef9cd35f6130bed17c3711fc17f5ead`

## Defect and correction

`scripts/build-release.ps1:71` builds the selected configuration. Line 29 always selected the Release smoke DLL. A Debug build could therefore run stale Release tests or fail when only Debug output existed. The only script edit changes that assignment to the following.

```powershell
$smokeTestDll = Join-Path $repoRoot "src\CEI.ReportGenerator.SmokeTests\bin\$Configuration\net8.0-windows\CEI.ReportGenerator.SmokeTests.dll"
```

Double quotes expand the validated parameter. Its default remains Release and ValidateSet still allows Debug and Release. The existing test invocation at line 77, framework directory, switches, cleanup, publishing and installer logic are unchanged.

## Local verification

Windows PowerShell 5.1.26100.10229 parsed the whole script with zero syntax errors. A temporary in-memory harness extracted the parameter block, solution and smoke path assignments, and the two actual Invoke-NativeCommand statements using the PowerShell parser. It used the existing ReleaseCommon helper and real dotnet processes. It checked the selected configuration and exact DLL path against the expected values before invocation. No full release pipeline, cleanup stage, packaging or deployment ran.

| Input | Solution build | Smoke DLL directory | Result |
| --- | --- | --- | --- |
| Parameter omitted | Release, 0 warnings and 0 errors | `bin/Release/net8.0-windows` | 860 assertions passed |
| `-Configuration Release` | Release, 0 warnings and 0 errors | `bin/Release/net8.0-windows` | 860 assertions passed |
| `-Configuration Debug` | Debug, 0 warnings and 0 errors | `bin/Debug/net8.0-windows` | 860 assertions passed |
| `-Configuration Invalid` | Rejected during binding | None | ParameterArgumentValidationError |

Each successful invocation executed the M3 suite in 52 sections. Debug ran last with a known-good Release DLL still present. The harness verified that the selected Debug path differed from the Release path and that the Release DLL hash remained unchanged.

## Verification commands

Run from the repository root. This reproduction uses the reviewed M4 line numbers and intentionally excludes every other pipeline stage. Review the line numbers before reusing it on another revision.

```powershell
$ErrorActionPreference = 'Stop'
dotnet --version
dotnet restore CEI_Report_Gen.sln --runtime win-x64
dotnet package list --project CEI_Report_Gen.sln --no-restore --include-transitive --vulnerable
dotnet package list --project tools/UpdateTemplateTags/UpdateTemplateTags.csproj --no-restore --include-transitive --vulnerable

$repoRoot = (Get-Location).Path
. ./scripts/ReleaseCommon.ps1
$tokens = $null
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile(
    (Resolve-Path scripts/build-release.ps1).Path, [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw ($errors -join [Environment]::NewLine) }
$assign = $ast.FindAll({
    param($node)
    $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and
    $node.Left.Extent.Text -in '$solution', '$smokeTestDll'
}, $false)
$commands = $ast.FindAll({
    param($node)
    $node -is [System.Management.Automation.Language.CommandAst] -and
    $node.GetCommandName() -eq 'Invoke-NativeCommand' -and
    $node.Extent.StartLineNumber -in 71,77
}, $false)
if ($assign.Count -ne 2 -or $commands.Count -ne 2 -or
    !$commands[0].Extent.Text.Contains("@('build',") -or
    !$commands[1].Extent.Text.Contains('@($smokeTestDll)')) { throw 'Check reviewed lines' }
$probe = [scriptblock]::Create((@(
    $ast.ParamBlock.Extent.Text
    $assign[0].Extent.Text
    $assign[1].Extent.Text
    'if ($Configuration -ne $expected) { throw "Unexpected configuration" }'
    'if ($smokeTestDll -cne $expectedPath) { throw "Unexpected DLL: $smokeTestDll" }'
    'Write-Output "Selected $Configuration -> $smokeTestDll"'
    '$stage = "BUILD"'
    $commands[0].Extent.Text
    '$stage = "TESTS"'
    $commands[1].Extent.Text
) -join [Environment]::NewLine))
try { & $probe -Configuration Invalid; throw 'Invalid value accepted' }
catch [System.Management.Automation.ParameterBindingException] {
    if ($_.FullyQualifiedErrorId -notmatch 'ParameterArgumentValidationError') { throw }
    "Invalid rejected: $($_.FullyQualifiedErrorId)"
}
foreach ($case in 'Default','Release','Debug') {
    $expected = if ($case -eq 'Debug') { 'Debug' } else { 'Release' }
    $expectedPath = Join-Path $repoRoot "src\CEI.ReportGenerator.SmokeTests\bin\$expected\net8.0-windows\CEI.ReportGenerator.SmokeTests.dll"
    $params = @{}
    if ($case -ne 'Default') { $params.Configuration = $case }
    if ($case -eq 'Debug') {
        $releaseHash = (Get-FileHash -LiteralPath $releasePath).Hash
        "Existing Release SHA256 before Debug $releaseHash"
    } else { $releasePath = $expectedPath }
    $log = & $probe @params
    $log | Select-String '^Selected |Build succeeded|^Assertions passed:|ALL SMOKE TESTS PASSED'
    if (!($log -match '^Assertions passed: 860$') -or !($log -match '^ALL SMOKE TESTS PASSED$')) {throw 'Unexpected smoke result'}
    "$case sections: $(($log -match '^==').Count)"
    if ($case -eq 'Debug') {
        if ($releaseHash -ne (Get-FileHash -LiteralPath $releasePath).Hash) {throw 'Release DLL changed'}
        $debugHash = (Get-FileHash -LiteralPath $expectedPath).Hash
        if ($releaseHash -eq $debugHash) {throw 'DLLs not distinct'}
        "Release preserved, Debug SHA256 $debugHash"
    }
}
```

## Preservation and other checks

- Release DLL SHA-256 before and after Debug was `D6EF3682DEDF67664AE7AAF9D7321F4DC160902354199C770FDF33BD8B18529D`. Debug was `348CB700C353D216F83AA637F9965A21CE0ADE10578804B8FC92512DA19A4D10`. These are local build fingerprints rather than cross-machine expectations.
- M1 remained effective. Inspection of all six assets files showed System.IO.Packaging 8.0.1, including both target graphs in the win-x64 solution restore. Neither transitive query reported known vulnerabilities. The utility scan used its existing assets.
- M2 still selected SDK 10.0.405. All six csproj TargetFramework values remained `net8.0-windows`. No changes to M3 smoke sources.
- Before editing and again after testing, recursively enumerated all files including hidden files below `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64`. Compared sorted repository-relative paths, byte lengths and `Get-FileHash -Algorithm SHA256` using case-sensitive Compare-Object. **476 of 476 matched**, with no additions or removals.

## Hosted CI and limitations

**PASS.** The [implementation commit](https://github.com/FossProf/CEI_Report_Gen/commit/ce60b51e73cd4bfb5c190f5e6cc15e02dfba6602) triggered [Build 49411172065](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49411172065). The Windows Release build reported zero warnings and errors and all 860 assertions passed. The push workflow invokes the smoke DLL directly. Configuration selection in the PowerShell script is covered by the local harness. The manual release workflow was not dispatched. End-to-end packaging, installation and deployment were outside M4.

## Rollback

On `modernization/net10`, revert the documentation commit followed by `git revert ce60b51`. This restores the original hardcoded Release path, so limit release-script use to Release until the correction is reapplied. Verify the diff and rerun the normal Build workflow. No main, tag, data or binary changes are required.
