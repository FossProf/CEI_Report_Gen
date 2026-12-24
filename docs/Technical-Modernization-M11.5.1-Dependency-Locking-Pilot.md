# Technical Modernization M11.5.1 — Dependency Locking Compatibility Pilot

**Assessment date:** 2026-12-24  
**Branch:** `modernization/net10`  
**Starting commit:** `5ef10d649ebe6ac572990f43f450cf78fe404c69`  
**Status:** **PARTIAL — disposable lock pilot passes, but permanent locking requires explicit validation design**

## Preflight and baseline

M11.4b hosted Build run `51638407591` was independently verified as completed successfully: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51638407591. The accepted baseline remains six `net10.0-windows` projects, SDK 10.0.405/latestPatch, CPM enabled under `src/Directory.Packages.props`, utility forwarding, CA2213 enforcement, 57 regression sections, and 2,609 assertions.

Fresh unlocked normal and `win-x64` restores and the existing dependency audit passed for all six projects. The direct Packaging 10.0.16 servicing floor remained present. A pristine baseline checkout independently passed dependency audit, strict Debug/Release builds, standalone utility Release build, Debug smoke, and both Release smoke runs with 2,609 assertions.

## Restore architecture inventory

The build workflow performs the dependency audit, then `dotnet restore CEI_Report_Gen.sln`, followed by strict build and smoke steps. The release workflow performs the same audit and invokes `scripts/build-release.ps1`. `scripts/Test-DependencySecurity.ps1` audits `CEI_Report_Gen.sln`, SmokeTests, Importer App, and UpdateTemplateTags in `win-x64` and normal modes using MSBuild Restore with NuGetAudit enabled. `scripts/build-release.ps1` publishes Generator App through the existing `win-x64` profile (`RuntimeIdentifier=win-x64`, `SelfContained=true`) and was not executed. The utility is independently restored/built. NuGet sources remain nuget.org and Visual Studio Offline Packages.

The evaluated architectures were: one conventional lock per project, separate normal/RID locks per project, and root-only locks. Root-only locks and single dual-target locks were rejected for reliable mode separation. The simplest reliable pilot architecture is separate per-project locks for each graph: `packages.lock.json` for normal restore and `packages.win-x64.lock.json` for RID restore, selected explicitly with `NuGetLockFilePath`.

## Lock generation and inventory

Exact generation commands were:

```text
dotnet restore CEI_Report_Gen.sln -p:RestorePackagesWithLockFile=true -p:NuGetLockFilePath=packages.lock.json
dotnet restore tools/UpdateTemplateTags/UpdateTemplateTags.csproj -p:RestorePackagesWithLockFile=true -p:NuGetLockFilePath=packages.lock.json
dotnet restore CEI_Report_Gen.sln -r win-x64 -p:RestorePackagesWithLockFile=true -p:NuGetLockFilePath=packages.win-x64.lock.json
dotnet restore tools/UpdateTemplateTags/UpdateTemplateTags.csproj -r win-x64 -p:RestorePackagesWithLockFile=true -p:NuGetLockFilePath=packages.win-x64.lock.json
```

The disposable inventory contained 12 files, all schema version 2:

- `src/CEI.ReportGenerator.App/{packages.lock.json,packages.win-x64.lock.json}`
- `src/CEI.ReportGenerator.Core/{packages.lock.json,packages.win-x64.lock.json}`
- `src/CEI.ReportGenerator.SmokeTests/{packages.lock.json,packages.win-x64.lock.json}`
- `src/CEI.ReportImporter.App/{packages.lock.json,packages.win-x64.lock.json}`
- `src/CEI.ReportImporter.Core/{packages.lock.json,packages.win-x64.lock.json}`
- `tools/UpdateTemplateTags/{packages.lock.json,packages.win-x64.lock.json}`

Normal locks contain `net10.0-windows7.0`; RID locks contain both `net10.0-windows7.0` and `net10.0-windows7.0/win-x64`. Direct, transitive, project-reference, version, and content-hash entries were present as expected.

## Graph equivalence and locked restores

