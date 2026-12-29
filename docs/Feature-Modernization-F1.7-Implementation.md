# F1.7 — Main Shell and Workspace Navigation

## Status

Implemented on `feature/application-modernization` from accepted F1.6 commit `66bbd0d326e2f0ff7f400314ecea84885959c051`; independent review is pending. F1.6 product-owner acceptance was recorded as 24 PASS, 0 FAIL, 0 NOT TESTED on December 28, 2026. That acceptance is distinct from automated and hosted verification.

## Architecture

MainWindow remains the sole application shell and retains its File, Tools and Help menus, startup reopen behavior, ownership rules and existing Overview WorkbenchHost. A native WPF TabControl provides horizontal mouse and keyboard navigation for stable IDs `overview`, `reports`, `fieldNotes`, `documents` and `tools`. Registration is supplied by `WorkspaceRegistry`; `WorkspaceNavigator` owns active-ID validation without coupling to project/report/settings schemas.

Overview is the default tab and its existing frame instances and layout remain in the same visual tree. Reserved tabs use restrained `ReservedWorkspaceView` placeholders and do not imply operational Reports, Field Notes, Documents or Tools features. Tab content is created once during shell initialization and is not reconstructed on activation. No refresh is requested on reactivation; existing command-driven refreshes remain unchanged. Shutdown cancels the accepted bounded Overview coordinator.

## Verification

`WorkspaceNavigationChecks` uses the shared `CompatibilityChecks.Assert` counter to verify unique literal IDs, display names, default/valid/invalid/repeated activation, switching, reserved classification and Overview content identity. Existing frame identities and placements remain covered by prior regression checks. Release smoke passed with `2,824` assertions (`121` baseline sections plus the new navigation coverage). The local strict Debug build remains blocked by the already-running SPINgen process holding the Debug Core DLL; it was not terminated. Hosted Build 144 was in progress at handoff.

## Product-owner UAT

Product-owner review reported all 20 F1.7 checklist items **PASS**: visible launch, Overview default, all five tabs, active-tab indication, mouse and keyboard navigation, reserved content, Overview preservation, existing commands/windows, minimum and maximized layouts, repeated switching and clean shutdown. This is recorded as product-owner acceptance and remains distinct from automated and hosted verification.

## Limitations and UAT

Workspace selection is not persisted. Frame layout editing, profiles, tabs beyond these reserved placeholders, and migration of standalone windows remain out of scope.

## Rollback and next scope

Revert the F1.7 commit on `feature/application-modernization`; `main` and `modernization/net10` are unaffected. Recommended F1.8 scope is an assessment and narrowly tested presentation-only layout interaction contract, limited to explicit edit-mode affordances and validation before any persistence work.
