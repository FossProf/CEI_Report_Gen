# SPINgen F1.3 — Application Shell Consumer Migration

## Status and scope

F1.3 started at `292154a67e28a76429cd046fdcbee7a511a26ae9` on
`feature/application-modernization`. The migration is limited to `MainWindow` and
`ProjectWindow`. It makes existing semantic shell resources explicit where the
views previously relied on the same implicit shared-control values. No business
logic, layout dimensions, navigation behavior, project/report contract, importer,
Core service, dependency, workflow or dashboard change was made.

## Source-level migration table

| Location | Current before migration | Functional meaning | Replacement | Risk |
|---|---|---|---|---|
| `MainWindow.xaml` top `Menu` | Implicit `Menu` style (`SurfaceBrush` / `PrimaryTextBrush`) | Shell surface and primary menu text | Explicit `Background` and `Foreground` semantic references | Low; resolved values unchanged |
| `MainWindow.xaml` `RecentList` | Implicit `ListBox` style (`SurfaceBrush` / `BorderBrush`) | Recent-project surface and boundary | Explicit `Background` and `BorderBrush` semantic references | Low; selection/hover triggers remain shared |
| `ProjectWindow.xaml` top `Menu` | Implicit `Menu` style (`SurfaceBrush` / `PrimaryTextBrush`) | Project-shell surface and primary menu text | Explicit semantic brush references | Low; menu behavior unchanged |
| `ProjectWindow.xaml` `ReportsGrid` | Implicit `DataGrid` style (`SurfaceBrush` / `BorderBrush`) | Report-grid surface and boundary | Explicit semantic brush references | Low; grid selection/hover triggers remain shared |
| `ProjectWindow.xaml` `WorkspaceToggleStyle` | Already explicit `SecondaryTextBrush`, `PrimaryAccentBrush`, `HoverBrush` | Reports/Search navigation states | No change required | None; already migrated |
| `ProjectWindow.xaml.cs` readiness assignments | `FindResource` of semantic status/action brushes | Ready/warning/error presentation | No change required | None; no DynamicResource introduced |

No raw color literals, `System.Windows.Media.Brushes` calls or ambiguous shell
color assignments were found in either target view/code-behind. Fixed brand gold,
decorative gold, intentional white foregrounds and image colors were not replaced.

## Visual and behavioral result

The explicit references resolve to the same brushes already supplied by the shared
control styles. Classic visual intent is preserved: menu surfaces remain
panel-colored, menu text remains primary text, the recent-project list remains a
panel with the existing border, and the report grid remains the same surface with
the same selection/hover behavior. No control dimensions, workspace structure,
report grid behavior, search behavior, readiness logic or action handlers changed.

F1.3 does not add a dashboard, alternate theme, runtime switching, persistence,
DynamicResource usage or Importer integration.

## Accessibility findings

The affected pairings remain the F1.2 source-level values: primary text on panel
7.10:1, primary text on application background 6.56:1, primary text on selection
5.80:1, and primary text on hover 6.37:1. These meet normal-text AA at the source
pairings. The existing primary-action/white pairing remains 3.70:1 and the
danger/error-tint pairing remains 4.41:1; no palette values were changed. This is
not a complete rendered accessibility assessment.

## Verification

The following source checks were completed before publication:

- Only the two authorized shell XAML files and this implementation document changed.
- No code-behind, Core, project, schema, dependency, workflow, template or Importer
  resource changed.
- All twelve dependency locks and the artifact preservation manifest are unchanged.
- No `DynamicResource` additions were made.
- Existing semantic resource references resolve through the unchanged dictionary
  merge order.
- The 476-file artifact inventory remains unchanged by relative path, size and
  SHA-256.

Local locked restore/build remains subject to TD-003’s MSB4184 Windows SDK
permission restriction. Hosted verification is required for the Debug/Release
builds, dependency audit, smoke suites and standalone utility compilation.

## Technical debt

TD-003 remains a local verification limitation. TD-007, TD-009 and TD-015 remain
open and were not changed. Release-blocking TD-010 through TD-013 remain in force.
No new evidence-backed debt was established and no release gate was waived.

## Focused product-owner visual UAT checklist

Record PASS / FAIL / NOT TESTED in an isolated synthetic profile:

1. MainWindow starts normally and the menu surface/text are correct.
2. Recent-project list loads, displays, selects and removes entries correctly.
3. New Project and Open Project actions still work.
4. ProjectWindow layout opens without clipping or unexpected spacing changes.
5. Reports workspace displays the same grid, headers and action controls.
6. Search workspace displays filters, results and empty states correctly.
7. Hover states remain visible on menus, list rows, grid rows and buttons.
8. Selection states remain visible for recent projects, workspace toggles and reports.
9. Ready, warning and error indicators retain their intended colors and messages.
10. MainWindow and ProjectWindow resize without text truncation or layout failure.
11. Keyboard navigation reaches menus, recent projects, workspace toggles, filters,
    grid rows and actions in a sensible order.
12. Focus indicators remain visible, including keyboard focus on buttons and toggles.

Do not evaluate alternate themes or dashboard widgets in this UAT. F1.4 must wait
for product-owner review of this checklist.

## Rollback

Revert the F1.3 implementation commit, or restore `MainWindow.xaml` and
`ProjectWindow.xaml` from `292154a67e28a76429cd046fdcbee7a511a26ae9`. No application
data, release artifact or production setting is affected.
