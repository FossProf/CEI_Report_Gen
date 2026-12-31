# F1.9a - Workbench Geometry Preservation

## Scope

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `feature/application-modernization`
- Starting commit: `02889ccdf68df8cc6b153f5b8efc1bd71e32d9c1`
- Scope: preserve the accepted Overview workbench geometry when switching between layout edit and locked modes.

No report-formatting functionality, dependencies, persistence, profiles, themes, widgets or protected branches were changed.

## Root cause

`WorkbenchHost.ConfigureEditRows()` assigned fixed 140-pixel rows in edit mode and unconstrained `Auto` rows in locked mode. The edit-mode toolbox and guide surface therefore measured one row geometry, while locked mode remeasured content-dependent rows. Empty rows could collapse and rows containing larger content could expand. The accepted `FramePlacement` row/column coordinates remained unchanged, but the rendered frame bounds moved vertically or changed height.

## Correction

Both modes now use one row policy:

- `Height = Auto`;
- `MinHeight = 140` pixels for every workbench row, including intentionally vacant rows;
- content may grow beyond the minimum so frame controls remain usable; and
- the surrounding Overview `ScrollViewer` remains responsible for normal scrolling when the workbench is taller than the viewport.

New row definitions use the same policy, and `ConfigureEditRows` no longer switches between incompatible fixed and automatic sizing. The temporary trailing edit destination row may still be removed when locking; occupied rows and their geometry are unaffected.

## Regression verification

The STA WPF host regression now measures actual rendered frame rectangles using `TransformToAncestor`, not only `Grid.Row` metadata. It covers:

- multi-row layouts with intentional empty rows;
- vertical and horizontal placement geometry;
- rendered bounds before edit-to-lock transition;
- rendered bounds after locking;
- two repeated edit/lock cycles with no cumulative drift;
- shared minimum geometry for vacant rows; and
- restoration to the default layout after the geometry fixture.

Results:

- Debug build: PASS, 0 warnings and 0 errors.
- Release build: PASS, 0 warnings and 0 errors.
- Debug smoke suite: PASS, 3,300 assertions, `ALL SMOKE TESTS PASSED`.
- Release smoke suite: PASS, 3,300 assertions, `ALL SMOKE TESTS PASSED`.

The tests also retain the existing movement, resizing, preview, content ownership, workspace and report-generation regression coverage.

## UAT executable

An isolated self-contained Windows x64 Release executable was published at:

`tmp/f19a1-geometry-uat/CEI.ReportGenerator.App.exe`

- SHA-256: `FDFB81D1576881AFD7953679F43E07148779250379E75E896D4DE217C13DD544`
- Size: 148,676,785 bytes
- Build timestamp (UTC): `2026-12-31T02:13:38.1777719Z`
- Source implementation: starting commit `02889ccdf68df8cc6b153f5b8efc1bd71e32d9c1` plus the geometry correction commit published with this report.

Use the executable only with synthetic or separately authorized project data. No application installation or production data was accessed.

## Limitations and rollback

This slice does not persist layouts across application restarts. Product-owner UAT should verify vertical movement, vertical and horizontal resizing, empty rows, scrolling and repeated edit/lock cycles at normal, minimum and maximized window sizes.

To roll back, revert the geometry correction commit(s) on `feature/application-modernization`; the accepted pre-slice state is `02889ccdf68df8cc6b153f5b8efc1bd71e32d9c1`.
