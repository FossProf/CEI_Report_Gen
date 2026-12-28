# SPINgen F1.6.1a — Frame Host Transaction and Lifecycle Correction

## Status

**PARTIAL pending independent review.** F1.6.1a started from reviewed commit `d5fc8ed4ebaca1322f60afb14be13028208fa24f` on `feature/application-modernization`. It is a narrow internal host correction; no new workbench feature was added.

## Corrections

`WorkbenchHost.ApplyLayout` now performs validator resolution, required-content checks, duplicate-reference checks, existing ownership checks, external-parent checks and candidate-frame staging before committing the active visual tree. New frame containers are staged without content and receive content only during the commit phase, which permits safe removed-content re-registration.

For unchanged identities/content, the existing `WorkbenchFrame` and content remain attached and are repositioned in place. Grid children are cleared only when frame membership changes. Grid definitions are rebuilt only when dimensions change. Removed frames are detached, content replacement is explicit, and duplicate or externally parented content is rejected.

The commit path snapshots frame content, grid coordinates/spans, margins, membership and grid definitions. If a commit operation raises an applicable WPF argument/invalid-operation exception, the snapshot is restored and the previous frame dictionary remains active. Validation failures occur before mutation. This is a focused transaction sequence, not a generalized transaction framework.

## Focused regression coverage

`WorkbenchLayoutChecks` now consumes the authoritative production Overview definition and verifies duplicate placements, zero spans, minimum spans, actual repositioning coordinates/spans, stable frame/content identity, content replacement, frame removal and re-registration, externally parented content rejection, prior-layout preservation after failed application, meaningful TextBox state preservation, and no Loaded/Unloaded cycle during ordinary repositioning. The WPF checks run with actual controls on an STA thread and a shown test window. Focus preservation was not asserted because reliable focus ownership is environment-dependent; the test records content-state preservation instead.

## Verification

- Release SmokeTests build: passed with zero warnings/errors.
- Local smoke suite: **119 sections, 2,794 assertions, all passed**.
- New WPF lifecycle and transaction assertions: passed.
- Dependency security audit: passed for normal and win-x64 graphs (all six projects audited).
- Locked utility restore: passed with lock immutability.
- Standalone `UpdateTemplateTags` Release compilation: passed, zero warnings/errors.
- Local Debug solution build: blocked by the known `MSB4184` Windows SDK permission restriction; hosted verification is required for Debug.
- Twelve dependency locks: unchanged.
- Fresh protected-artifact verification: expected 476, actual 476, missing 0, additional 0, size mismatches 0, SHA-256 mismatches 0.
- Existing workflows, Core services, schemas, dependencies and release artifacts: unchanged.

## UAT evidence

Developer and automated verification are distinct from product-owner acceptance. The product-owner explicitly accepted F1.5, but no independent itemized product-owner acceptance record for F1.6 or F1.6.1 was supplied to this corrective slice. No F1.6/F1.6.1 UAT item is newly represented as independently observed PASS here.

## Limitations and rollback

TD-018 startup safety remains outside scope. Layout editing, tabs, dragging, resizing, persistence, themes and F1.7 remain deferred. Rollback is a normal revert of the F1.6.1a implementation commit; no project, report or settings migration is required.
