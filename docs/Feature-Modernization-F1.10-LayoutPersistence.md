# F1.10 - Persistent Workbench Layouts

## Scope and baseline

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `feature/application-modernization`
- Accepted baseline: `319c368164b54b7bef5d4fb53d38797419f60a59`
- Scope: persist the logical Overview workbench layout across application restarts.

No named profiles, additional workspaces, new widgets, themes, installers, dependencies, project/report schemas or report-formatting behavior were changed.

## Storage boundary and format

`WorkbenchLayoutStore` is separate from application settings, project files, report records, templates and installation directories. Its default file is:

```text
%LOCALAPPDATA%\SPINgen\workbench-layout.json
```

The versioned JSON model contains:

- `schemaVersion` (currently `1`);
- `workspaceId` (currently `overview`);
- `activePlacements` with stable frame IDs, row/column coordinates and spans; and
- `storedPlacements`, retaining stable widget IDs and their preferred recall placements.

WPF controls, pointer coordinates, selection, previews, edit controls, window geometry, monitor configuration and scroll position are never persisted. A zero-active layout is represented by an empty `activePlacements` array plus stored membership, and is distinct from missing storage.

## Restore and transaction contract

Startup reads and validates the complete snapshot before the first Overview host application. Valid active and stored membership is restored in locked mode. Missing, malformed, unsupported, inaccessible or invalid storage falls back to the verified default without blocking launch; the original invalid file is not overwritten.

Apply persists the validated candidate snapshot only after the visual host accepts it and before the edit session commits. Save failures leave the previous published file unchanged, keep the candidate editable for retry or Cancel, and report an actionable status. Cancel restores the previously applied active/stored state without writing. Reset changes only the candidate and writes only if followed by a successful Apply. Shutdown never saves an unfinished candidate.

Stored recall placements are preferences, not occupied cells. They may overlap active placements and are used by the existing deterministic recall fallback. Active and stored identities must be disjoint, every registered widget must have exactly one membership state, required widgets must remain active, and active placements continue to use `WorkbenchLayoutValidator`.

Writes use an isolated temporary file followed by replacement. A failed publication cleans up its temporary file when possible and preserves the prior target file.

### F1.10a recovery hardening

The corrective pass validates JSON shape before deserialization and rejects null active entries, null stored values, empty or whitespace IDs, duplicate active IDs, duplicate serialized stored keys, missing required properties, unsupported schema versions, invalid coordinates/spans and inconsistent active/stored membership. Rejections fall back to the verified default without throwing during startup, while the invalid or unsupported source file remains untouched.

When a valid Apply follows an invalid or unsupported startup file, the original bytes are copied first to a uniquely named recovery file in the same storage directory. The original is not replaced if that backup fails. Normal saves after recovery do not create additional backups, and temporary publication files are cleaned up when possible.

## Verification

The isolated regression suite covers:

- complete active/stored JSON round-trip;
- zero-active workspace round-trip;
- stable identifiers and schema version;
- missing, malformed, unsupported and invalid layout recovery;
- unknown, duplicate and active/stored-conflicting identities;
- retained recall preferences overlapping active cells;
- atomic replacement and inaccessible-storage failure safety;
- null/duplicate/missing-property shape rejection and recovery-backup byte preservation;
- `LayoutEditSession` restoration of active/stored membership and recall dimensions; and
- existing WPF host, geometry, movement, resizing, toolbox, navigation and report-generation regressions.

Debug and Release builds and smoke suites must be run from isolated output directories. Product-owner UAT should additionally verify a moved/resized layout across two application launches, empty-workspace restoration, stored-widget recall, Apply/Cancel/Reset semantics, corruption fallback, scrolling and repeated edit/lock cycles.

## UAT package

The isolated self-contained Windows x64 Release executable is published under:

```text
tmp/f110a-uat-review/CEI.ReportGenerator.App.exe
```

The package includes a representative synthetic layout JSON at:

```text
tmp/f110a-uat-review/valid-workbench-layout.json
```

Additional synthetic rejection fixtures are included as `invalid-null-placement.json` and `invalid-duplicate-key.json` in the same isolated directory.

The final source commit, executable timestamp and SHA-256 are recorded below.

- Source commit: `c09b2434c5cff6259b1f59bd762a94b24af317ad`
- Configuration: Release, self-contained `win-x64`, single-file
- Build timestamp (UTC): `2026-12-31T03:48:19.9014246Z`
- Executable SHA-256: `CEC40FAF1C3F25FC49A3961AB35406076E11E516057B5B2EC5981498524C1101`
- Executable size: 148,689,073 bytes
- Startup/shutdown verification: launched with an isolated `LOCALAPPDATA` profile, remained running, and closed cleanly; no real user layout file was accessed.

Verification completed on the corrective implementation:

- Debug build and smoke suite: PASS, 3,329 assertions.
- Release build and smoke suite: PASS, 3,329 assertions.
- Focused recovery checks: PASS for null active entries, null stored values, duplicate serialized keys, malformed/unsupported preservation, recovery backup byte equality and no unnecessary normal backups.
- Existing dependency and artifact protections remained green in both configurations. No application source, dependency or protected branch was changed.

## Limitations and rollback

F1.10 supports only the current Overview workspace. It does not implement named profiles, layout export/import, per-project layouts, cloud synchronization or cross-device synchronization. Product-owner storage should be backed up by copying `workbench-layout.json` while SPINgen is closed; to reset UAT safely, move the file to a separate backup location and relaunch. Do not delete or overwrite an operational user's file without authorization.

To roll back, revert `6a7b3f88ce378d820b76949425aad1a7ed49a878` on `feature/application-modernization`; the accepted pre-correction baseline remains `319c368164b54b7bef5d4fb53d38797419f60a59`.
