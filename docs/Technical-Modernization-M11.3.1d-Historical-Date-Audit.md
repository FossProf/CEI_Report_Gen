# M11.3.1d — Historical Date Parsing Assessment

## Assessment result

**PARTIAL — assessment complete, no production correction authorized.** The accepted baseline passed. The assessment found one confirmed safety defect family: malformed or missing document dates can be silently replaced by a valid filename date and returned as `Parsed`. Remediation is intentionally not implemented in this slice.

- Assessment date: 2026-12-23
- Repository: `https://github.com/FossProf/CEI_Report_Gen.git`
- Branch: `modernization/net10`
- Starting commit: `5b52fe109f16321b7c6a5ad191beef934e3ceb98`
- M11.3.1c.1 hosted Build: run `51450637328`, successful — `https://github.com/FossProf/CEI_Report_Gen/actions/runs/51450637328`
- M11.3.1c.2 hosted Build: run `51457658308`, successful — `https://github.com/FossProf/CEI_Report_Gen/actions/runs/51457658308`
- Only authorized tracked file created: this document.

## Accepted baseline

The repository retained six `net10.0-windows` projects, SDK `10.0.405` with `latestPatch`, SDK-inferred C# 14, shared nullable/implicit-using configuration, OpenXML 3.5.1, Packaging and Drawing.Common 10.0.16, the existing dependency-security configuration, workflows, and the accepted culture/date corrections. `IssuedReportDateCultureChecks.cs`, tracked templates, dependency declarations, compiler configuration, and production source were unchanged.

Local verification completed before this record:

- Dependency/security script: passed for all six projects in both normal and `win-x64` audit modes.
- Normal restore: passed.
- Strict Debug solution build: passed with zero warnings/errors.
- Debug smoke: passed, 56 permanent sections and 2,207 permanent assertions.
- Strict Release solution build: passed with zero warnings/errors.
- Release smoke: passed, 56 permanent sections and 2,207 permanent assertions.
- The explicitly prohibited `UpdateTemplateTags` execution was not performed.
- 476 existing release files were checked by case-sensitive relative path, byte length, and SHA-256: 476 checked, 0 mismatches.

## Historical import architecture

The production path is:

1. `HistoricalReportScanner.Scan` (`src/CEI.ReportImporter.Core/Services/HistoricalReportScanner.cs`) discovers `.docx` files and invokes `IHistoricalReportParser` sequentially.
2. `HistoricalDocumentParser.Parse`/`ParseCore` (`HistoricalDocumentParser.cs:44-60`) parses the filename first, opens the DOCX, extracts table and section values, and finds report-number headings using a culture-invariant regular expression (`:38`, `:65-96`).
3. The inspection-date table value is passed to `ParseDateValue` (`:99-115`, `:374-390`), which strips text after a semicolon and delegates to `HistoricalFilenameParser.TryParseDate`.
4. `HistoricalFilenameParser` (`HistoricalFilenameParser.cs:8-14, 16-71`) recognizes only a leading Gregorian `yyyy-MM-dd` filename prefix and report numbers matching `Report #n`; date parsing uses invariant `TryParseExact` in this fixed order: `yyyy-MM-dd`, `M/d/yyyy`, `MM/dd/yyyy`, `MMMM d, yyyy`, `MMM d, yyyy`.
5. `BuildDateExtraction` (`HistoricalDocumentParser.cs:454-516`) prefers a valid document date, records both candidates when available, marks a conflict low confidence, and otherwise falls back to the filename with extraction warning `Inspection date was inferred from the filename.`
6. The resolved date and number are required at `:137-146`; otherwise the result is `Failed`. Status is `Parsed` when the top-level warning list is empty and `ParsedWithWarnings` otherwise (`:186-203`).
7. `HistoricalReviewItem` and `HistoricalReviewValidator` expose the extracted values, provenance, candidates, warnings, and editable working request. `MainWindow.xaml.cs:216-230, 417-503` displays the fields and lets the operator edit the report number/date and other fields before marking Ready.
8. `HistoricalImportCommitEngine.ImportSelected` evaluates the edited request and calls `HistoricalReportImportService.Import`. The import service writes isolated report JSON and import metadata containing the source filename, source path, SHA-256, parser profile, and warnings; the source DOCX is not rewritten.

