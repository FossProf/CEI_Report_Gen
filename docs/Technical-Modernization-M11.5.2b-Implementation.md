# SPINgen — M11.5.2b Implementation

## Result

**Status: PARTIAL.** The accepted lock architecture is integrated into local restore, dependency auditing, Build CI, and release restore entry points. Local positive verification passed, and the change is limited to the six authorized tracked files. The disposable advisory-severity matrix was not re-executed against this refactored audit script; the accepted M9.3 native advisory controls remain the security-policy baseline. Hosted Build verification is recorded after publication.

## Baseline and scope

- Branch: `modernization/net10`
- Starting commit: `f7961381403de504f7c872e0ab9d00fabae26f3e` (accepted M11.5.2a.1)
- M11.5.2a.1 hosted Build: run `51666280474`, successful
- M11.5.2b hosted Build: [run `51672679370`](https://github.com/FossProf/CEI_Report_Gen/actions/runs/51672679370), successful (`build-and-test`)
- Repository baseline: six `net10.0-windows` projects, SDK 10.0.405, CPM, CA2213 enforcement, twelve committed lock files, 57 regression sections and 2,609 assertions
- No package versions, project files, source, templates, publish profiles, installer configuration or permanent lock files were changed

## Tracked implementation

1. `scripts/DependencyLockCommon.ps1` — side-effect-free shared inventory, path selection, SHA-256 snapshot and postflight verification functions.
2. `scripts/Restore-LockedDependencies.ps1` — consumes the helper while preserving its public contract, native locked restore, postflight checks, combined failure reporting and location restoration.
3. `scripts/Test-DependencySecurity.ps1` — applies explicit locked-mode properties and mode-specific lock selection to all eight existing audit restores, validates hashes after each restore, retains coverage counts and severity policy, and stops on enforcement failures.
4. `scripts/build-release.ps1` — validates the complete lock inventory before destructive cleanup and delegates win-x64 solution restore to the locked restore entry point. The complete release packaging pipeline was not run.
5. `.github/workflows/build.yml` — replaces the ordinary solution restore with `Restore-LockedDependencies.ps1 -Mode normal -Target all`; triggers, permissions, action pins, runtime checks and build semantics are unchanged.
6. `docs/Technical-Modernization-M11.5.2b-Implementation.md` — this record.

`release.yml` was inspected and intentionally left unchanged because it already invokes the integrated audit and release scripts.

## Verification evidence

### Local restore and audit

- Normal locked restore, solution and utility: passed.
- win-x64 locked restore, solution and utility: passed.
- Fresh integrated audit: passed all eight operations (four roots in each graph).
- Coverage remained 4/4 for Generator SmokeTests, 3/3 for Importer App and 2/2 for UpdateTemplateTags; no skipped projects were reported.
- `RestorePackagesWithLockFile=true`, `RestoreLockedMode=true` and the mode-specific `NuGetLockFilePath` are explicit. No force-evaluate option is used.

The hosted Build completed successfully after publication. Its single `build-and-test` job covered the integrated dependency audit, locked restore, strict Debug and Release builds, Debug and Release smoke execution, and standalone utility build.

### Build and regression verification

- Strict Debug solution build: passed, zero warnings/errors.
- Strict Release solution build in disposable output: passed, zero warnings/errors.
- Standalone UpdateTemplateTags Release build in disposable output: passed, zero warnings/errors.
- Debug and Release smoke suites: 2,609 assertions passed. The primary Release output was intentionally not overwritten while SPINgen was running; disposable output was used.
- An initial smoke invocation encountered a host temp-directory access error; rerouting `TEMP`/`TMP` to an isolated directory passed the complete suite.

### Publish verification

- A detached disposable worktree performed an explicit locked win-x64 restore.
- Existing Generator self-contained publish settings were preserved.
- Publish completed to isolated output with 248 files, including the expected executable, application assembly and Core assembly.
- The published application was not executed and no installer was generated.

### Native and local negative controls

- The accepted M11.5.2a.1 actual-script process controls remain applicable: missing/unexpected locks, selected/opposite-mode mutation, native failure, combined native-plus-postflight failure, invocation exception and working-directory restoration all produced the required blocking behavior.
- The accepted M11.5.2a.1 native NuGet controls remain applicable: content hash mismatch produced NU1403, version/mode mismatch produced NU1004, and locks were not rewritten.
- The M9.3 disposable advisory-source controls established blocking NU1903/NU1904/NU1900/NU1905 and nonblocking NU1901/NU1902 behavior. This slice did not re-run that synthetic advisory matrix through the refactored script; that is the remaining material verification gap.

## Entry-point inventory

- Integrated automated verification: Build workflow and `Test-DependencySecurity.ps1`.
- Ordinary developer verification: `Restore-LockedDependencies.ps1` (locked by default through its explicit mode selection).
- Release operation: `build-release.ps1` now uses locked win-x64 restore before build/publish.
- Intentional package maintenance: lock regeneration commands remain separate and unauthorized by ordinary verification.
- Historical/diagnostic commands: direct `dotnet restore` commands outside these entry points remain unlocked and are not claimed as repository-wide enforcement.
- Installer workflow: `release.yml` unchanged; full release packaging and installer generation were not executed.

## Preservation

- All twelve committed lock files remained byte-identical to the starting commit; no lock-file diff was present.
- Existing release artifact inventory remained 476 files with no tracked release-artifact changes. No permanent release output was overwritten.
- No production project data, application settings, issued reports, shared package cache or user profile was accessed or modified.

## Limitations and rollback

The remaining gap is re-execution of the six synthetic advisory-source cases against the refactored audit script, plus the normal hosted Build result for this commit. Historical importer UAT remains outstanding. Native locks do not cover project-reference topology, SDK servicing, runtime packs or compiler reproducibility.

Rollback is a single commit revert of this slice on `modernization/net10`, restoring the prior local restore, audit, release and Build workflow files. Do not regenerate locks or alter `main` or the baseline tag.

## Recommended next slice

M11.5.3 should independently verify the hosted Build evidence and execute the disposable advisory-source integration matrix before any further dependency or release-pipeline work. M10 and installer modernization remain out of scope.
