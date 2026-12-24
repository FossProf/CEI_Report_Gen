# Technical Modernization M11.4a — Central Package Management Compatibility Pilot

**Assessment date:** 2026-12-24  
**Branch:** `modernization/net10`  
**Starting commit:** `13564c5a41b001d63a5d9bc1e377fad910b2478c`  
**Status:** **PASS for disposable pilot; no permanent CPM adoption recommended yet**

## Baseline and scope

The M11.3.3b hosted Build was independently confirmed successful at run `51513961714`: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51513961714. The accepted regression baseline remains 57 sections and 2,609 assertions. The pilot was performed in disposable worktrees only. No CPM file, project conversion, package lock, installer, source, template, workflow, or user NuGet configuration was changed in the primary checkout.

The six projects remain `net10.0-windows`, SDK 10.0.405/latestPatch, and the existing compiler/analyzer/dependency policies remain unchanged.

## Direct package inventory

Actual direct references are:

| Project | Package | Declared version | Metadata |
|---|---|---:|---|
| `src/CEI.ReportGenerator.Core` | `DocumentFormat.OpenXml` | `3.5.1` | unconditioned, no asset exclusions |
| `src/CEI.ReportGenerator.Core` | `System.Drawing.Common` | `10.0.16` | unconditioned, no asset exclusions |
| `src/CEI.ReportGenerator.Core` | `System.IO.Packaging` | `10.0.16` | unconditioned, no asset exclusions |
| `src/CEI.ReportImporter.Core` | `DocumentFormat.OpenXml` | `3.5.1` | unconditioned, no asset exclusions |

The other projects have no direct PackageReference. No version ranges, conditions, IncludeAssets, ExcludeAssets, PrivateAssets, or other package metadata were present on these references. Transitive OpenXML Framework remains transitive.

## Proposed source-scoped configuration

The disposable pilot used `src/Directory.Packages.props`:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="DocumentFormat.OpenXml" Version="3.5.1" />
    <PackageVersion Include="System.Drawing.Common" Version="10.0.16" />
    <PackageVersion Include="System.IO.Packaging" Version="10.0.16" />
  </ItemGroup>
</Project>
```

`tools/UpdateTemplateTags/Directory.Packages.props` forwarded explicitly with `$(MSBuildThisFileDirectory)..\..\src\Directory.Packages.props`. The utility restored and built independently with strict warnings and was not executed. A repository-root props file was not used, preserving installer isolation; the WiX project was not restored or built.

## Graph and runtime equivalence

Fresh baseline and CPM normal and `win-x64` restores were captured as separate asset graphs. For all five solution projects, semantic signatures were equivalent in both normal and RID comparisons: direct package identities, requested versions, resolved IDs/versions, dependency edges, package hashes, targets, compile/runtime assets, framework references, and pruning behavior matched. Raw JSON metadata was not required to match.

The Generator Core RID graph resolved `DocumentFormat.OpenXml/3.5.1`, `System.Drawing.Common/10.0.16`, and `System.IO.Packaging/10.0.16`; the Packaging servicing floor was preserved. Representative Release `.deps.json` files for Generator App/Core and Importer App/Core contained the same relevant package identities and versions before and after CPM.

## Sources and security

Effective sources are `nuget.org` and `Microsoft Visual Studio Offline Packages`. The valid CPM restore produced no NU1507 or other restore warning. The existing `scripts/Test-DependencySecurity.ps1` passed current normal and win-x64 coverage for all six projects, including direct and transitive dependencies; high/critical and audit-data failures remained blocking under the existing policy.

Disposable negative controls behaved as required:

- Inline `Version` on a centrally managed reference: restore exit 1, NU1008.
- Missing `PackageVersion`: restore exit 1, NU1010.
- Utility forwarding was present and effective; no direct utility package references were introduced.

All negative-control edits were restored and were not committed.

## Build and regression results

With valid disposable CPM configuration and `TreatWarningsAsErrors=true`:

- Fresh normal restore: passed.
- Strict Debug solution build: passed, 0 warnings/errors.
- Debug smoke: passed, 2,609 assertions.
- Strict Release solution build: passed, 0 warnings/errors.
- Release smoke: passed, 2,609 assertions.
- Repeated Release smoke: passed, 2,609 assertions.
- Standalone `UpdateTemplateTags` Release build: passed, 0 warnings/errors; not executed.

The pristine baseline worktree independently passed normal restore, strict Debug and Release builds, standalone utility Release build, Debug smoke, and both Release smoke executions with 2,609 assertions each. Representative restore/build times were machine-load-sensitive observations only; no performance improvement is claimed.

## Preservation and limitations

The fresh release comparison reported `artifact_files=476` and `artifact_mismatches=0`. No production data, settings, installed application, installer, or release output was accessed or modified. No new interactive UAT was performed; historical importer UAT remains outstanding.

Only this document is an authorized tracked change for M11.4a. The disposable worktrees and temporary CPM files were removed after evidence capture. CPM is **not** permanently enabled, and dependency locking, package upgrades, M10, and M11.4b were not started.

## Recommendation

The compatibility pilot supports a future narrowly scoped permanent CPM slice using the source-scoped props plus utility forwarding. That future slice should repeat the graph, audit, build, regression, and artifact checks and obtain separate authorization. This slice stops at the pilot boundary.
