# LM1.2 — Standalone Historical Report Photograph Conversion Utility

## Scope and branch isolation

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `tools/legacy-report-photo-converter`
- Starting commit: `0b24c67956c1b8aeed24a65a13484e18f9d6b728` (accepted LM1.2 baseline)
- LM1.2b implementation commit: recorded after the corrective changes are committed.
- Protected branches and the LM1.1 maintenance branch were not modified.

LM1.2 adds a standalone, one-time conversion utility. It does not add an SPINgen application feature, change report generation, modify templates or schemas, or require the SPINgen application, original templates, original photograph files, Word, network access or administrative privileges.

## Utility behavior

`tools/SPINgen.ReportPhotoFixer/` is a standalone .NET 8 WPF application using the existing OpenXML 3.0.2 dependency. Its conversion engine remains independent of the graphical shell. It identifies legacy photograph tables by the combination of embedded body photographs and associated `Photo N` caption paragraphs. It does not classify a table from borders, filenames or image IDs alone. Tables with ambiguous associations are skipped as a whole.

Eligible reports are copied to a separate destination and converted in place only within that temporary copy. The utility:

- preserves embedded image parts, hashes, captions and order;
- clones the existing drawing metadata and transformations, adds aspect-ratio locking and scales down only when section bounds require it;
- emits centered body-level image paragraphs followed immediately by centered captions;
- sets image trailing spacing and caption preceding spacing to zero, and caption trailing spacing to 480 twips;
- inserts page breaks before photographs 3, 5, 7, and so on;
- removes only identified legacy photograph tables and their repeat-page instruction;
- preserves unrelated tables, narrative text, headers, logos, signatures, styles, section settings and document properties;
- recognizes already compliant LM1.1 reports and skips them without progressive changes; and
- uses temporary output files, refuses existing destination files and continues after individual failures.

Digitally signed packages, Word temporary files, corrupted/protected documents, unsupported documents and ambiguous structures are reported and skipped. Conversion never overwrites a source report.

## LM1.2b compatibility correction

The product-owner batch exposed a concrete compatibility defect: the post-conversion discovery path called `SingleOrDefault()` on every body paragraph containing drawings before checking whether the following paragraph was a `Photo N` caption. Unrelated paragraphs containing multiple inline drawings therefore threw `InvalidOperationException` (`Sequence contains more than one element`) even though they were not photograph candidates.

The corrected structural discovery path first requires a drawing paragraph to be immediately followed by a recognizable photograph caption. It then requires exactly one inline drawing for that candidate and reports an explicit ambiguous/invalid classification otherwise. Validation uses the same strict rule; it does not select an arbitrary drawing or weaken the one-photo/one-caption contract. Unrelated multi-drawing narrative content remains untouched.

Inspection and conversion records now include classification, processing stage, exception type, original photo count and converted photo count in the CSV log. Classifications distinguish recognized legacy, already compliant, zero-photo, unsupported historical layout, ambiguous, protected/signed and unexpected failure outcomes.

Representative documents were generated through the accepted pre-LM1.1 report-generation path and exercised through the converter. The representative batch included table-based legacy reports with narrative, signatures/logos, page breaks, portrait/landscape sections, multiline captions and a zero-photo report. Three recognized legacy reports converted successfully after the correction; a deliberately corrupt package was isolated as a failure and a non-report was skipped without aborting the batch.

## Command-line use

```powershell
SPINgen.ReportPhotoFixer.exe scan "C:\Inspection Reports" --recursive
SPINgen.ReportPhotoFixer.exe convert "C:\Inspection Reports" "C:\Corrected Reports" --recursive
SPINgen.ReportPhotoFixer.exe convert "C:\Reports\Example.docx" "C:\Corrected Reports"
```

Scan is non-destructive. Convert writes a CSV log named `conversion-log.csv` in the destination (using a timestamped name if one already exists). The log records paths, status, counts, validation status and safe reasons without report narrative or photograph data.

