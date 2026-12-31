# F1.10 - Persistent Workbench Layouts

## Scope and baseline

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `feature/application-modernization`
- Accepted baseline: `b6dac90c074460a806d0953c4bbaae4985cd7a12`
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

## Verification

The isolated regression suite covers:

- complete active/stored JSON round-trip;
- zero-active workspace round-trip;
- stable identifiers and schema version;
- missing, malformed, unsupported and invalid layout recovery;
- unknown, duplicate and active/stored-conflicting identities;
- retained recall preferences overlapping active cells;
- atomic replacement and inaccessible-storage failure safety;
- `LayoutEditSession` restoration of active/stored membership and recall dimensions; and
- existing WPF host, geometry, movement, resizing, toolbox, navigation and report-generation regressions.

Debug and Release builds and smoke suites must be run from isolated output directories. Product-owner UAT should additionally verify a moved/resized layout across two application launches, empty-workspace restoration, stored-widget recall, Apply/Cancel/Reset semantics, corruption fallback, scrolling and repeated edit/lock cycles.

## UAT package

The isolated self-contained Windows x64 Release executable is published under:

```text
tmp/f110-uat-review/CEI.ReportGenerator.App.exe
```

The package includes a representative synthetic layout JSON at:

```text
tmp/f110-uat-review/workbench-layout.json
```

The final source commit, executable timestamp and SHA-256 are recorded below.

- Source commit: `c510d27`
- Configuration: Release, self-contained `win-x64`, single-file
- Build timestamp (UTC): `2026-12-31T02:53:55.9054501Z`
- Executable SHA-256: `4A205D5F061042A473CE0133ADD67D720954AD7A1083AD20E95BE8A9054A21AB`
- Executable size: 148,684,977 bytes
- Startup/shutdown verification: launched with an isolated `LOCALAPPDATA` profile, remained running, and closed cleanly; no real user layout file was accessed.

## Limitations and rollback

F1.10 supports only the current Overview workspace. It does not implement named profiles, layout export/import, per-project layouts, cloud synchronization or cross-device synchronization. Product-owner storage should be backed up by copying `workbench-layout.json` while SPINgen is closed; to reset UAT safely, move the file to a separate backup location and relaunch. Do not delete or overwrite an operational user's file without authorization.

To roll back, revert the F1.10 implementation commit(s) on `feature/application-modernization`; the accepted pre-slice baseline remains `b6dac90c074460a806d0953c4bbaae4985cd7a12`.
