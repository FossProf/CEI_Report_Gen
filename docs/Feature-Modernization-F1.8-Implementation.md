# F1.8 — Layout Edit Mode and Frame Positioning

## Status

Implemented on `feature/application-modernization` from accepted F1.7a commit `8bc9e9520f4773010dbe40079448156f46106e6d`; independent review is pending. F1.7 product-owner acceptance remains explicitly recorded as 20 PASS on December 28, 2026.

## Architecture

`LayoutEditSession` is a presentation-layer model independent of storage and settings. It tracks the applied layout, pre-edit snapshot and temporary candidate. `Begin`, `TryMove`, `Reset`, `Apply` and `Cancel` keep candidate mutation isolated and reuse `WorkbenchLayoutValidator` for every placement. Apply is session-only and does not persist layout; Cancel restores the pre-edit layout; Reset restores the production default candidate.

The existing Overview `WorkbenchHost` retains frame and content instances and updates attached Grid coordinates through `ApplyPlacements`. A native WPF `Thumb` overlay on each frame header supplies mouse drag deltas. The host maps the delta against the actual twelve-column width and current row `ActualHeight` values, then validates the resulting candidate. Invalid or colliding destinations leave the prior candidate unchanged. `Ctrl+Arrow` provides the keyboard path for the Recent Projects frame and uses the same validation. Workspace switching is blocked while editing until Apply or Cancel; shutdown cancels the coordinator and never applies unfinished edits.

## Verification

- Starting commit: `8bc9e9520f4773010dbe40079448156f46106e6d`.
- Release solution build: PASS, 0 warnings/errors (`dotnet build CEI_Report_Gen.sln --configuration Release --no-restore`).
- Debug solution build: BLOCKED by the already-running SPINgen process PID 14048 holding `CEI.ReportGenerator.Core.dll`; MSB3027/MSB3021 remained after the normal retry cycle. The process was not terminated.
- Standalone `UpdateTemplateTags` Release compile: PASS, 0 warnings/errors. The utility was not executed.
- Release smoke: PASS, `2,848` assertions and `ALL SMOKE TESTS PASSED`.
- F1.8 editing coverage exercises locked mode, candidate isolation, horizontal/vertical moves, negative/out-of-bounds/overlap/unknown rejection, span and membership preservation, rejected-candidate preservation, Apply, Cancel, Reset and repeated cycles.
- Dependency security audit: PASS for all six projects in both normal and `win-x64` modes; low/moderate advisories remain warnings under the repository policy.
- All twelve physical lock files (six standard plus six `win-x64`) match the accepted starting commit by SHA-256.
- Release-artifact preservation: PASS; all 476 scoped files under installer, release and publish directories matched the recorded path, size and SHA-256 manifest with zero missing, extra or mismatched files.
- Main remains `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`; `modernization/net10` remains `ea8f0c07a002996579c928441bd0df556dfc4e87`.
- No Core, schema, workflow, installer, production-data or release-artifact changes are authorized.

## UAT checklist

Product-owner review should use PASS / FAIL / NOT TESTED for the 27 requested items: visible launch; locked Overview; existing controls; Edit Layout activation; visual distinction; drag affordances; mouse drag; snapping; horizontal/vertical movement; valid/invalid feedback; overlap/out-of-bounds rejection; keyboard movement; Apply; Cancel; Reset; Cancel-after-Reset; repeated cycles; content preservation; workspace switching; minimum/maximized layouts; existing commands; shutdown; and restart default-layout behavior. No F1.8 acceptance is inferred.

## Limitations and rollback

Layout is not persisted, resizing and collision displacement are excluded, and full STA visual interaction/focus verification remains manual UAT. F1.8a corrects the interactive positioning lifecycle and bounded destination mapping. Revert the F1.8/F1.8a commits on `feature/application-modernization`; do not begin F1.9 automatically.
