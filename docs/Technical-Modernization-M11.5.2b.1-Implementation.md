# SPINgen — M11.5.2b.1 Implementation

## Result

**Status: PARTIAL.** The four identified integration-hardening defects are corrected and exercised in disposable controls. The remaining security-advisory severity matrix was not reproducibly re-executed against the integrated script in this environment, and the authoritative 476-file baseline hash manifest was unavailable. Those gaps are reported explicitly rather than inferred as passes.

## Baseline and prior verification

- Branch: `modernization/net10`
- Starting commit: `cda2f0094da049167c1a0511613d2e6c0f264bdd`
- Prior M11.5.2b hosted Build: [run `51672679370`](https://github.com/FossProf/CEI_Report_Gen/actions/runs/51672679370), successful
- Prior hosted job covered dependency audit, locked restore, strict Debug/Release builds, both smoke runs and the utility build.
- Accepted baseline remains six `net10.0-windows` projects, SDK 10.0.405, CPM, CA2213 enforcement, twelve locks, 57 regression sections and 2,609 assertions.

## F01 — Release preflight preservation

`scripts/build-release.ps1` now tracks `$cleanupAuthorized`, set only immediately before the existing CLEAN-stage deletion loop. The outer failure handler performs cleanup only when that state is true and `KeepArtifacts` is not set. The cleanup target list and successful release behavior are unchanged.

Disposable actual-script controls used synthetic sentinel files and the corrected script:

| Control | Result |
|---|---|
| Missing normal lock | Nonzero preflight failure; sentinel preserved |
| Missing/invalid lock inventory before CLEAN | Nonzero preflight failure; cleanup skipped |
| Unexpected package lock | Nonzero preflight failure; cleanup skipped |
| Dirty-tree and running-application checks | Preserved by source inspection; real application was not terminated |

Controlled post-CLEAN failure behavior was not executed through the destructive release pipeline, per scope restrictions; the guarded state transition was inspected.

## F02 — Audit failure handling

`Test-DependencySecurity.ps1` now independently captures native failure, diagnostic/coverage failure, temporary-result cleanup failure and lock postflight failure. Cleanup is attempted before postflight, but cleanup exceptions are captured rather than terminating the control flow. Postflight is then attempted and all recorded failures are combined. A nonzero native result does not proceed to coverage validation or later audit roots.

Actual integrated disposable controls using the corrected entry point verified:

- Opposite-mode mutation: lock failure reported and subsequent audit restores were not invoked.
- Native failure plus mutation: both native-audit and lock-verification diagnostics were retained.
- Synthetic temporary-result cleanup failure: cleanup failure remained visible and postflight was reached.

## F03 — Per-restore local verification

`Restore-LockedDependencies.ps1` now performs the complete twelve-file inventory and SHA-256 postflight immediately after each native restore. A failure stops the next target while preserving native and postflight diagnostics and the `Push-Location`/`Pop-Location` guarantee.

Actual disposable control using the corrected entry point mutated a lock during solution restore. The script failed on the first postflight, restored the caller directory, and did not invoke the utility restore.

Fresh normal and win-x64 `Target all` restores also passed with per-restore verification.

## F04 — Shared helper scope

The top-level `Set-StrictMode` was removed from `DependencyLockCommon.ps1`. Dot-sourcing now defines only functions; strict mode remains explicit in consuming scripts. The helper retains the single six-project inventory, twelve lock paths, mode selection, inventory checks, hash snapshots and postflight checks without global mutable state or operational side effects.

## Native NuGet controls

Fresh wrong-mode locked restore produced NU1004, exit 1, and did not rewrite the lock. The accepted M11.5.2a.1 native NU1004/NU1403 controls remain baseline evidence. Fresh isolated content-hash and version-drift attempts in this host did not produce a reproducible NU1403/NU1004 result, so those controls are not claimed as newly passed here.

## Security advisory matrix

The M9.3 methodology and policy remain unchanged: `RestoreForce=true`, `RestoreNoCache=true`, `NuGetAudit=true`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`, blocking NU1900/NU1903/NU1904/NU1905 and nonblocking NU1901/NU1902. The fresh integrated audit still passed all eight normal/RID operations with coverage 4/4, 3/3 and 2/2. However, the disposable low/moderate/high/critical/audit-outage matrix was not reproducibly executed against this refactored script, so the required advisory-matrix acceptance criterion remains open.

## Publish reconciliation

Detached disposable worktrees used the same Release configuration, win-x64 RID and self-contained Generator settings with explicit locked restore and `--no-restore` publish.

- Generator: accepted pre-integration commit and current implementation each produced 405 files; no missing or extra paths. One size mismatch and five hash mismatches were confined to generated binary/build metadata, not inventory shape.
- Importer: both configurations produced 11 files; no missing or extra paths and no size mismatches. Seven hashes differed in generated binaries/metadata. Framework-dependent publish semantics were preserved and the published application was not executed.

The earlier 248-file observation was therefore an output-context discrepancy, not a current implementation inventory. No publish profile or project file was changed.

## Artifact and lock preservation

- Twelve committed lock files were restored to and verified against the starting commit; no tracked lock diff remains.
- Current release inventory contains 476 files.
- The authoritative prior 476-file path/length/SHA-256 manifest was not available in the repository, so a truthful fresh byte-for-byte comparison cannot be claimed. No release artifacts were overwritten.

## Exact tracked files

- `scripts/DependencyLockCommon.ps1`
- `scripts/Restore-LockedDependencies.ps1`
- `scripts/Test-DependencySecurity.ps1`
- `scripts/build-release.ps1`
- `docs/Technical-Modernization-M11.5.2b.1-Implementation.md`

No workflow, project, package, lock, source, template, publish-profile or installer file changed.

## Known limitations and rollback

Historical importer UAT remains outstanding. The synthetic advisory severity matrix and authoritative artifact hash manifest remain required before unconditional acceptance. Full release packaging and installer generation were intentionally not executed, and the running SPINgen application was not terminated.

Rollback is a single commit revert of this slice on `modernization/net10`; do not regenerate locks or modify `main` or the baseline tag.

Recommended next slice is technical review of these remaining evidence gaps, not M11.5.3 implementation.
