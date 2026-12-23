# M11.3.1c.2 — Date Regression Completion

## Status

PASS. Implemented and verified on `modernization/net10`. This slice changed only the smoke-test regression helper and this implementation record; production source was not modified.

- Starting commit: `e3a305e2480382e21320d68cb1f9144397c7b2b6`
- Prior M11.3.1c hosted Build: run `50581425185`, job `156075234096`, successful
- Authorized files changed: `src/CEI.ReportGenerator.SmokeTests/IssuedReportDateCultureChecks.cs` and this document
- M11.3.1c.1 UAT remains pending product-owner execution.

## Implementation

The regression helper now uses literal, invariant expected values for the default long-form date and each supported explicit format. It no longer derives expected values through the culture-sensitive API under test. The matrix covers en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA (Um Al Qura), and invariant culture, with four representative dates including a leap day.

The checks additionally verify the issued report heading and project number independently, preserve Unicode and temperature text, validate embedded photo/signature hashes, and verify the supported typed display-name configuration (`Zoë Inspector` and `李经理`) plus both signature content-control aliases.

Two surrounding-literal fixtures replace the date value cell with `BEFORE {project.report.date} AFTER` and assert the exact resulting text `BEFORE February 3, 2024 AFTER` under en-US and ar-SA. This confirms surrounding literal text is preserved while the date is finalized.

Persisted finalization is exercised for ar-SA and de-DE. After finalization, metadata is reopened under en-US and the date, report number, final status, filename, final path, and SHA-256 of the DOCX are unchanged.

## Historical parser characterization

Every generated matrix document is classified explicitly as accepted with the correct date, accepted without a date, accepted with an incorrect date, or rejected. Default, ISO, and `MM/dd/yyyy` documents classify as correct-date. The legacy `yyyy/mm/dd` format is explicitly characterized as unsupported: in the exercised cultures it is rejected (status `Failed`, no extracted date/report number, with filename diagnostics). This is recorded as a known historical-importer limitation for a future dedicated slice; no importer production code was changed here.

Independent negative controls demonstrated that the assertions catch regressions:

1. A disposable checkout with the old default formatter failed under de-DE because it produced `Februar 3, 2024` instead of `February 3, 2024`.
2. A disposable ar-SA control with the old explicit formatter (`yyyy-MM-dd`) failed the assertion: expected `2024-02-03`, actual `1445-07-22` (Um Al Qura calendar), with a nonzero process exit.

## Verification evidence

- Debug solution build, strict warnings: passed, 0 warnings/errors.
- Debug smoke: passed, 56 sections, 2,207 assertions.
- Release solution build, strict warnings: passed, 0 warnings/errors.
- Release smoke runs 1 and 2: passed, 56 sections, 2,207 assertions each.
- Standalone `UpdateTemplateTags` Release build: passed.
- Dependency/security audit and restore: passed.
- Analyzer rebuild (`AnalysisMode=Recommended`, analyzers enabled): passed; 27 distinct pre-existing CA1305 diagnostics remain, with no new production remediation in this slice.
- Existing release-artifact inventory: 476 files checked by relative path, size, and SHA-256; 0 mismatches.
- Production source files `TemplateFiller.cs` and `Program.cs` were unchanged.

The permanent date matrix generated 56 DOCX files (28 default plus 28 explicit). The run also generated two surrounding-literal fixtures and two persisted-finalization fixtures in isolated temporary workspaces. No tracked release artifact was overwritten.

## Limitations and rollback

The historical `yyyy/mm/dd` parser limitation remains intentionally unmodified and should be addressed only by an authorized historical-importer slice. Hosted CI verification for this commit is to be reported after publication. Product-owner UAT for M11.3.1c.1 is still outstanding.

Rollback is `git revert <this-commit>` on `modernization/net10`; this removes only the regression-helper additions and this document. Do not move the baseline tag or modify `main`.