Semantic comparisons against fresh unlocked assets were equivalent for all five solution projects in both normal and RID modes: direct IDs, requested versions, resolved packages, dependency edges, content hashes, compile/runtime/native assets, framework references, runtime targets, and pruning. The utility graph was independently equivalent in normal and RID restores. Packaging remained 10.0.16.

Locked commands used `RestoreLockedMode=true` and the explicit per-project relative `NuGetLockFilePath`. Normal locked restore, RID locked restore, repeated normal/RID switching, and final normal restore all exited 0. All 12 lock-file SHA-256 hashes remained unchanged across the repeated sequence. Final restore state was normal. Utility normal/RID/final-normal locked restores all exited 0.

## Negative controls and limitations

Controls were disposable and removed:

- Missing required lock: locked restore exited 0 and recreated the file. Explicit missing-file validation would therefore be required.
- Central minimum changed from OpenXML 3.5.1 to 3.5.0 without changing the lock: restore exited 0 with NU1601, so a compatible minimum change is not rejected automatically.
- Tampered package content hash: fresh locked restore exited 0 and normalized the lock; NuGet did not provide the desired hard failure in this setup.
- Normal lock selected for RID and RID lock selected for normal: both exited 0. Explicit mode/path validation is required; NuGet does not reject this misuse here.
- ProjectReference removed in a disposable Importer Core project: locked restore exited 0, demonstrating that project-reference topology also needs separate validation.
- Utility forwarding removed: CPM became unset and PackageVersion empty, while utility restore still exited 0 because it has no direct package references. Restoring the forwarding file returned the intended CPM configuration.

These results prevent a recommendation to enable permanent locking without a validation layer that checks lock existence, target/RID keys, project-reference topology, lock hashes, and selected mode before restore.

## Security and build compatibility

The existing audit passed fresh unlocked normal/RID coverage for all six projects. Disposable locked audit restores for the same solution, SmokeTests, Importer App, and utility roots also exited 0 in both modes with NuGetAudit enabled and blocking NU1900/NU1903/NU1904/NU1905 behavior preserved. No package-source warning was introduced.

With valid locks and final normal restore:

- Strict Debug solution build: passed, zero warnings/errors.
- Strict Release solution build: passed, zero warnings/errors.
- Debug smoke: passed, 2,609 assertions.
- Release smoke: passed, 2,609 assertions.
- Repeated Release smoke: passed, 2,609 assertions.
- Standalone utility Release build: passed, zero warnings/errors; utility not executed.

Isolated `win-x64` locked publishes for Generator App and Importer App both passed to disposable directories. Their `.deps.json` files retained OpenXML 3.5.1 and Framework 3.5.1 with no unexpected package changes. No installer or existing release output was touched.

## Performance and reproducibility limits

Representative pilot timings were: unlocked normal restore 1,274 ms; unlocked RID restore 2,459 ms; locked normal restore 2,334 ms; locked RID restore 3,132 ms. These are machine-load-sensitive observations, not an optimization claim. Lock files capture NuGet package graphs and content hashes, not SDK selection, runtime packs, framework-provided assemblies, compiler determinism, generated files, or byte-for-byte build output. Those limitations belong to M11.5.3.

## Artifact preservation and scope

Fresh release comparison reported `artifact_files=476` and `artifact_mismatches=0`. No production data, settings, reports, application installation, installer, package cache, permanent project configuration, workflow, or build script was modified. No interactive UAT was performed; historical importer UAT remains outstanding. All disposable worktrees, lock files, publish outputs, and fixtures were removed.

Only this document is an authorized tracked change for M11.5.1. No permanent lock files were introduced.

## Proposed M11.5.2 integration

If authorized, add the 12 lock files and explicit restore-mode selection to the build, release, audit, utility, and publish operations. Add a narrowly scoped validation step that rejects missing locks, wrong target/RID keys, unexpected project-reference changes, lock-file hash drift, and wrong-mode selection before restore. Package updates should regenerate normal and RID locks in a disposable update branch, run both audits and regression suites, review the lock diff, then publish the approved lock set. Do not infer safety from `RestoreLockedMode` alone.

Rollback for this pilot is a normal Git revert of the documentation-only commit. M11.5.2, dependency locking, M10, and filename-template work were not started.
