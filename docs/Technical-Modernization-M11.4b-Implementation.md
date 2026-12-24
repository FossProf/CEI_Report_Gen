# Technical Modernization M11.4b — Permanent Central Package Management

**Implementation date:** 2026-12-24  
**Branch:** `modernization/net10`  
**Starting commit:** `3d8be68c4ebf290bc6d84f6b1c145a7bfb0bdbe6`  
**Status:** Implementation complete; awaiting technical review

## Preflight

The accepted M11.4a hosted Build was independently verified as run `51615661303`, conclusion **success**: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51615661303. The permanent regression baseline remains 57 sections and 2,609 assertions. The six projects remain `net10.0-windows`; SDK pinning, compiler settings, nullable/implicit-usings configuration, CA2213 enforcement, dependency policy, and package versions are unchanged.

## Permanent configuration

Exactly five tracked files are authorized and changed:

1. `src/Directory.Packages.props`
2. `tools/UpdateTemplateTags/Directory.Packages.props`
3. `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`
4. `src/CEI.ReportImporter.Core/CEI.ReportImporter.Core.csproj`
5. this document

The source-scoped central file is:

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

The utility forwarding file imports `$(MSBuildThisFileDirectory)..\..\src\Directory.Packages.props`. Generator Core and Importer Core lost only their existing inline `Version` attributes; identities, project references, target frameworks, and other metadata were preserved. No repository-root props file exists, so the WiX installer remains isolated.

## Effective configuration and inventory

MSBuild inspection confirmed `ManagePackageVersionsCentrally=true` for Generator App, Generator Core, SmokeTests, Importer App, Importer Core, and UpdateTemplateTags. `CentralPackageTransitivePinningEnabled` is unset, no `VersionOverride` exists, and exactly three central package declarations cover the four existing direct PackageReferences. The utility receives all three versions through the forwarding import and has no direct PackageReference of its own.

Direct topology is unchanged: Generator Core owns OpenXML 3.5.1, Drawing.Common 10.0.16, and Packaging 10.0.16; Importer Core owns OpenXML 3.5.1. Versions remain unbracketed minimum-inclusive requirements, not exact-version ranges. No transitive package was centrally declared.

## Fresh graph and audit verification

Fresh baseline and CPM normal and `win-x64` restores were captured separately for all five solution projects and the standalone utility. Semantic signatures were equivalent for every project in both normal and RID comparisons: direct IDs, requested versions, resolved IDs/versions, dependency edges, content hashes, compile/runtime/native assets, framework references, runtime targets, and framework pruning. Raw `project.assets.json` metadata was allowed to differ for legitimate CPM bookkeeping.

Generator Core resolved `DocumentFormat.OpenXml/3.5.1`, `System.Drawing.Common/10.0.16`, and `System.IO.Packaging/10.0.16` in both graph modes. The direct Packaging 10.0.16 security servicing floor was preserved. Representative Release `.deps.json` comparisons for Generator App, Importer App, and UpdateTemplateTags showed identical relevant package identities and versions before and after CPM.

The existing `scripts/Test-DependencySecurity.ps1` passed fresh current audits for all six projects in both normal and `win-x64` modes. NuGet audit, transitive coverage, severity policy, blocking high/critical behavior, audit-data failures, and coverage checks were unchanged. Effective sources remain nuget.org and Visual Studio Offline Packages; no NU1507 or other source warning was introduced.

## Negative controls

All controls were disposable and removed:

- Reintroduced inline `Version` on OpenXML: restore exit 1 with NU1008.
- Removed the central Drawing.Common declaration: restore exit 1 with NU1010.
- Removed utility forwarding: effective `ManagePackageVersionsCentrally` became empty, `PackageVersion` became empty, and utility restore still exited 0 because it has no direct package references. Restoring the import returned `ManagePackageVersionsCentrally=true` and all three central versions.

## Analyzer, build, and regression verification

The committed root `.editorconfig` was preserved. A forced temporary Recommended-mode rebuild emitted no CA2000 or CA2213 diagnostics. Raw repeated-project output was 54 CA1305 and 4 CA1001 lines; deduplicated against the accepted M11.3.3b inventory, there were no new production locations (accepted unique inventory: CA1305 27, CA1001 2, CA2213 0). CA2000 remains deferred and was not enabled.

Current CPM verification in an isolated checkout produced:

- Normal restore: passed.
- Strict Debug solution build: passed, 0 warnings/errors.
- Debug smoke: passed, 2,609 assertions.
- Strict Release solution build: passed, 0 warnings/errors.
- Release smoke: passed, 2,609 assertions.
- Repeated Release smoke: passed, 2,609 assertions.
- Standalone UpdateTemplateTags Release build: passed, 0 warnings/errors; not executed.

The pristine baseline checkout independently passed normal/RID restores, strict Debug and Release solution builds, standalone utility Release build, Debug smoke, and both Release smoke runs with 2,609 assertions. The primary checkout's existing Release binary lock was not disturbed; isolated verification supplied the current Release evidence.

Representative machine-load-sensitive measurements were: baseline restore 1,475 ms, CPM restore 1,436 ms, baseline Release build 2,312 ms, CPM Release build 2,573 ms. These observations are not a performance claim.

## Preservation and rollback

Fresh release inventory verification reported `artifact_files=476` and `artifact_mismatches=0`. No production data, user settings, issued reports, installer, release artifact, or application installation was accessed or modified. No package lock, package upgrade, source change, workflow change, or installer change was made. Historical importer UAT remains outstanding; no new UAT was required.

Rollback is a normal Git revert of the implementation commit, removing the two `Directory.Packages.props` files and restoring the two original inline `Version` attributes. Do not alter `main`, the baseline tag, or production data.

## Recommendation

Permanent CPM is implemented within the authorized scope and all current pilot acceptance checks pass. Stop for technical review. Do not begin M11.5.1, dependency locking, M10, or filename-template work.
