# LM1.2 — Standalone Historical Report Photograph Conversion Utility

## Scope and branch isolation

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `tools/legacy-report-photo-converter`
- Starting commit: `601ee1b876279ca3b9267127cc037c60aca7f02e` (accepted LM1.1)
- Implementation commit: `b0b9fd15aa018d012123e6517bbeaa9b8e522779`.
- Protected branches and the LM1.1 maintenance branch were not modified.

LM1.2 adds a standalone, one-time conversion utility. It does not add an SPINgen application feature, change report generation, modify templates or schemas, or require the SPINgen application, original templates, original photograph files, Word, network access or administrative privileges.

## Utility behavior

`tools/SPINgen.ReportPhotoFixer/` is a .NET 8 console application using the existing OpenXML 3.0.2 dependency. It identifies legacy photograph tables by the combination of embedded body photographs and associated `Photo N` caption paragraphs. It does not classify a table from borders, filenames or image IDs alone. Tables with ambiguous associations are skipped as a whole.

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

## Verification

Commands run from the repository root:

```text
dotnet build tools/SPINgen.ReportPhotoFixer.Tests/SPINgen.ReportPhotoFixer.Tests.csproj -c Release --no-restore -v:minimal
tools/SPINgen.ReportPhotoFixer.Tests/bin/Release/net8.0/SPINgen.ReportPhotoFixer.Tests.exe
dotnet build src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj -c Release --no-restore -v:minimal
src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.exe
```

Results:

- Standalone utility and fixture runner build: PASS, 0 warnings and 0 errors.
- Standalone synthetic conversion suite: PASS, 24 assertions.
- Fixtures covered recursive batches, five-photo and three-photo legacy reports, source byte preservation, unrelated tables, captions, already compliant reports, duplicate destinations, corrupt packages, digitally signed packages, ambiguous associations, zero-photo reports, non-SPINgen documents and isolated individual failures.
- Existing SPINgen Release smoke suite: PASS, 874 assertions, ending with `ALL SMOKE TESTS PASSED`.
- Conversion validation checks photo counts, caption order/text, embedded image hashes, positive bounded dimensions, aspect-ratio preservation, aspect locks, paragraph spacing, pagination, unrelated tables/text, header/logo hashes, signature hashes and new OpenXML validation errors.

The tests inspect generated OpenXML and package data. Microsoft Word visual pagination was not independently verified; product-owner UAT must review representative converted documents before any production reports are processed.

## UAT package

The self-contained Windows x64 Release executable is published under `tmp/lm12-uat-review/SPINgen.ReportPhotoFixer.exe`. Its SHA-256 is `1913F18CBD6AE924A6ED5B02F7F63B3FE4A136D2B8533126ECD31AB2B4303837`; file length is 36,897,836 bytes; build timestamp is `2026-12-30T21:18:24.2345898Z`. That directory also contains synthetic input reports, converted comparison reports and sample CSV logs. The UAT package was tested directly in both `scan` and `convert` modes. The sample batch converted two reports and reported one intentionally corrupt document as failed while continuing with the remaining documents.

Build configuration: Release, `win-x64`, self-contained, single-file executable.

Source commit: `b0b9fd15aa018d012123e6517bbeaa9b8e522779`.

Do not run the converter against production reports until technical review and product-owner UAT are complete.

## Rollback and safety

No production files were accessed or modified. To roll back the implementation before review, remove or revert the LM1.2 commits on this maintenance branch; the accepted LM1.1 commit remains available at `601ee1b876279ca3b9267127cc037c60aca7f02e`. Converted output is separate from source input and can be discarded without affecting originals.
