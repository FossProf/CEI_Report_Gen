# Technical Modernization M11.5.1a — Native Lock Enforcement Verification

**Assessment date:** 2026-12-24  
**Branch:** `modernization/net10`  
**Starting commit:** `18da5e346736d48fa11b0ff5646c18127416107b`  
**Status:** **PARTIAL — native enforcement is understood; permanent locking remains unauthorized**

## Preflight and toolchain

M11.5.1 hosted Build run `51647161147` was independently verified as completed successfully: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51647161147. The branch was clean and the accepted baseline remained six `net10.0-windows` projects, CPM, CA2213 enforcement, 57 regression sections, and 2,609 assertions.

Recorded environment: .NET SDK `10.0.405`, MSBuild `18.9.25+13555f31c`, host RID `win-x64`, .NET host `10.0.16`, and SDK NuGet build task component `7.9.1.57119`. Effective sources were nuget.org and Microsoft Visual Studio Offline Packages. No NUGET_* or DOTNET_* environment overrides were present. The effective user NuGet configuration was the standard roaming `NuGet.Config`; no configuration was changed.

M11.1 documented NU1004 when a normal lock was used for RID restore and vice versa. M11.5.1 used `--force-evaluate` during its locked negative controls. This slice reproduces both conditions and reconciles the results.

## Minimal independent reproduction

A disposable `net10.0` class library referencing `DocumentFormat.OpenXml` 3.5.1 was created outside the SPINgen graph with a private package cache. Lock generation succeeded with:

```text
dotnet restore LockProbe.csproj --packages <private-cache> -p:RestorePackagesWithLockFile=true -p:NuGetLockFilePath=packages.lock.json
```

The generated schema-1 lock contained the expected 3.5.1 resolution and content hashes. Native command-line `--locked-mode` and MSBuild `RestoreLockedMode=true` were equivalent. Diagnostic output from an actual restore showed:

```text
RestoreLockedMode = true
RestorePackagesWithLockFile = true
NuGetLockFilePath = packages.lock.json
RestoreForce = true/false (only when explicitly supplied)
RestoreNoCache = true (when explicitly supplied)
ManagePackageVersionsCentrally = true (SPINgen)
```

The effective values were captured from the same diagnostic restore operation, not a separate evaluation.

## Highest-priority content-hash control

In the minimal project, the original lock SHA-256 was `84650E671FD12E38A599F5FC9762EF92E39B75407AB486074CFC47D5B2AB1EE6`. One valid `contentHash` was replaced with `AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=`; mutated lock SHA-256 was `3EEDA46FFC288A6042D7346655063F18FA63069ACB0E7CEF31C71A15D4D542F2`. A single fresh command was then executed with `--locked-mode --no-cache` and the private cache. Native exit was **1**, the lock file was not rewritten, and NuGet emitted **NU1403 Package content hash validation failed**. The same control against representative Generator Core also exited 1 with NU1403; the mutated file remained unchanged until the disposable baseline was restored.

This corrects the earlier pilot result: the earlier control was not a valid proof of ignored hashes because it combined force reevaluation and did not capture the native operation under an isolated fresh-cache condition.

## Version controls

With the lock unchanged and no force-evaluate:

- Central minimum `3.5.1` → `3.5.0`: native exit **1**, NU1004; lock SHA-256 unchanged.
- Exact requirement `[3.5.0]`: native exit **1**, NU1004; lock SHA-256 unchanged.

The earlier M11.5.1 compatible-minimum exit 0/NU1601 was caused by `--force-evaluate`, which deliberately reevaluates and updates the lock instead of enforcing it.

## Restore-mode controls and M11.1 reconciliation

Fresh normal and RID locks were generated with separate per-project paths. Without force-evaluate:

- Normal lock + normal restore: exit 0.
- RID lock + RID restore: exit 0.
- Normal lock + RID restore: exit **1**, NU1004 (runtime identifiers changed; `win-x64` missing).
- RID lock + normal restore: exit **1**, NU1004 (runtime identifiers changed; `win-x64` unexpected).

Lock hashes remained unchanged in all four mode tests. This exactly matches M11.1’s preliminary NU1004 observations. The prior successful wrong-mode results were not native locked-mode acceptance; `--force-evaluate` bypassed the consistency check.

## Project-reference and missing-lock controls

Removing Importer Core’s Generator Core ProjectReference changed the evaluated project graph, but native locked restore exited **0**, did not change the lock, and did not report a project-reference diagnostic. Lock files protect package resolution, not project-reference topology.

Removing a required lock and running locked restore with `RestorePackagesWithLockFile=true` exited **0** and recreated the missing lock. Native NuGet therefore does not provide a missing-file gate. A disposable preflight check that records required paths and fails before restore was evaluated separately.

## Immutability safeguard

A minimal disposable pre/post SHA-256 check detected all three conditions: lock mutation, deletion, and unexpected creation (`mutation_detected=True deletion_detected=True creation_detected=True`). Git diff/status is useful after the operation, but a preflight/postflight hash check is the more direct CI safeguard and does not require a duplicate permanent manifest.

## Security and baseline verification

The accepted M11.5.1 audit passed current normal/RID coverage. The final pristine checkout in this slice also passed the existing dependency audit, normal restore, strict Debug/Release builds, and standalone utility Release build. Debug smoke and both Release smoke runs each passed **2,609 assertions** with zero compiler warnings/errors. No package versions changed. A fresh release comparison reported `artifact_files=476` and `artifact_mismatches=0`.

The locked audit retained `NuGetAudit=true`, `NuGetAuditMode=all`, and the existing blocking severity policy in the prior pilot. A new advisory-source injection was not repeated here because it would require modifying package-source configuration; that limitation is explicit rather than treated as a passing security control.

## Minimum recommendation

Native locked restore is reliable when `RestoreLockedMode=true` (or `--locked-mode`) is used **without** `--force-evaluate`. Permanent integration, if separately authorized, should use:

1. Explicit normal/RID `NuGetLockFilePath` selection.
2. `RestorePackagesWithLockFile=true` and locked mode on every restore root.
3. A required-file preflight that fails before restore when any expected lock is missing.
4. Immediate pre/post lock-file SHA-256 checks to detect mutation or creation.
5. A narrow project-reference/topology check, because native locks do not cover that graph.
6. CI prohibition of `--force-evaluate` except in a reviewed lock-regeneration job.

No custom package resolver or duplicate permanent hash manifest is justified. Permanent locking is **not** recommended until these minimal safeguards are separately authorized and integrated. M11.5.2 has not started.

## Scope and rollback

Only this document is an authorized tracked change. All disposable projects, worktrees, lock files, private caches, fixtures, and outputs were removed. No permanent dependency configuration, project file, workflow, build script, package source, production data, or release artifact was modified. Historical importer UAT remains outstanding. Rollback is a normal Git revert of this documentation commit.