Launching the executable without arguments opens the minimal graphical interface. It provides source and destination path fields, native Browse dialogs, an Include subdirectories checkbox, Scan and Run buttons, an indeterminate progress indicator and current-file status. Scan and conversion run asynchronously, disable conflicting controls, validate paths before starting, and prevent window closure while processing. Completion opens a modal results dialog with discovered, converted, already-compliant, skipped and failed counts plus View Log, Open Output Folder and Close actions. CLI arguments remain available for unattended use.

## Verification

Commands run from the repository root:

```text
dotnet build tools/SPINgen.ReportPhotoFixer.Tests/SPINgen.ReportPhotoFixer.Tests.csproj -c Release --no-restore -v:minimal
tools/SPINgen.ReportPhotoFixer.Tests/bin/Release/net8.0-windows/SPINgen.ReportPhotoFixer.Tests.exe
dotnet build src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj -c Release --no-restore -v:minimal
src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.exe
```

Results:

- Standalone WPF utility and fixture runner build: PASS, 0 warnings and 0 errors.
- Standalone synthetic conversion and GUI contract suite: PASS, 29 assertions, including STA window construction, required control presence, the unrelated multiple-inline regression and actual pre-LM1.1 production-generated fixtures.
- Fixtures covered recursive batches, five-photo and three-photo legacy reports, source byte preservation, unrelated tables, captions, already compliant reports, duplicate destinations, corrupt packages, digitally signed packages, ambiguous associations, zero-photo reports, non-SPINgen documents, isolated individual failures, and actual pre-LM1.1 production-generated reports that previously failed with `Sequence contains more than one element`.
- Existing SPINgen Release smoke suite: PASS, 880 assertions, ending with `ALL SMOKE TESTS PASSED`.
- Conversion validation checks photo counts, caption order/text, embedded image hashes, positive bounded dimensions, aspect-ratio preservation, aspect locks, paragraph spacing, pagination, unrelated tables/text, header/logo hashes, signature hashes and new OpenXML validation errors.

The tests inspect generated OpenXML and package data. Microsoft Word visual pagination was not independently verified; product-owner UAT must review representative converted documents before any production reports are processed.

## UAT package

The corrected self-contained Windows x64 Release executable is published under `tmp/lm12b-uat-review/SPINgen.ReportPhotoFixer.exe`. Its SHA-256 is `A90B09772A4C81BC0FC298FC50D78E4A2AA58C9E1837D295BE6812D588C5FE93`; file length is 73,359,409 bytes; build timestamp is `2026-12-30T22:23:50.7288780Z`. The package includes representative production-path input reports, corrected output reports and a diagnostic CSV log. The representative batch converts three legacy reports, reports one intentionally corrupt package as failed and skips one non-report while continuing with the remaining documents.

Build configuration: Release, `win-x64`, self-contained, single-file executable.

Source commit: recorded as the final LM1.2b commit after publication.

### Graphical UAT checklist

1. Double-click `SPINgen.ReportPhotoFixer.exe`; confirm the window opens without a console dependency.
2. Type or paste a source directory path and a separate destination path. Use both Browse buttons and confirm they open native folder selection dialogs.
3. Toggle Include subdirectories and run Scan. Confirm the window remains responsive and the modal results dialog reports the expected counts.
4. Use View Log from the results dialog, then run conversion and use Open Output Folder.
5. Confirm source reports remain unchanged, converted reports appear only in the destination, and a corrupt or ambiguous report does not stop the batch.
6. Attempt invalid or identical paths and confirm a meaningful warning appears before processing.
7. Start a larger batch, confirm Scan/Run are disabled while processing, and close the window normally after the results dialog is dismissed.

The GUI UAT is manual in addition to the automated STA construction and engine tests. Microsoft Word visual pagination remains a product-owner review step.

Do not run the converter against production reports until technical review and product-owner UAT are complete.

## Rollback and safety

No production files were accessed or modified. To roll back the implementation before review, revert the LM1.2b commit on this maintenance branch; the LM1.2 baseline remains available at `0b24c67956c1b8aeed24a65a13484e18f9d6b728`. Converted output is separate from source input and can be discarded without affecting originals. The protected branches and prior release artifacts remain unchanged.
