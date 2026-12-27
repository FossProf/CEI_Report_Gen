# SPINgen F1.4 — Overview Dashboard Foundation

## Status and architecture

F1.4 started at `6af8d3807df7cdbce88087e33174297bd056ab1e` on
`feature/application-modernization`. MainWindow is now a local Overview workspace
with a small in-process widget host represented by four reusable card regions.
The implementation intentionally avoids a plugin framework, dependency injection,
drag/drop layout, persistent positions and new dependencies.

Each initial widget has a stable view identity, title, content area, semantic card
resources, empty state and an existing-workflow action where applicable. The grid
uses ordinary WPF rows/columns inside a scrolling surface so it resizes without
requiring a dashboard engine.

## Widget inventory

| Widget | Data source | Action | Empty state |
|---|---|---|---|
| Active Projects | Existing `RecentProjectStore` entries, representing currently available/recent projects | Double-click uses the existing project-opening workflow | `No active projects.` |
| Recent Projects | Existing `RecentProjectStore` | Existing selection, double-click and remove behavior | Existing list behavior is preserved |
| Recent Reports | Existing `ProjectStore` and `ReportStore.LoadAllReports` for recent project entries; newest five shown | Double-click opens the existing `ReportEditorWindow` workflow | `No recent reports.` |
| Quick Actions | Existing handlers | New Project, Open Project, Open Selected Project, Remove Selected Project and Application Settings | Disabled selection actions remain disabled |

No fake/sample data is generated. Missing projects or unreadable reports are
skipped gracefully; they do not prevent the rest of the Overview from loading.

## Navigation and protected behavior

MainWindow remains the application entry point and now serves as the Overview
state. The existing File/Tools/Help menus remain, existing RecentProjectStore
behavior remains, and project opening still creates the existing ProjectWindow.
The conceptual future states are Overview, Projects and Project workspace; only
the minimum Overview-to-project transition is implemented here.

No Core service, schema, report persistence, project persistence, report numbering,
search, generation, preview, finalization, settings, Importer, template or issued
report behavior was modified.

## Resource and visual usage

The dashboard uses the established Classic semantic resources: application and
panel surfaces, primary/secondary/muted text, primary accent, borders, hover and
selection resources, plus existing status resources through the shared card and
control styles. No new colors, palette, dark mode, DynamicResource, external
connector or authentication path was introduced.

The card treatment is the existing `PanelCardStyle`/`SectionDividerStyle` with
existing typography and icon resources. The layout is visibly more organized but
does not intentionally change the established color values.

## Accessibility source assessment

The Overview uses a scrollable layout, explicit minimum window dimensions, existing
keyboard-accessible Buttons/ListBoxes and existing focus templates. Menu, button,
list and grid colors continue to resolve through the semantic resource foundation.
Known source-level ratios remain: primary text/panel 7.10:1, primary text/app
background 6.56:1, primary text/selection 5.80:1 and primary text/hover 6.37:1.
Primary action/white remains 3.70:1 and danger/error-tint remains 4.41:1.

This is not a complete accessibility claim. Product-owner UAT must verify actual
keyboard order, focus visibility, text truncation, screen scaling and resize
behavior.

## Technical debt

TD-003 remains the local MSB4184 verification limitation. TD-007, TD-009 and
TD-015 remain open. Dashboard persistence and widget-position settings were not
implemented, so no new debt entry was required. Release-blocking TD-010 through
TD-013 remain unchanged; no release gate was waived.

## Verification

Before publication, XML parsing, diff hygiene, the twelve-lock inventory and the
476-file artifact preservation comparison were checked. The fresh artifact result
was 476 expected/actual files with zero missing, extra, size or SHA-256 mismatches.
Local restore/build remains subject to TD-003. Hosted Build 134 for final commit
`a58f2e0f11a0809345acecb0af7089f810c38043` passed SDK selection (`10.0.405`),
dependency audit in normal and win-x64 modes, locked restore and lock immutability,
strict Debug and Release builds with 0 warnings/errors, both smoke suites with
2,756 assertions and `ALL SMOKE TESTS PASSED`, and standalone utility compilation.
Build 133 exposed and corrected one missing `ProjectLayout` namespace import before
this successful verification; no behavior or scope expansion resulted.

## Focused product-owner UAT checklist

Record PASS / FAIL / NOT TESTED in an isolated synthetic profile:

### Overview

1. Startup opens the Overview normally.
2. Overview is reachable and has clear hierarchy.
3. Widget cards have consistent spacing and treatment.
4. Overview resizes without clipping or layout failure.

### Active Projects

5. Available project list is displayed from existing recent-project data.
6. Double-click opens the selected project through the existing workflow.
7. Empty active-project state is clear and non-blocking.

### Recent Projects

8. Existing recent-project entries display correctly.
9. Existing open/remove behavior still works.
10. Empty recent-project behavior remains clear.

### Recent Reports

11. Recent reports display the expected project, number, date and status.
12. Double-click opens the existing report editor workflow.
13. Empty recent-report state is clear and non-blocking.

### Quick Actions and compatibility

14. New Project works.
15. Open Project works.
16. New Report remains available through the project workspace.
17. Application Settings works.
18. Existing project-selection menus and keyboard shortcuts remain functional.
19. ProjectWindow opens and existing Reports/Search workspaces remain intact.
20. Keyboard navigation and focus visibility are acceptable.

Do not evaluate alternate themes, Outlook, Calendar or Weather in this UAT.

## Rollback and next slice

Revert the F1.4 implementation commit. No application, project, report, production
setting or release artifact was modified. The recommended next slice is F1.5,
focused on product-owner feedback from this Overview UAT and any narrowly evidenced
shell/accessibility corrections; external widgets remain out of scope.
