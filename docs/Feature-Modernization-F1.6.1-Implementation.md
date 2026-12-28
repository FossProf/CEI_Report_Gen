# SPINgen F1.6.1 — Workbench Foundation Hardening

## Status

**PARTIAL pending independent review.** F1.6.1 started from `c7f4bd1c5c882e0849a6ca7e0cdf3424ad5c5ed0` on `feature/application-modernization`. The corrective implementation commit is `7c01ad2be5f4d302fdf7111830a6a0a398d070eb`; this record is submitted for independent review.

## Review dispositions

### F1.6-01 — TD identifier correction

The new Overview startup/report-enumeration issue is now **TD-018**. The original TD-016 Historical UAT record discrepancy and its resolution evidence remain unchanged. A repository identifier scan found no duplicate active issue identifiers.

### F1.6-02 — Safe layout recovery

`WorkbenchLayoutValidator.Resolve` now validates workspace metadata and frame definitions first, validates default placements independently, and validates requested placements separately. Invalid requested placements recover only to a verified default. Invalid definitions or defaults return a controlled diagnostic; the host does not apply them. `ResolveOrDefault` throws an explicit diagnostic for callers that require a layout rather than silently returning malformed state.

### F1.6-03 — Frame ownership and lifecycle

`WorkbenchHost` retains a stable frame-instance map. Repeated application with unchanged identities reuses both `WorkbenchFrame` and content instances; placement changes update grid properties only. Content replacement is explicit, duplicate content ownership is rejected, removed frame identities leave the active map, and failed applications preserve the previous valid grid. The lifecycle tests exercise actual WPF controls on an STA thread and verify identity and content-state preservation.

### F1.6-04 — Grid boundaries

The validator bounds layouts to 64 columns, 256 rows and 4,096 occupied cells. It checks coordinates, spans and combined extents using 64-bit arithmetic before host allocation. These limits support future interactive workspaces without permitting unbounded WPF row/column allocation. No packing or displacement is implemented.

### F1.6-05 — Minimum dimensions

The frame minimum column spans remain 6, 6 and 12 for Recent Projects, Recent Reports and Quick Actions. These values preserve the accepted default arrangement and current content readability. Interactive resize behavior is not implemented or claimed; practical resize validation belongs to F1.9.

### F1.6-06 — Production definition and tests

`OverviewWorkspaceDefinition.Create()` is the single authoritative Overview definition consumed by `MainWindow` and smoke tests. Stable identifiers and the `overview` workspace identity are defined there. Coverage includes production defaults, duplicate definitions/placements, unknown and missing frames, invalid defaults, dimensions, excessive coordinates, overflow-safe extents, adjacent/overlap cases, deterministic fallback, controlled invalid-default failure, valid-layout preservation and actual STA WPF repeated application.

### F1.6-07 — Evidence correction

The F1.6 record now distinguishes implementation/regression evidence from product-owner-reported UAT. The product owner reported the UAT acceptable in chat, but no itemized independent reviewer record was supplied; F1.6.1 does not convert that report into independently observed PASS results. Fresh artifact verification for this slice must record expected/actual counts, missing/additional files, size mismatches and SHA-256 mismatches. Hosted Build 138 status must be recorded from the actual run after publication.

### F1.6-08 — Startup safety

TD-018 preserves the confirmed risk without Core changes. The proposed future correction is limited to a non-mutating report-summary enumeration API, per-project failure isolation, unavailable-storage diagnostics, responsive/cancellable refresh and stale-refresh protection while retaining cleanup in its intended operational path. Affected methods are `MainWindow.RefreshOverviewWidgets`, `MainWindow.LoadOverviewReports` and `ReportStore.LoadAllReports`/`CleanupAbandonedDeleteFolders`. Proposed tests use isolated synthetic projects and verify partial results, diagnostics, cancellation and no unintended cleanup during summary reads. Implementation is explicitly deferred.

## Verification evidence

- Release build: passed with zero warnings/errors.
- Release smoke suite: **119 sections, 2,783 assertions, all passed**; includes the actual STA WPF lifecycle tests.
- Twelve dependency locks: unchanged.
- Existing workflows, dependencies, Core services and schemas: unchanged.
- Fresh 476-file artifact verification: expected 476, actual 476, missing 0, additional 0, size mismatches 0, SHA-256 mismatches 0.
- Hosted Build 138: independently verified successful (run `52369777133`, job `161982663341`); dependency audit, locked restore, Debug/Release builds, Debug/Release smoke tests and standalone utility compilation all completed successfully. Hosted Build 138 recorded the pre-hardening 2,770-assertion baseline; the local corrective suite passed 2,783 assertions.
- Hosted Build 139 for `7c01ad2be5f4d302fdf7111830a6a0a398d070eb`: independently verified successful (run `52372140025`, job `161990808440`); audit, locked restore, Debug/Release builds, Debug/Release smoke tests and standalone utility compilation all completed successfully. Both hosted smoke configurations passed **2,783 assertions**.

## Remaining limitations and UAT

Local Debug/native execution remains subject to the known `MSB4184` Windows SDK restriction. Product-owner UAT remains a separate evidence class: the reported acceptance is retained, but reviewer-independent itemized results are not available. No F1.7 work, installer generation, release packaging, production-data access or Core correction was performed.

F1.6.1a subsequently corrected frame-host transaction and lifecycle behavior; see [F1.6.1a Implementation](Feature-Modernization-F1.6.1a-Implementation.md).

## Rollback

Revert the F1.6.1 implementation commit(s) as a normal Git operation. No project, report or settings migration is required. The F1.6 reusable frame architecture and prior artifacts remain recoverable at the starting commit.
