# F1.9 — Frame Resizing and Visual Editing Guides

## Status

Implemented from accepted F1.8b commit `719132bdca453ce319606810245add10c61068f1` on `feature/application-modernization`. F1.8b acceptance was 28/28 PASS. F1.9a toolbox work is not implemented.

## Implementation

Workbench frame headers now render their registered titles and an edit-only grip. Edit mode exposes resize handles on every frame. Resize candidates are calculated from actual host column width and row height, validated through `LayoutEditSession` and `WorkbenchLayoutValidator`, and applied only on valid completion. Ctrl+Arrow moves the selected frame; Ctrl+Shift+Arrow resizes it. Minimum spans and workspace bounds remain authoritative, with no displacement or swapping.

The existing pointer anchor and host-relative mapping are retained. The live frame/content instances are never recreated for candidate preview or resize. Invalid and cancelled resize operations preserve the prior candidate. The bounded edit-only destination row remains managed by `WorkbenchHost`.

## Verification

- Release smoke regression includes valid/invalid resize, minimum-span, outside-edit and rejected-state coverage; final count is recorded after the verification run.
- STA visual/control-identity verification and the complete product-owner demonstration remain manual UAT concerns.
- Dependency, lock-file and release-artifact protections remain unchanged and are rechecked for this slice.

## Proposed F1.9a toolbox (not implemented)

Before dynamic membership changes, introduce a stable widget registry with required/optional classification, available-versus-active state, workspace compatibility, explicit content ownership, lifecycle transactions, and versioned profile compatibility. Add/remove/recall must validate complete membership and roll back atomically. Existing `WorkbenchHost` assumes a fixed required frame set and unique content ownership; those limitations must be resolved before any toolbox controls are authorized.

## UAT and rollback

Product-owner UAT must mark PASS / FAIL / NOT TESTED for visible titles, editing guides, movement preview, valid/invalid feedback, resize handles, horizontal/vertical resizing, snapping, minimums, collision/bounds rejection, cancellation, keyboard resizing, stability, Apply/Cancel/Reset, content preservation, window sizes, scrolling, commands, shutdown and restart default layout. Revert the F1.9 commit on `feature/application-modernization`; do not begin F1.9a automatically.

## Corrective implementation pass

The corrective pass makes resize gestures transactional: the complete candidate is captured at gesture start, intermediate proposals are restored from that snapshot before validation, and only the final valid release is applied to the host. Invalid/cancelled gestures restore the snapshot and clear the preview. Edit mode now draws a noninteractive dashed grid and semantic valid/invalid placement outline; the header Thumb is hit-test disabled in locked mode so registered titles remain readable. Final corrective smoke verification remains `2,862` assertions with `ALL SMOKE TESTS PASSED`.

## Corrective pass 2

Starting commit `4423664a5899f8083e8e5c05b8674fb0454776cc`. The session now exposes read-only placement wrappers and a temporary proposal API. Mouse and keyboard moves, resizes, and Reset use the same host-first candidate application method; a rejected host update leaves the session candidate unchanged. Pointer movement validates proposals without committing them. The move and resize completion paths clear their preview; an out-of-grid move also clears its stale preview. Resize snapping uses actual row boundaries and grid width. The frame header has an explicit transparent Thumb template, while the resize handle and selected frame have separate visual treatments. Guide brushes are resource keys. The host redraws grid guides after layout size changes.

Verification: Release solution build PASS with zero warnings and errors; Release smoke PASS with `2,876` assertions, including new production-session and STA host checks. One earlier smoke attempt encountered a transient temporary file move failure in RecentProjectStore isolation; a repeat passed. Dependency audit PASS for both normal and `win-x64` graphs. Standalone utility Release compile PASS. The Debug solution build remains blocked by the already running SPINgen PID 14048 locking the Debug Core DLL; it was not terminated, so Debug smoke could not be freshly run. All 12 lock hashes match the starting commit. The 476 protected artifacts have zero missing, additional, size or SHA-256 mismatches. No dependency or workflow file changed.

Technical review and product-owner UAT remain pending. The automated suite does not prove actual pointer capture loss, scrolled window interaction or all visual contrast states. F1.9a remains outside scope.
