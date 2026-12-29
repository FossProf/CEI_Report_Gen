# F1.8a — Interactive Positioning Correction

## Status

Implemented from `79baf26c23c32e6344d769620f9907b19d95c26b` on `feature/application-modernization`. This correction keeps the F1.8 presentation-only layout model and adds an explicit drag lifecycle, bounded edit surface, deterministic coordinate mapping, and all-frame keyboard selection. Product-owner UAT remains pending.

## F1.8 dispositions

- F1.8-01 drag lifecycle: header `Thumb` now reports start, delta, completion and cancellation; the host tracks the active identity and cancellation boundary.
- F1.8-02 destination surface: edit mode exposes one bounded fixed-height row beneath the occupied Overview extent; locked mode does not retain the extra row.
- F1.8-03 coordinate mapping: pointer positions are host-relative, reject negative/right-edge/vertical out-of-bounds coordinates, and scan actual row heights rather than assuming equal Auto rows.
- F1.8-04 preview and rejection: deltas update a proposed placement and status diagnostic only; the candidate is committed on valid completion, while cancellation/rejection preserves the prior candidate.
- F1.8-05 keyboard positioning: a frame selector covers Recent Projects, Recent Reports and Quick Actions; Ctrl+Arrow uses the same model validator and reports host failures.
- F1.8-06 synchronization: Apply, Cancel and Reset inspect `ApplyPlacements` and retain editing state when host application fails.
- F1.8-07 session protection: Reset is edit-only, unknown identities are diagnosed, repeated Begin preserves the original pre-edit snapshot, and candidate collections are copied on state transitions.
- F1.8-08 regression coverage: tautological invalid-result assertion removed and replaced with production validator inputs for zero spans, negative coordinates, bounds, overlap and missing membership.

## Verification

- Release smoke build and run: PASS, `2,856` assertions; `ALL SMOKE TESTS PASSED`.
- New model coverage includes outside-edit movement/reset, explicit bounds, unknown diagnostics, isolation, required membership, repeated Begin, nondefault Reset/Cancel and Reset/Apply, repeated Apply, and rejected-state preservation.
- STA WPF integration remains manual/hosted review coverage; this slice did not add a fake dictionary substitute for actual controls.
- Strict Release solution build: PASS, 0 warnings/errors. Strict Debug solution build remains blocked by SPINgen PID 14048 locking the Debug Core DLL; the process was not terminated.
- Standalone `UpdateTemplateTags` Release compile: PASS; it was not executed.
- Dependency audit: PASS for all six projects in normal and `win-x64` modes.
- Twelve physical lock files: unchanged by SHA-256. Release-artifact preservation: PASS for all 476 scoped files with zero missing, extra, size or SHA-256 mismatches.
- Main remains `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`; `modernization/net10` remains `ea8f0c07a002996579c928441bd0df556dfc4e87`.
- Hosted Build 148 was accepted PASS for the F1.8 baseline; the F1.8a push-triggered run is pending after publication.

## Isolation and UAT

The test build uses a unique temporary publish directory and synthetic smoke-test workspace; no installed application, production project data, installer or release package was touched. Product-owner UAT must use PASS / FAIL / NOT TESTED for the original F1.8 checklist plus newly available row, every-frame mouse and keyboard movement, slow/rapid pointer movement, invalid feedback, cancellation, repeated movement, different window dimensions, scrolled workbench, Cancel after nondefault Apply, and Reset followed by Apply.

## Limitations and rollback

Layout persistence, resizing, displacement, profiles, visibility and cross-workspace movement remain deferred. Full visual focus, pointer-capture-loss and scrolled-window review requires STA/manual UAT. Revert the F1.8a commit on `feature/application-modernization`; do not begin F1.9 automatically.

F1.8b closes the mouse-completion host synchronization defect; see [F1.8b Implementation](Feature-Modernization-F1.8b-Implementation.md).