No production code uses `DateTime.Parse`, `DateTime.TryParse`, `DateTime.ParseExact`, or `DateTime.TryParseExact` for historical dates outside the invariant `TryParseExact` call identified above. The parser does not use `CurrentCulture`, `CurrentUICulture`, or a culture-dependent calendar for date extraction. UI display properties in the importer have separate culture-sensitive formatting diagnostics but are outside this assessment's parsing path.

## Disposable synthetic DOCX harness

A temporary harness used the actual `ProjectStore`, `TemplateFiller`, `HistoricalDocumentParser`, `HistoricalReportImportService`, and OpenXML APIs. It derived isolated documents from the shipped template, changed only the inspection-date cell and/or filename, and used stable synthetic metadata (report 42, project `Müller SPIN Ω`, typed names, and synthetic media). It ran 43 scenarios under each of en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA, and invariant culture: **301 actual DOCX documents**. The temporary harness, documents, and workspaces were removed after execution.

The ar-SA culture reported `UmAlQuraCalendar`; all other requested cultures reported `GregorianCalendar`.

### Unambiguous and localized formats

The invariant parser accepted the ISO forms, English long forms, `M/d/yyyy` and `MM/dd/yyyy` forms when valid, and the supported abbreviated/long English forms. `29/02/2024`, `23/11/2024`, dot-separated `03.02.2024`/`29.02.2024`, and French `03 février 2024` were not in the supported exact-format list. With a valid filename, these unsupported document values fell through to the filename date; without a valid filename they fail the minimum identity gate. Results did not change across execution cultures.

### Ambiguous numeric inputs

The parser's explicit invariant `MM/dd/yyyy` contract produced these document dates in every culture:

| Input | Observed date | Status with a conflicting filename | Classification |
|---|---:|---|---|
| `02/03/2024` | 2024-02-03 | Parsed when filename matched | Supported American numeric contract |
| `03/02/2024` | 2024-03-02 | Parsed With Warnings | Potentially ambiguous to an external producer |
| `04/05/2024` | 2024-04-05 | Parsed With Warnings | Potentially ambiguous to an external producer |
| `05/04/2024` | 2024-05-04 | Parsed With Warnings | Potentially ambiguous to an external producer |

There was no culture-dependent reinterpretation and no automatic user confirmation. A document/filename conflict is surfaced as a warning and low date confidence, but the document date remains the selected value. Because no originating convention was supplied, these are **POTENTIAL DEFECT / compatibility risks**, not confirmed wrong-date defects.

### Invalid and missing inputs

The inputs `2024-02-30`, `2023-02-29`, `2024-13-01`, `2024-00-10`, `2024-01-00`, `2024-2-3`, `Not a date`, empty, and whitespace-only were all invalid or missing document values. With the valid synthetic filename `2024-02-03 … Report #42.docx`, every case returned `Parsed`, selected `2024-02-03` from `Filename`, and emitted no top-level warning. This is a **CONFIRMED DEFECT family** because the field-level fallback warning is not copied into the result's top-level warnings, so the review status presents a silent substitution of an unrelated date. The evidence is actual DOCX parsing, not a standalone `DateTime` experiment.

No current-date or default-date substitution was observed. When both document and filename dates were absent, the parser returned `Failed` with the minimum-identity message.

### Filename/document precedence

Observed precedence is:

- Valid document + matching filename: document and filename candidates, high confidence, `Parsed`.
- Valid document + conflicting filename: document date wins, low confidence, `ParsedWithWarnings`, explicit mismatch warning.
- Missing/invalid document + valid filename: filename wins, medium field confidence, but the extraction warning is not promoted to the parse result (the confirmed defect above).
- Valid document + invalid filename: document wins, with filename warning.
- Missing both: `Failed`.
- Multiple date-like strings: only the leading `yyyy-MM-dd` filename prefix is considered; other date-like strings are ignored.
- Number-like report filename (`#20240203`): report number is taken from the filename, document number 42 wins, and a mismatch warning is produced.

