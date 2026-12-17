# M9.3 Automated dependency vulnerability auditing

## Starting point

Started on clean `modernization/net10` at `97fbf65d1afac6b554e0b970c38612d94a260046`. Reviewed the M1 through M9.2 history, solution membership, project references and packages, global.json, NuGet settings, both workflows and the release restore and publish sequence. The [accepted M9.2 Build](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50090552894) selected SDK 10.0.405 under `latestPatch`, used Windows Desktop 10.0.16 and passed 53 sections and 868 assertions with zero compiler warnings or errors. The existing SHA pins, `contents: read` and `persist-credentials: false` remain in effect.

## Native audit and policy

[Microsoft's NuGet audit guide](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) describes transitive audit mode, warning policy and the restore task's coverage counts. Local MSBuild evaluation under 10.0.405 reported `NuGetAudit=true`, `NuGetAuditMode=all` and `NuGetAuditLevel=low` for the .NET 10 project. The gate sets all three explicitly on every restore.

| Diagnostic | Meaning | Gate |
| --- | --- | --- |
| [NU1900](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1900) | Vulnerability data retrieval error | Block |
| [NU1901, NU1902](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1901-nu1904) | Low, moderate | Report and continue |
| NU1903, NU1904 | High, critical | Block |
| [NU1905](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1905) | Configured audit source provides no vulnerability data | Block |

NuGet supports selective `WarningsAsErrors` for PackageReference. The gate uses [MSBuild's command-line `-warnAsError`](https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-command-line-reference) with the four blocking codes, preserving existing project warning policies including NU1605. The process exit code enforces the policy. The script displays target, graph, diagnostic codes and recognizable GHSA IDs while withholding raw source messages. No advisory exceptions, suppressions or replacement scanner were added.

[dotnet package list](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-package-list) supports `--vulnerable --include-transitive --format json --output-version 1` for structured reporting. A successful listing alone cannot certify a clean audit. The gate uses native restore diagnostics and [MSBuild property output](https://learn.microsoft.com/en-us/visualstudio/msbuild/evaluate-items-and-properties) instead. Console language has no role in the pass decision.

## Data availability

No repository NuGet configuration or explicit local `auditSources` entries were present. The effective local package sources were nuget.org (`https://api.nuget.org/v3/index.json`) and Microsoft Visual Studio Offline Packages. Under [NuGet's fallback rules](https://learn.microsoft.com/en-us/nuget/reference/nuget-config-file#auditsources), package sources double as audit sources when audit sources are absent. NuGet.org supplies VulnerabilityInfo. An offline package folder has no advisory database. NuGet implicitly omits NU1905 in fallback mode, so promoting NU1905 alone is insufficient. A temporary offline-only source returned successful restore but zero audited projects out of two.

The script requires usable audit coverage for every counted project. No data, skipped audits and invalid counts fail even with a zero restore exit. A populated advisory database with no matching advisories passes. A successful audit reflects the data supplied by the effective sources at that time. Counts do not prove independent completeness or freshness of upstream advisories. A feed outage can intentionally stop CI.

## Implementation and ordering

`scripts/Test-DependencySecurity.ps1` resolves the checkout from its script directory, restores with force and no cache, and checks [win-x64 and normal resolution](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-restore) in that order. Each pass invokes `dotnet msbuild -target:Restore` for `CEI_Report_Gen.sln` and the project roots below. The RID pass sets `RuntimeIdentifier=win-x64`. The normal pass leaves the default graph ready for compilation.

MSBuild rejected `-getProperty` on the solution with MSB1063. The extra project restores provide overlapping coverage and native counts without importing shared build targets or changing NuGet configuration.

| Restore root | Required audited count | Coverage including references |
| --- | ---: | --- |
| CEI.ReportGenerator.SmokeTests | 4 | Smoke tests, Generator.App, Generator.Core, Importer.Core |
| CEI.ReportImporter.App | 3 | Importer.App, Importer.Core, Generator.Core |
| tools/UpdateTemplateTags/UpdateTemplateTags.csproj | 2 | Utility, Generator.Core |

For each root, `RestoreProjectCount` and `RestoreProjectsAuditedCount` must equal the expected count and `RestoreSkippedCount` must be zero. The script removes temporary JSON results in a finally block. Revisit the roots and counts when solution membership or project references change. The utility is never executed.

Both `.github/workflows/build.yml` and `.github/workflows/release.yml` add one PowerShell step immediately after SDK/runtime verification. PyYAML BaseLoader comparison and a separate normalized text comparison matched the baseline exactly after inserting that step. Build retains its normal restore, Release compilation and smoke command. Release Build still starts the existing script with a clean check and clean step, restores win-x64, builds, tests and publishes self-contained from that restore. An unhandled audit failure fails the step. Subsequent steps retain [GitHub's default success condition](https://docs.github.com/en/actions/reference/workflows-and-actions/expressions#status-check-functions), so compilation or release packaging and upload cannot proceed after failure. No release dispatch was performed.

## Verification

**Real-source integration.** Ran `scripts/Test-DependencySecurity.ps1` under Windows PowerShell with SDK 10.0.405. Both graphs completed with 4/4, 3/3 and 2/2 audited, no skips, no audit diagnostics and exit 0. The final normal asset trees matched the accepted snapshots. Separately ran `dotnet restore` with `--force --no-cache` for the solution and utility, first with `--runtime win-x64` and then without a RID. Cross-checked each with `dotnet package list --project <target> --no-restore --include-transitive --vulnerable`. Five solution projects plus one utility reported no known vulnerable packages in both passes.

Compared package lists and complete `project.assets.json` target trees with the accepted snapshots. Six normal target entries and twelve entries in the runtime restore (six base and six win-x64) matched. All projects retain `net10.0-windows`, OpenXML and Framework 3.5.1. The four non-WPF package graphs retain Packaging, Drawing.Common and SystemEvents 10.0.16. Generator.Core still explicitly references Packaging 10.0.16.

**Native enforcement with simulated inputs.** Ran the actual script from outside an isolated copy of the solution and project declarations. A disposable loopback NuGet V3 service supplied synthetic vulnerability records for the existing transitive DocumentFormat.OpenXml.Framework 3.5.1 package. These records are test inputs only. No vulnerable packages were added or executed. The service and test-only settings were confined to the fixture. These tests exercise NuGet's actual restore and diagnostic handling independently of the real advisory service.

| Fixture | Observation | Script exit |
| --- | --- | ---: |
| Synthetic high | NU1903 blocked | 1 |
| Synthetic critical | NU1904 blocked | 1 |
| Low and moderate together | NU1901 and NU1902 reported on both graphs | 0 |
| Advisory page unavailable (HTTP 404) | NU1900 and NU1905 blocked | 1 |
| Explicit source without VulnerabilityInfo | NU1905 blocked | 1 |
| Empty advisory database | Restore succeeded, insufficient audited count blocked | 1 |
| Invalid solution in disposable copy | MSB5010 blocked | 1 |

**Synthetic validator checks.** Invoked the script's exact count-checking function in separate temporary PowerShell processes. Invalid JSON, a missing count, an array-valued count and a skipped project each returned 1. A valid 4/4 result with zero skipped returned 0. These checks exercise only the parser and policy.

**Regression.** After normal restores, built the solution in Debug and Release with `--no-restore --no-incremental` and ran each corresponding smoke DLL. Both builds had zero warnings and errors. Each run passed 53 sections and 868 assertions. The standalone UpdateTemplateTags Release build had zero warnings and errors. The final validation run repeated the builds and smoke tests after the stricter count check.

**Preservation.** Compared the starting inventory with M9.2 and repeated the comparison after testing. All 476 files under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` matched by case-sensitive relative path, byte length and SHA-256. Removed the M9.3 temporary directory including fixtures, test sources, snapshots and logs. No production data access, installation or deployment occurred.

## Hosted evidence and limitations

Implementation `ba0f7391d64b0a5205b53894be9fbfe76f03227a` triggered [Build 50093300375](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093300375). [Job build-and-test 154445029032](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093300375/job/154445029032) concluded **success**. The token group listed only Contents and Metadata read. Checkout succeeded with persistence disabled and removed authentication. The job selected SDK 10.0.405 and listed Windows Desktop 10.0.16. The PowerShell audit logged direct and transitive solution and utility checks, 4/4, 3/3 and 2/2 for both win-x64 and normal, and both six-project success messages. The subsequent restore, Release build (zero warnings and errors), 53 smoke sections, 868 assertions and cleanup succeeded.

Only the push path ran on GitHub. Blocking cases ran locally. Release checks were limited to YAML and script inspection, structural comparison and local audit execution. End-to-end release packaging and artifact upload remain deferred. The gate covers the six requested projects. It does not audit the separate WiX installer toolchain or lock future package resolution.

## Rollback

From clean `modernization/net10`, run `git revert ba0f7391d64b0a5205b53894be9fbfe76f03227a`. Compare both workflows with `97fbf65`, verify the audit script is removed, push the revert to the same branch and check Build. This removes automated enforcement and retains the M9.2 security controls. Leave main and the baseline tag unchanged.
