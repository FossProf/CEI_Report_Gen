# SPINgen M11.3.1c.1 Issued Report Date Formatting

Implementation date: 23 December 2026  
Branch: `modernization/net10`  
Starting commit: `de1f3866f41d6688f5670b35c6e760449a25bb48`  
Status: **PASS**, with one pre-existing historical-parser limitation documented below

## Authorization and baseline

M11.3.1c was accepted as an assessment-only slice. The accepted hosted Build was [run 50581425185](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50581425185), job `156075234096`, conclusion `success`, at commit `de1f3866f41d6688f5670b35c6e760449a25bb48`.

The repository was `https://github.com/FossProf/CEI_Report_Gen.git` on `modernization/net10`. The working tree was clean and the live branch reference matched the starting commit. No prior M11.3.1c.1 implementation existed. M1 through M9 remain intact. M10 remains suspended and unchanged.

The accepted baseline remains six `net10.0-windows` projects, SDK 10.0.405 with `latestPatch`, SDK-inferred C# 14, shared nullable and implicit usings, OpenXML and Framework 3.5.1, Packaging and Drawing.Common 10.0.16, 55 prior regression sections, 1,057 prior assertions, zero compiler warnings and errors, 29 Recommended-mode CA1305 diagnostics, the M11.3.1 filename correction and the M11.3.1b Open-Meteo correction.

## Production correction

Only the `DateTime` branch of `TemplateFiller.FormatValue` changed. It now obtains `CultureInfo.GetCultureInfo("en-US")` and passes that provider to both the default `MMMM d, yyyy` operation and the existing normalized explicit format operation. `NormalizeDateFormat`, placeholder parsing, aliases, non-date formatting, report models, storage, photos, signatures, validation and error handling are unchanged. No global culture policy or configurable report culture was introduced.

The approved contract is American English with the Gregorian calendar, existing default `MMMM d, yyyy`, existing explicit formats and existing lowercase `mm` to `MM` normalization. No timezone conversion or underlying date mutation occurs.

## Corrected characterization

The prior audit's culture experiments were not reused as expected-value evidence. The new regression helper generated and reopened actual DOCX packages through the production `TemplateFiller` and shipped template. The same synthetic project and report data were used across cultures. The fixture contains `Müller SPIN Ω`, `PRJ-Ω-42`, `72.5°F`, Unicode inspector and manager names, reason, observations, results, one embedded photo and two typed signatures.

The shipped template's production inspection-date cell currently contains an explicit `yyyy-mm-dd` format. To exercise the actual TemplateFiller default branch, each default-matrix run used a disposable copy with only that placeholder changed to `{project.report.date}`. Explicit-format runs used disposable copies containing the requested existing format. Tracked templates were unchanged.

## Permanent generated-document coverage

The new `IssuedReportDateCultureChecks` helper is registered as one new smoke section after the accepted Open-Meteo section. It runs culture mutations sequentially, sets and restores both current culture values in `finally`, closes all packages before cleanup and uses isolated workspace folders.

### Default date matrix

Seven cultures × four dates generated 28 actual DOCX documents per execution:

- Cultures: en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA and `InvariantCulture`.
- Dates: 2024-02-03, 2024-02-29, 2024-11-23 and 2025-01-01.
- Every generated field contained the approved en-US Gregorian text: `February 3, 2024`, `February 29, 2024`, `November 23, 2024` or `January 1, 2025`.
- The ar-SA culture was explicitly verified to use `UmAlQuraCalendar` before correction. Corrected generated documents remained Gregorian.

### Explicit date matrix

Seven cultures × four formats generated 28 actual DOCX documents per execution:

| Format | Approved generated value for 2024-02-03 |
| --- | --- |
| `yyyy-MM-dd` | `2024-02-03` |
| `MMMM d, yyyy` | `February 3, 2024` |
| `MM/dd/yyyy` | `02/03/2024` |
| `yyyy/mm/dd` | `2024/02/03` |

All 28 documents produced the approved values under every culture and preserved literal surrounding template text. The lowercase `mm` normalization remains active. No numeric-formatting capability was added.

### Content, photo and signature preservation

Every one of the 56 documents included and verified the report number, temperature, Unicode project name, inspector identification, reason, observations, results and photo caption. Each document embedded the expected photo bytes and both typed-signature image bytes. The six baseline `Sch_UndeclaredAttribute` identities were validated across the two expected tables for the one-photo layout. No new validation identity appeared.

The helper also exercised the actual finalization workflow under ar-SA and de-DE. Both produced Gregorian final filenames beginning `2024-02-29`, reopened successfully, retained the approved ISO date in the shipped explicit template format, preserved final report status and retained the stored output filename reference and report directory.

