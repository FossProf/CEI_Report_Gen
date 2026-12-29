# F1.8b — Positioning Integration and Functional Closeout

## Status

Implemented from `dc06205448b0cb6ccff80e5172be9886e5be893c` on `feature/application-modernization`. Valid completed drags now apply the candidate to the live host before remaining in edit mode; invalid or cancelled drags preserve the previous candidate.

## Review finding dispositions

- Final pointer location is revalidated, then candidate and host are updated through one checked pathway.
- Invalid, out-of-surface and cancelled completions clear the proposed destination.
- A fixed-height vacant row is maintained beneath the occupied extent during editing and removed in locked mode.
- Pointer mapping uses LayoutGrid-relative coordinates and a captured pointer-to-frame anchor; actual row heights are scanned and bounds are explicit.
- Keyboard, mouse completion and Reset inspect host application results; invalid candidates are rejected before host state changes.
- Applied, candidate and pre-edit collections use defensive copies; Reset and movement remain edit-only.
- The all-frame selector and diagnostics replace the stale Recent Projects-only instruction.

## Verification

- Release smoke: PASS, `2,856` assertions; `ALL SMOKE TESTS PASSED`.
- Strict Release build: PASS. Strict Debug build: BLOCKED by existing SPINgen PID 14048 locking the Debug Core DLL; process left running.
- Dependency audit: PASS for normal and `win-x64` graphs. Utility Release compilation: PASS; utility not executed.
- Twelve lock files unchanged. Fresh artifact manifest: 476 files, zero missing, extra, size or SHA-256 mismatches.
- Hosted Build 149: PASS per authorization. No F1.8b hosted run was visible at publication time.

## Functional demonstration and UAT

Automated tests cover model validation and state isolation. The requested end-to-end mouse sequence, visual movement, pointer capture loss, scrolling and STA control identity checks remain NOT TESTED in this environment. Product-owner UAT should mark PASS / FAIL / NOT TESTED for the original F1.8/F1.8a checklist and every-frame mouse/keyboard movement, new-row movement, invalid final release, cancellation, different window sizes, scrolling, Cancel after nondefault Apply and Reset followed by Apply.

## Isolation and rollback

The application was published to a unique temporary directory with a synthetic test workspace; it was not installed or launched by this slice. No production data, installer or release package was accessed. Roll back the F1.8b commit on the feature branch; do not begin F1.9.

F1.9 is the authorized follow-on slice; F1.9a toolbox development remains unauthorized.
