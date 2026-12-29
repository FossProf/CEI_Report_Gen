# F1.7 — Main Shell and Workspace Navigation

## Status

Implemented on `feature/application-modernization` from accepted F1.6 commit `66bbd0d326e2f0ff7f400314ecea84885959c051`; independent review is pending. F1.6 product-owner acceptance was recorded as 24 PASS, 0 FAIL, 0 NOT TESTED on December 28, 2026. That acceptance is distinct from automated and hosted verification.

## Architecture

MainWindow remains the sole application shell and retains its File, Tools and Help menus, startup reopen behavior, ownership rules and existing Overview WorkbenchHost. A native WPF TabControl provides horizontal mouse and keyboard navigation for stable IDs `overview`, `reports`, `fieldNotes`, `documents` and `tools`. Registration is supplied by `WorkspaceRegistry`; `WorkspaceNavigator` owns active-ID validation without coupling to project/report/settings schemas.

Overview is the default tab and its existing frame instances and layout remain owned by the same TabItem. Reserved tabs use restrained `ReservedWorkspaceView` placeholders and do not imply operational Reports, Field Notes, Documents or Tools features. Tab content is created once during shell initialization and is not reconstructed on activation. Switching changes normal WPF visual-tree attachment and may raise `Loaded`/`Unloaded`; continuous attachment and focus retention are not promised. No refresh is requested on reactivation; existing command-driven refreshes remain unchanged. Shutdown cancels the accepted bounded Overview coordinator.

## Verification

`WorkspaceNavigationChecks` uses the shared `CompatibilityChecks.Assert` counter to verify unique literal IDs, display names, default/valid/invalid/repeated activation, switching, reserved classification and invalid-definition rejection. Existing frame identities and placements remain covered by prior regression checks. Full MainWindow STA integration remains a documented limitation.

## Product-owner UAT

The user explicitly reported “all uat tests pass” in chat on December 28, 2026. That is the source of the recorded 20/20 product-owner result: visible launch, Overview default, all five tabs, active-tab indication, mouse and keyboard navigation, reserved content, Overview preservation, existing commands/windows, minimum and maximized layouts, repeated switching and clean shutdown. This is distinct from automated and hosted verification.

## Limitations and UAT

Workspace selection is not persisted. Frame layout editing, profiles, tabs beyond these reserved placeholders, and migration of standalone windows remain out of scope.

## Rollback and next scope

Revert the F1.7 commit on `feature/application-modernization`; `main` and `modernization/net10` are unaffected. Recommended F1.8 scope is an assessment and narrowly tested presentation-only layout interaction contract, limited to explicit edit-mode affordances and validation before any persistence work.