## en-US output preservation

Representative before/after documents were generated from the same fixture and equivalent templates using the corrected implementation and disposable pre-correction checkouts. The comparison covered the default and `yyyy-MM-dd` explicit format with one photo and two signatures.

| Comparison | Parts before | Parts after | Differing uncompressed parts |
| --- | ---: | ---: | ---: |
| Default en-US | 38 | 38 | 0 |
| Explicit `yyyy-MM-dd` en-US | 38 | 38 | 0 |

The comparison included document XML, relationships, embedded media and all other uncompressed package parts. No substantive difference occurred. No ZIP timestamp or other volatile metadata had to be excluded in these comparisons.

## Historical parser compatibility

Actual generated documents were passed to `HistoricalDocumentParser`. Default English dates, explicit ISO dates and the existing supported `MM/dd/yyyy` numeric dates parsed to the original inspection date and report number under every culture. Corrected ar-SA and de-DE finalized documents also parsed successfully.

The existing `yyyy/mm/dd` format remains unsupported by the historical parser. The regression records this as an existing limitation rather than broadening importer behavior. No historical importer source changed and no ambiguous date was reinterpreted.

## Independent negative controls

Both controls ran in disposable checkouts and exited 1 for the intended generated-DOCX assertion:

- Control A restored only the original default `date.ToString("MMMM d, yyyy")` call while retaining the corrected explicit call. Under de-DE, the 2024-02-03 default document contained `Februar 3, 2024` instead of `February 3, 2024`. The date-field assertion failed.
- Control B restored only the original explicit `date.ToString(NormalizeDateFormat(format))` call while retaining the corrected default call. Under de-DE, the `MMMM d, yyyy` document contained `Februar 3, 2024` instead of `February 3, 2024`. The date-field assertion failed.

The corrected implementation was restored in the primary worktree and the permanent suite passed afterward. No negative-control changes remain.

## Analyzer and local verification

The isolated Recommended-mode analyzer experiment produced 27 unique CA1305 diagnostics, down from the accepted 29. Both TemplateFiller date diagnostics were eliminated. No suppression, analyzer setting or shared compiler change was added.

The accepted sequence passed:

- Dependency security: complete normal and win-x64 coverage for all six projects, no blocking vulnerabilities.
- Normal solution restore: passed and up to date.
- Debug solution build: 0 warnings, 0 errors.
- Debug smoke: 56 sections, 1,971 assertions, all passed.
- Release solution build: 0 warnings, 0 errors.
- Release smoke run 1: 56 sections, 1,971 assertions, all passed.
- Release smoke run 2: 56 sections, 1,971 assertions, all passed.
- `UpdateTemplateTags` Release build: 0 warnings, 0 errors. The utility was not executed.

The new section adds 914 assertions to the accepted 1,057-assertion baseline. The final permanent baseline is 56 sections and 1,971 assertions.

## Dependency, template and release-artifact preservation

Dependency declarations, resolved graphs, shared compiler configuration and tracked report templates were unchanged. The 476 existing release files were verified by case-sensitive relative path, byte length and SHA-256: `files=476`, `mismatches=0`.

No installer generation, release packaging, publish script, installation, deployment, production-data access, user-settings access, RecentProjectStore access, main-branch change, baseline-tag change or Release Build dispatch occurred.

## Authorized tracked file inventory

Only these four files changed:

1. `src/CEI.ReportGenerator.Core/Services/TemplateFiller.cs`
2. `src/CEI.ReportGenerator.SmokeTests/Program.cs`
3. `src/CEI.ReportGenerator.SmokeTests/IssuedReportDateCultureChecks.cs`
4. `docs/Technical-Modernization-M11.3.1c.1-Implementation.md`

## Synthetic UAT procedure

UAT is pending product-owner execution. Using an isolated synthetic project, the owner should:

1. Launch SPINgen.
2. Create or open the isolated synthetic project.
3. Create a draft report with a known inspection date.
4. Generate and inspect the Word preview.
5. Verify the date is American English and Gregorian.
6. Finalize the synthetic report.
7. Verify the Gregorian final filename.
8. Reopen the Word report and verify the date and other content.
9. Reopen the stored synthetic report in SPINgen.
10. Shut down the application cleanly.

No machine-wide regional setting change or production record is required.

## Rollback and limitations

Rollback is one atomic revert of the production correction, Program registration, dedicated helper and this document. No persisted-data migration is required. The `yyyy/mm/dd` historical parser limitation remains intentionally unchanged. The automated finalization coverage uses isolated project storage and production APIs, not the interactive WPF UI. Interactive UAT remains pending.
