# F1.9a — Widget Toolbox and Dynamic Frame Membership

## Status

Implemented on `feature/application-modernization` from accepted F1.9 commit `74f94ba75e7986eef2c30d5aba4504f2838472ab`. Implementation commit: `4b0b667`. This slice adds a registry-backed, edit-only toolbox for the three existing optional Overview widgets; it does not add new widgets, persistence or profiles.

## Design

`WorkbenchWidgetRegistry` owns stable frame identities, titles, compatibility and `FrameDefinition` metadata. `FrameDefinition.IsRequired` distinguishes future required widgets from the three current optional Overview members. The validator accepts omission of optional frames, rejects omission of required frames, and continues to reject unknown IDs, duplicates, collisions, invalid spans and bounds.

`LayoutEditSession` now tracks active candidate placements, stored widget placements, and pre-edit snapshots. Remove/store and recall are validated proposals and commit only after `WorkbenchHost.ApplyPlacements` succeeds. Apply retains membership for the application session; Cancel restores the exact pre-edit membership; Reset restores all three defaults and clears stored toolbox state. Failed host application leaves both active and stored membership unchanged.

`WorkbenchHost` reuses retired `WorkbenchFrame` instances on recall, keeps content ownership explicit, and does not duplicate event subscriptions. The right-side toolbox is visible only in edit mode. Store controls are edit-only header actions; toolbox Add buttons are keyboard accessible and also initiate mouse drag/drop into the grid. Valid and invalid recall previews use the existing noninteractive guide overlay. Empty active membership remains recoverable through Edit Layout and the toolbox.

## Verification

- Release smoke suite: **2,902 assertions PASS**, `ALL SMOKE TESTS PASSED`.
- New model coverage: registry identity/compatibility, optional and required omission, removal, stored membership, recall, Reset and Cancel.
- New STA WPF coverage: visual removal, empty workspace recovery, recalled frame identity preservation, existing content/lifecycle checks and prior resize regressions.
- Release solution build, dependency audit, locked restore checks and protected-artifact verification are required final gates and are recorded below after the final commit.
- `UpdateTemplateTags` was not executed, per authorization.

Final local verification: Release solution build PASS (0 warnings/errors); Debug solution build was blocked by the pre-existing SPINgen PID 14048 lock on the Debug Core DLL; dependency security audit PASS for normal and `win-x64`; 12 lock files unchanged; protected artifact comparison PASS (`476 expected`, `476 actual`, `0 missing`, `0 extra`, `0 size/SHA-256 mismatches`); standalone UpdateTemplateTags Release compilation PASS and it was not executed. Hosted Debug verification remains an external review gate.

## UAT build and instructions

Isolated Release UAT executable (built 2026-12-29 21:04:10 -05:00, Release, source commit `4b0b667`): `C:\Potential Projects\CEI Tools\CEI_Report_Gen\tmp\f19a-4b0b667-review\CEI.ReportGenerator.App.exe`. Use synthetic project data only. Launch the executable, choose Edit Layout, click Store on Recent Reports, confirm it disappears from the grid and appears in the Widget toolbox, then use Add or drag it to an empty grid location. Verify valid/invalid destination feedback, repeated store/recall, empty-workspace recovery, keyboard frame selection, Apply, Cancel, Reset and locked-mode hiding of the toolbox and Store controls. Restart should show the default three-frame layout; F1.9a does not persist layouts.

## Limitations and rollback

Drag/drop UAT remains product-owner visual verification; automated STA checks do not replace it. The toolbox has no search, categories, floating window, persistence or plugin mechanism. Roll back by reverting the F1.9a commit on `feature/application-modernization`; do not merge protected branches or begin F1.10.

## Corrective pass

Starting HEAD `b8116b97214a73d6fba8960ffa729b96157bfc6d`. The toolbox grid column is now zero-width and the workbench has no reserved right margin in locked mode; edit mode enables the column and margin. Recall previews use retained session dimensions and the same validated proposal used by final Add/drop application. Add searches deterministic row/column candidates when a retained location is occupied.

Widget drag data uses the dedicated `SPINgen.WidgetFrame` format, rejects malformed/unknown data, reports native Copy/None effects from actual validity, clears previews on drag leave/drop rejection, and starts only after the system drag threshold. Store controls are suppressed for required frames. Host membership changes remove/add only affected children, preserve unrelated frame instances and lifecycle state, and snapshot retired ownership for rollback. Registry definitions are immutable read-only copies.

Focused regression additions cover optional/required membership, fallback recall, failed recall preservation, unknown widget identity, empty workspace recovery, recalled frame identity, incremental membership and required-frame Store suppression. Release smoke verification passes **2,913 assertions**. Release solution build passes with zero warnings/errors. Debug remains blocked by SPINgen PID 14048 locking the Debug Core DLL. Dependency audit, utility compilation, lock-file and 476-artifact verification pass as recorded for this corrective pass.

Corrective implementation commit: `88228ef`. Fresh isolated Release UAT executable (built 2026-12-30 10:27:11 -05:00, source commit `88228ef`): `C:\Potential Projects\CEI Tools\CEI_Report_Gen\tmp\f19a-corrective-88228ef-review\CEI.ReportGenerator.App.exe`.
