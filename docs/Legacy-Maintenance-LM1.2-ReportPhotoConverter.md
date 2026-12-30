# LM1.2 — Standalone Historical Report Photograph Conversion Utility

## Scope and branch isolation

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `tools/legacy-report-photo-converter`
- Starting commit: `601ee1b876279ca3b9267127cc037c60aca7f02e` (accepted LM1.1)
- Implementation commit: `4be86034cbfee6be516915605dc0d96b3bd18878`.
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
- Standalone synthetic conversion and GUI contract suite: PASS, 25 assertions, including STA window construction and required control presence.
- Fixtures covered recursive batches, five-photo and three-photo legacy reports, source byte preservation, unrelated tables, captions, already compliant reports, duplicate destinations, corrupt packages, digitally signed packages, ambiguous associations, zero-photo reports, non-SPINgen documents and isolated individual failures.
- Existing SPINgen Release smoke suite: PASS, 874 assertions, ending with `ALL SMOKE TESTS PASSED`.
- Conversion validation checks photo counts, caption order/text, embedded image hashes, positive bounded dimensions, aspect-ratio preservation, aspect locks, paragraph spacing, pagination, unrelated tables/text, header/logo hashes, signature hashes and new OpenXML validation errors.

The tests inspect generated OpenXML and package data. Microsoft Word visual pagination was not independently verified; product-owner UAT must review representative converted documents before any production reports are processed.

## UAT package

The self-contained Windows x64 Release executable is published under `tmp/lm12-uat-review/SPINgen.ReportPhotoFixer.exe`. Its SHA-256 is `C47E0AD33657DAD4038E60FD91E766BD1310C64058DB7F9E0A2377C5B34CCC03`; file length is 73,358,363 bytes; build timestamp is `2026-12-30T21:48:09.8451110Z`. This publish includes the `[STAThread]` startup correction for WPF. That directory also contains synthetic input reports, converted comparison reports and sample CSV logs. The UAT package was tested directly in both `scan` and `convert` modes. The sample batch converted two reports and reported one intentionally corrupt document as failed while continuing with the remaining documents.

Build configuration: Release, `win-x64`, self-contained, single-file executable.

Source commit: `4be86034cbfee6be516915605dc0d96b3bd18878`.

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

No production files were accessed or modified. To roll back the implementation before review, remove or revert the LM1.2 commits on this maintenance branch; the accepted LM1.1 commit remains available at `601ee1b876279ca3b9267127cc037c60aca7f02e`. Converted output is separate from source input and can be discarded without affecting originals.
