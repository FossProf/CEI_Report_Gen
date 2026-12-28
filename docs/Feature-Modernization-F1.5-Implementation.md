# SPINgen F1.5 — Overview Dashboard Refinement

## Scope and starting point

F1.5 started from accepted F1.4 commit
`b8b95e171e6c1ca05babd0c57044518d632b015b` on
`feature/application-modernization`. The change is limited to MainWindow and this
implementation record. No Core service, persistence contract, dependency,
workflow, Importer, template, release artifact or production data was changed.

## Before and after Overview structure

Before, the Overview presented four card regions: an **Active Projects** card and
a separate **Recent Projects** card backed by the same `RecentProjectStore` data,
plus Recent Reports and Quick Actions. This duplicated the same project dataset
under semantically different labels.

After, the hierarchy is:

1. Overview header and subtitle.
2. One concise **Recent Projects** card using the existing store, ordering,
   double-click opening and context-menu removal.
3. **Recent Reports** card using the existing `ProjectStore` and
   `ReportStore.LoadAllReports` path.
4. One **Quick Actions** card containing New Project, Open Project and Application
   Settings. Selection-specific open/remove buttons were removed from the card;
   project opening and removal remain available directly in Recent Projects.

## Terminology correction

The inaccurate **Active Projects** label was removed. The remaining widget is
**Recent Projects**, which accurately reflects its `RecentProjectStore` source.
No `RecentProjectStore` behavior changed.

## Refinement details

- Project names remain the primary hierarchy; paths remain secondary and use
  character ellipsis truncation.
- Recent reports continue to show project name, report number, date and Draft/Final
  state in a concise two-line presentation.
- Empty recent-project and recent-report states remain explicit and non-blocking.
- Quick Actions no longer duplicate context-specific selection actions.
- Existing semantic resources, card styles, spacing system and Classic palette remain
  in use. No new colors or dashboard framework were added.
- Recent-report loading remains synchronous and unchanged in architecture. It is
  adequate for the normal recent-project counts observed in source review; no large
  dataset performance measurement was available, so no optimization was introduced.

## Protected behavior

Existing menu commands, Ctrl+N/Ctrl+O/Ctrl+comma shortcuts, project opening,
recent-project removal, ProjectWindow navigation, Reports/Search workspaces,
report opening, report generation entry points, settings, persistence and report
contracts remain unchanged.

## Accessibility and responsive review

The layout continues to use a scrollable surface, explicit minimum window size,
semantic card resources and keyboard-capable WPF controls. Source-level contrast
ratios remain unchanged: primary text/panel 7.10:1, primary text/application
background 6.56:1, primary text/selection 5.80:1 and primary text/hover 6.37:1.
Primary action/white remains 3.70:1 and danger/error tint remains 4.41:1.

This is not a complete accessibility claim. Product-owner UAT must verify actual
focus visibility, keyboard traversal, truncation, resizing and minimum-size
behavior.

## Verification and technical debt

The twelve dependency locks and artifact preservation manifest remain unchanged;
existing release artifacts remain untouched. Local native verification remains
subject to TD-003’s MSB4184 restriction, with hosted verification authoritative.
TD-007, TD-009 and TD-015 remain open; TD-010 through TD-013 remain release-
blocking. No new evidence-backed debt was established and no release gate was
waived.

## Product-owner UAT checklist

Record PASS / FAIL / NOT TESTED for each item using an isolated synthetic profile:

1. Overview startup.
2. General hierarchy.
3. Widget spacing.
4. Card consistency.
5. Resize behavior.
6. No clipping or broken proportions.
7. Recent Projects label is correct.
8. Project names are readable.
9. Paths are appropriately de-emphasized and truncated.
10. Recent project opening works.
11. Recent project removal works.
12. Recent Projects empty state works.
13. Recent report project name is correct.
14. Recent report number is correct.
15. Recent report date is correct.
16. Recent report Draft/Final state is correct.
17. Recent report opening works.
18. Recent Reports empty state works.
19. New Project works.
20. Open Project works.
21. Application Settings works.
22. No unnecessary duplicate actions remain.
23. Existing menus work.
24. Existing keyboard shortcuts work.
25. ProjectWindow opens normally.
26. Reports workspace remains functional.
27. Search workspace remains functional.
28. Focus visibility is acceptable.
29. Keyboard traversal is sensible.
30. Window resizing remains usable.

Do not evaluate themes, external widgets, Outlook, Calendar, Weather, AI,
Template Wizard, Field Notes, Document Management, Dynamic Filenames or Historical
Importer integration.

## Rollback and next slice

Revert the F1.5 implementation commit to restore the F1.4 Overview. No application,
project or report migration is involved. F1.6 should wait for product-owner UAT and
should address only directly observed shell/usability feedback.
