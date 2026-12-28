# SPINgen F1.6 — Modular Workbench Architecture and Reusable Frame Host

## Result

**PARTIAL pending product-owner visual UAT.** The authorized implementation and automated regression verification pass. Product-owner acceptance is intentionally not claimed here.

F1.6 started from accepted F1.5 commit `3a523ce8c8be9e925ead4fd736c8c9bf40c90411` on `feature/application-modernization`. The implementation commit is `b2fe69e355301863176c4930cc52f3388174b557`.

## Changed files

`MainWindow.xaml`, `MainWindow.xaml.cs`, the new `Views/Workbench` host, model and frame files, `WorkbenchLayoutChecks.cs`, `Program.cs`, this implementation record, `WorkbenchArchitecture.md`, the documentation index, the F0 roadmap and the technical-debt register. No Core, dependency, workflow, schema, installer, template, production-data or release-artifact file was changed.

## Architecture and migration

`WorkbenchHost` arranges registered `WorkbenchFrame` containers from `WorkspaceDefinition` metadata. `FrameDefinition` holds stable identity, title, minimum spans and a default placement. `FramePlacement` is presentation-only zero-based grid state. The Overview uses a twelve-column grid with the accepted F1.5 arrangement: Recent Projects 0/0/6x1, Recent Reports 6/0/6x1, Quick Actions 0/1/12x1.

The three reusable content controls preserve the F1.5 lists, empty states, opening/removal behavior, report limit/sorting and Quick Actions. Typed events return control to `MainWindow`; the host has no feature-specific service calls. Existing standalone windows and command pathways remain unchanged.

## Compatibility and startup safety

MainWindow still owns startup reopen, refresh, menu commands and modal window ownership. ProjectWindow, ReportEditorWindow, ApplicationSettingsWindow and Historical Importer were inspected but not migrated. Their `ShowDialog`, lifecycle, unsaved-data and cancellation behavior is unchanged.

Source review confirmed that Overview refresh synchronously enumerates each recent project through `ProjectStore.Load` and `ReportStore.LoadAllReports`. `LoadAllReports` begins with `CleanupAbandonedDeleteFolders`, which can enumerate and delete abandoned report-delete directories; refresh is therefore not automatically read-only. Exceptions from project loading, directory access, cleanup or JSON enumeration can interrupt the aggregate refresh because there is no per-project catch boundary. Missing `project.json` is skipped by the existing null check. No new service calls or Core changes were introduced. A narrow future correction is an explicitly reviewed per-project safe-read boundary and/or non-mutating report-list API.

## Validation and regression

`WorkbenchLayoutValidator` was tested through the production implementation for valid defaults, stable IDs, duplicate/unknown IDs, negative coordinates, zero spans, column bounds, minimum spans, overlaps, adjacent/full-width placements and deterministic default recovery. Release App and SmokeTests builds succeeded with zero warnings/errors. The Release smoke suite passed with **119 sections and 2,770 assertions** (the prior 118/2,756 baseline plus 14 layout assertions).

The known local Windows SDK `MSB4184` restriction remains an environment limitation; hosted verification is required for the full Debug/Release sequence. Dependency locks, versions, workflows and the 476-file release-artifact preservation manifest remained unchanged; fresh preservation verification must report 476/476 matches. No release packaging or installer build was executed.

## Technical debt reconciliation

TD-003, TD-007, TD-009 and TD-015 remain inherited/open. F1.6 adds TD-016 for synchronous, potentially mutating Overview report enumeration and exception propagation; it is not a new Core defect and is not waived. Release-blocking TD-010 through TD-013 remain unchanged.

## Product-owner visual UAT

Record **PASS / FAIL / NOT TESTED** in an isolated synthetic profile: application launches visibly; Overview opens; no unexpected dialogs; menus remain available; Recent Projects, Recent Reports and Quick Actions render; headers/spacing and F1.5 appearance remain consistent; project opening/removal; report opening; New Project; Open Project; Application Settings; empty states; ProjectWindow; Reports and Search workspaces; minimum/default/maximized sizes; no clipping; keyboard traversal; visible focus; shortcuts; return from ProjectWindow and ReportEditorWindow; repeated refresh does not duplicate frames; clean shutdown.

## Artifacts, rollback and next slice

Use the existing non-destructive local test-build script to publish a new isolated directory and record the exact executable path and synthetic profile before visual review. Rollback is a normal revert of the F1.6 implementation commit; no data/settings migration is required. Recommended F1.7 scope is shell/workspace navigation only, after UAT feedback and separate authorization.
