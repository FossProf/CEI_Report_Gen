# Technical Modernization M11.5.2a.1 — Local Locked Restore Enforcement Correction

**Assessment date:** 2026-12-24  
**Branch:** `modernization/net10`  
**Starting commit:** `e8135439ba1e405ce8f9409086c064aa51b3586b`  
**Status:** Implementation complete; awaiting technical review

## Preflight

M11.5.2a hosted Build run `51660732063` was independently verified as completed successfully: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51660732063. The accepted baseline remains six `net10.0-windows` projects, twelve committed locks, CPM, CA2213 enforcement, 57 regression sections, 2,609 assertions, and 476 release artifacts.

## F01 correction

Source review confirmed the defect: preflight hashed `$allExpectedLocks` (all twelve files), while postflight iterated the mode-specific `$expectedLocks` (six files). The correction removes the unused mode-specific collection and postflight now iterates `$allExpectedLocks`. Normal restore therefore verifies RID locks too, and RID restore verifies normal locks too.

## F02 failure-path correction

Native invocation, exit capture, and output processing are now inside a guarded block. Native nonzero exits and invocation/output exceptions are retained as native failures. Postflight inventory and SHA-256 verification runs afterward regardless of native outcome. A combined failure report includes both native and postflight failures; neither is silently masked. Repository `Push-Location` restoration remains in `finally`.

## F03 restore policy

No force option is used. The script deliberately uses explicit `RestorePackagesWithLockFile=true`, `RestoreLockedMode=true`, mode-specific `NuGetLockFilePath`, and `RuntimeIdentifier=win-x64` for RID mode, without `--force-evaluate` or `RestoreForceEvaluate`. This preserves native drift rejection. Intentional lock regeneration remains a separate, reviewed operation.

The public contract is unchanged: `-Mode normal|win-x64` (default `normal`) and `-Target solution|utility|all` (default `all`). No arbitrary restore arguments or custom resolver were added.

## Actual-script controls

Disposable process shims exercised the corrected script itself, not a generic hash demonstration:

- Normal restore mutating an opposite RID lock: exit 1, postflight identified the RID lock.
- RID restore mutating an opposite normal lock: exit 1, postflight identified the normal lock.
- Selected-mode mutation: exit 1, postflight identified the selected lock.
- Expected lock deletion: exit 1, postflight reported the missing lock.
- Unexpected lock creation: exit 1, postflight reported the extra lock.
- Native failure without mutation: exit 1, native failure reported and postflight ran.
- Native failure plus mutation: exit 1, both native and postflight failures reported.
- Invocation exception with `dotnet` unavailable: exit 1, invocation failure reported and postflight ran.
- Preflight missing lock: exit 1 before any restore invocation.

The process-shim cases are simulated process-control tests; they do not replace native NuGet tests.

## Native controls

Fresh disposable Generator Core controls with an isolated package cache produced:

- One valid `contentHash` character changed: exit 1, NU1403, mutated lock not rewritten.
- Central OpenXML minimum changed from 3.5.1 to 3.5.0: exit 1, NU1004.
- Normal lock selected for `win-x64`: exit 1, NU1004.

No force-evaluate option was used. The earlier M11.5.1 successful wrong-mode result remains explained by its deliberate force-evaluate invocation.

## Utility graph equivalence

Using the accepted pre-lock commit `a4e9cf716b122dc0eb1dbe01fc17cad2736027f2` as an unlocked baseline and the committed locks with the corrected script, `UpdateTemplateTags` graphs were **EQUIVALENT** in both normal and `win-x64` modes. Resolved IDs/versions, requested requirements, dependency edges, content hashes, compile/runtime/native assets, framework references, runtime targets, and pruning matched. The utility was not executed.

## Positive verification

The corrected script passed normal, RID, normal, RID, and final normal restores for solution, utility, and all targets. All twelve lock hashes remained unchanged, no unexpected locks were created, and execution from an external working directory restored the caller’s directory after both normal and RID success. Final graph state was normal.

The unchanged dependency audit passed fresh normal/RID coverage for all six projects and left all twelve lock hashes unchanged. Strict isolated verification passed with zero warnings/errors: Debug build, Release build, utility Release build, Debug smoke, and repeated Release smoke; each smoke run passed 2,609 assertions. No new CA2213 diagnostics or package changes appeared.

Fresh release verification reported `artifact_files=476` and `artifact_mismatches=0`. The twelve committed lock files remain byte-identical to the starting commit (`git diff` reports zero lock-file changes).

## Limitations and rollback

Native NuGet locks do not enforce complete `ProjectReference` topology; this remains governed by version-controlled project review, strict builds, and regression tests. CI, dependency-audit, and publish integration remain M11.5.2b scope. Historical importer UAT remains outstanding.

Exactly two tracked files are authorized: `scripts/Restore-LockedDependencies.ps1` and this document. Rollback is a normal Git revert of this correction commit. No project, package, lock, CPM, analyzer, workflow, audit, publish, or production data file was modified. M11.5.2b has not started.
