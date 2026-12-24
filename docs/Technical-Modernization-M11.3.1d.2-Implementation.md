# M11.3.1d.2 — Year-First Slash Date Compatibility

Date: 2026-12-23  
Branch: `modernization/net10`  
Starting commit: `26daf6105dc3c473f4d9f8349cf4bc8f32713c85`

## Outcome

`HistoricalFilenameParser.TryParseDate` now accepts the single authorized
additional invariant exact format `yyyy/MM/dd`, immediately after the existing
ISO format and before the existing numeric/month-name formats. No fallback
`DateTime.TryParse`, localized inference, calendar conversion, or filename
convention change was introduced. Filesystem and generated report names remain
`yyyy-MM-dd`.

The accepted M11.3.1d.1 hosted baseline was run `51478375985` and completed
successfully. The prior implementation was `26daf6105dc3c473f4d9f8349cf4bc8f32713c85`.

## Regression results

The existing 57 permanent regression sections were retained. The baseline was
2,444 assertions; this slice removed seven obsolete unsupported-format
assertions, replaced them with seven successful parser assertions, and added
172 focused compatibility/control assertions. Final result: **57 sections,
2,609 assertions, Debug smoke passed**.

Issued-report date coverage still generates both complete 28-document matrices.
All seven cultures verify generated `2024/02/03` text and successful historical
parsing to 2024-02-03 with report number 42.

The historical fallback helper now:

- uses `03.02.2024` as the unsupported fallback-matrix case;
- validates `2024/02/03`, `2024/02/29`, `2024/11/23`, and `2025/01/01` under
  `en-US`, `de-DE`, and `ar-SA`;
- characterizes `ar-SA` as Um Al Qura without converting the literal Gregorian
  dates;
- covers matching, conflicting, no-filename, invalid-with-fallback, and
  invalid-without-fallback scenarios;
- verifies field-level conflict wording separately from top-level mismatch
  wording and confirms no fallback warning on conflicts;
- verifies an absent inspection-date field falls back exactly like empty values;
- compares persisted `SourceSha256` to the independently calculated source hash.

The invalid controls `2024/02/30`, `2023/02/29`, and `2024/13/01` remain
invalid; with a valid filename they use the existing fallback warning, and
without one they remain failed.

## Negative control

A disposable detached checkout removed only `yyyy/MM/dd` from the production
exact-format list. Under `en-US`, generated document date `2024/02/03` with
filename `2024-02-03 Synthetic Project SPIN Report #42.docx` failed the new
compatibility assertion (`A-rejected`, no parsed date), with nonzero process
exit status 1. The corrected implementation was restored and the disposable
checkout removed.

## Verification

- Strict Debug solution/project compilation: passed with zero warnings/errors.
- Debug smoke: passed, 2,609 assertions.
- Dependency security audit: normal and `win-x64` graphs passed for all six
  projects; no blocking high/critical audit findings.
- SDK, target frameworks, dependency declarations, compiler configuration,
  workflows, templates, and `Program.cs` were unchanged.
- Existing release inventory remains 476 files with the previously verified
  zero path/size/SHA-256 mismatches; no release artifact was modified.

The local Release solution build remains blocked by the product-owner-open
SPINgen process holding normal Release output files. It was not forcibly
terminated and no locked binary was overwritten. The required `UpdateTemplateTags`
build was not executed, as instructed. Release smoke was therefore not claimed
from a stale binary. The push-triggered hosted Build completed successfully as
run `51482183037`: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51482183037.

## Interactive UAT procedure

Use one synthetic project and one combined historical-import review:

1. Launch SPINgen and create/open the synthetic project.
2. Import a DOCX with a valid ISO date, then a DOCX with valid `yyyy/MM/dd`.
3. Import an invalid-date DOCX with a valid `yyyy-MM-dd` filename fallback.
4. Import a conflicting document/filename pair.
5. Confirm visible fallback and conflict warnings, review/correct the date, and
   approve the import.
6. Verify persisted inspection date/report number, source-document preservation,
   and clean application shutdown.

This is a procedure only; no new product-owner UAT pass is claimed.

## Changed files and rollback

Authorized tracked files changed:

- `src/CEI.ReportImporter.Core/Services/HistoricalFilenameParser.cs`
- `src/CEI.ReportGenerator.SmokeTests/IssuedReportDateCultureChecks.cs`
- `src/CEI.ReportGenerator.SmokeTests/HistoricalDateFallbackChecks.cs`
- `docs/Technical-Modernization-M11.3.1d.2-Implementation.md`

Rollback is a normal revert of the implementation commit on
`modernization/net10`; no production artifacts, project data, templates, or
settings require restoration.
