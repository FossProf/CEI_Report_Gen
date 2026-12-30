# F1.9a — Widget Toolbox and Dynamic Frame Membership

## Status

Implemented on `feature/application-modernization` from accepted F1.9 commit `74f94ba75e7986eef2c30d5aba4504f2838472ab`. This slice adds a registry-backed, edit-only toolbox for the three existing optional Overview widgets; it does not add new widgets, persistence or profiles.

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

## UAT build and instructions

An isolated Release executable is produced under `tmp` after commit, without overwriting accepted F1.9 or historical artifacts. Use synthetic project data only. Launch the executable, choose Edit Layout, click Store on Recent Reports, confirm it disappears from the grid and appears in the Widget toolbox, then use Add or drag it to an empty grid location. Verify valid/invalid destination feedback, repeated store/recall, empty-workspace recovery, keyboard frame selection, Apply, Cancel, Reset and locked-mode hiding of the toolbox and Store controls. Restart should show the default three-frame layout; F1.9a does not persist layouts.

## Limitations and rollback

Drag/drop UAT remains product-owner visual verification; automated STA checks do not replace it. The toolbox has no search, categories, floating window, persistence or plugin mechanism. Roll back by reverting the F1.9a commit on `feature/application-modernization`; do not merge protected branches or begin F1.10.
