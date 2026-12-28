# F1.6.2a — Startup Safety Verification and Refresh Hardening

## Status

Implementation is complete on `feature/application-modernization`, pending independent review. The starting commit was `e8326d6f4bd88838861f3ff81412cd88aeb9ebc0` (F1.6.2). No product data, dependencies, workflows, schemas, release artifacts or installer outputs were modified.

## Corrections

- Preservation fixtures now use the production-compatible `.0001.deleting.0123456789abcdef0123456789abcdef` name. Summary enumeration verifies directory/sentinel existence, sentinel content, complete relative-path/SHA-256 inventory and project/report metadata bytes. A separate operational fixture confirms `LoadAllReports` still performs established cleanup.
- `ReportStore.LoadReportSummaries` rejects non-positive directories, directory/report-number mismatches, undefined statuses and duplicate identities with diagnostics. It preserves valid unaffected summaries and does not repair storage.
- `OverviewRefreshCoordinator` serializes enumeration, retains only the newest pending request, cancels active cooperative work, rejects obsolete generations and starts no work after shutdown. A blocked synchronous filesystem call is not forcefully interrupted; its result is discarded before publication.
- New coordinator tests use task completion sources rather than sleeps and exercise supersession, pending replacement, shutdown and no-publication/no-new-work behavior.
- New assertions use the established `CompatibilityChecks.Assert` counter.

## Verification

- Release solution build: PASS, 0 warnings/errors.
- Standalone utility Release build: PASS; utility not executed.
- Dependency audit: PASS for all six projects in both normal and `win-x64` modes. Twelve physical repository lock files were unchanged; the audit exercised the twelve normal/win-x64 project restore combinations. Dependency versions, workflows and schemas are unchanged.
- Fresh 476-artifact preservation: PASS — 0 missing, 0 additional, 0 size mismatches and 0 SHA-256 mismatches.
- Release smoke: PASS, `Assertions passed: 2814`, `ALL SMOKE TESTS PASSED`. The established baseline was 2,794 assertions; F1.6.2a contributes 20 assertions. Section count is 121 (119 baseline sections plus the two F1.6.2a coverage sections).
- Debug build: BLOCKED locally because the already-running synthetic SPINgen process (PID 14048) held `CEI.ReportGenerator.Core.dll`; the build failed only at the copy step after 10 retries. The process was not terminated. Debug hosted verification remains the authoritative follow-up.
- Hosted Build 142: PASS per authorization. Hosted results for this corrective commit remain pending publication.
- Full local smoke remains subject to the managed-host Windows ACL behavior in the existing RecentProjectStore synthetic persistence case. This is recorded as an unresolved environment/verification limitation, not asserted as a product defect.

## Remaining limitations and TD-018

The summary pathway is read-only and bounded, but `RecentProjectStore.Load` still synchronously validates recent project locations and may persist pruned preferences. A temporarily unavailable network project can therefore be removed from recent history according to existing retention behavior; this slice does not change that behavior. Product-owner responsiveness testing remains pending. TD-018 is corrected for summary mutation and refresh concurrency, but remains qualified for these startup and UAT limitations.

## UAT and rollback

The F1.6.2 product-owner UAT checklist remains applicable; no UAT acceptance is inferred. The exact Release executable is `src/CEI.ReportGenerator.App/bin/Release/net10.0-windows/CEI.ReportGenerator.App.exe`; launch it only with an isolated synthetic profile. Roll back by reverting the F1.6.2a commit on this feature branch.