The established filename convention is therefore deterministic only for a leading Gregorian `yyyy-MM-dd` prefix. No configurable filename template or calendar inference exists.

### Non-Gregorian values

`1445-07-22` and `07/22/1445` were accepted as Gregorian `DateTime` values (year 1445) and produced a document/filename mismatch warning. `Rajab 22, 1445` was unsupported and fell back to the filename in this harness. The active ar-SA Um Al Qura calendar did not affect parsing because the parser uses invariant exact formats. Automatic Islamic-calendar inference or conversion is not present. This is an **UNSUPPORTED FORMAT / compatibility risk**, not evidence that the parser should infer a calendar.

### Existing `yyyy/mm/dd` limitation

The M11.3.1c.1/c.2 generated-document comparison remains the authoritative evidence: the date cell using `yyyy/mm/dd` is not in the parser's exact-format list. When the generated output has no date-bearing filename, the document date is null and the parser returns `Failed` with the minimum identity error plus filename diagnostics. This is a date-extraction/unsupported-format limitation, not proof of a general DOCX or metadata failure. With a valid filename, the same unsupported document field can be silently replaced by the filename date, which is covered by the confirmed fallback defect. Future coverage should keep this format as an explicit unsupported-input case rather than requiring incorrect acceptance.

## Review and persistence

The importer review exposes the extracted date, confidence, source, candidates, warnings, and an editable `DatePicker`; the operator can open the source document, edit the date, mark an item Ready, exclude it, or leave it needing review. The UI does not display a separate blocking state for an ambiguous numeric convention; it relies on confidence/warnings and operator judgment.

An isolated synthetic import using the production APIs returned `Imported`, persisted report 42 with date `2024-02-03`, wrote import metadata, and preserved the source DOCX SHA-256 byte-for-byte. No production data or historical archive was accessed.

## Findings and classification

1. **CONFIRMED DEFECT — silent filename fallback warning loss.** Source: `HistoricalDocumentParser.BuildDateExtraction` (`:500-507`) and result warning construction (`:56`, `:186-203`). Invalid/missing document date plus valid filename produced `Parsed`, date source `Filename`, no top-level warning. Proposed correction: promote field-extraction warnings into the result warning list and require review for fallback; add permanent DOCX scenarios for invalid, missing, and conflicting dates.
2. **POTENTIAL DEFECT — ambiguous numeric input.** The invariant American contract is deterministic, but external historical documents lacking a documented convention can be silently interpreted as one ordering. Product approval is required before changing the contract; add review warnings rather than culture-based inference.
3. **UNSUPPORTED FORMAT — `yyyy/mm/dd`, localized non-English month names, dot-separated day-first forms, and non-Gregorian month names.** Rejection or fallback is intentional current behavior, not a confirmed defect.
4. **INTENTIONAL BEHAVIOR — document date wins a conflict but confidence is lowered and a mismatch warning is emitted.**
5. **MAINTAINABILITY FINDING — parser format contract is centralized in `HistoricalFilenameParser.TryParseDate`, but the fallback warning is not propagated.**

Confirmed defect count: **1 family**. Potential defect count: **1 family**. No other confirmed defects were established.

## Proposed future contract (not implemented)

Product-owner approval is required for deterministic supported Gregorian formats, explicit ordering for American formats, warnings/blocking review for ambiguous or fallback dates, documented filename precedence, preservation of source bytes, and explicit rejection of unsupported/non-Gregorian formats. Automatic calendar inference and automatic issued-report modification should remain prohibited.

The smallest next slice is **M11.3.1d.1: deterministic historical parsing and fallback-warning correction**, followed by permanent DOCX coverage. Ambiguity warnings and filename-precedence policy should be separate only if product review requires behavior beyond that correction. No M11.3.1d.x implementation was started.

## Protection and limitations

No production source, permanent regression source, templates, dependencies, workflows, project data, settings, historical archives, installers, or issued reports were modified. `main` and the baseline tag were not changed. The temporary assessment harness and generated documents were deleted. The assessment does not establish compatibility with every historical document layout; it covers the actual supported template shape and the listed synthetic variations.

Rollback is deleting this assessment commit from the branch via `git revert <commit>`; no production rollback is required because no production code changed.
