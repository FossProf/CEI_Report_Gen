# SPINgen M11.3.1 Culture-Sensitive Formatting Assessment

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `b5c56205a8542aae1ac14169fc7104ea965911f7`

## Status and accepted baseline

This is an assessment-only slice. No production source, templates, shared compiler configuration, analyzer configuration, dependencies, installer files or regression tests changed. The M11.2 hosted Build succeeded at [run 50554080032](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50554080032) for the starting commit. The accepted baseline remains six `net10.0-windows` projects, SDK 10.0.405 with latest-patch roll-forward, C# 14, shared nullable and implicit usings, the accepted M9 security policy, OpenXML 3.5.1, Packaging and Drawing.Common 10.0.16, and the existing suspended M10 installer state.

## CA1305 reproduction

The Recommended analyzer experiment ran in a disposable checkout with command-scoped `-p:AnalysisMode=Recommended`. It produced 66 raw warning lines because solution and project-reference logging repeats each warning. Sorting the complete diagnostic text produced 33 unique diagnostics with the expected distribution.

| Project | Unique diagnostics |
| --- | ---: |
| CEI.ReportGenerator.App | 15 |
| CEI.ReportGenerator.Core | 11 |
| CEI.ReportImporter.App | 3 |
| CEI.ReportImporter.Core | 4 |
| **Total** | **33** |

Every diagnostic had the standard CA1305 message that the operation may vary with current locale and should receive an `IFormatProvider`. The inventory below records the operation, member, input and consumer. Entries on one source line are separate analyzer diagnostics when the line contains separate formatting calls.

## Complete diagnostic inventory and disposition

| # | Project and source | Member and operation | Input and consumer | Classification and disposition |
|---:|---|---|---|---|
| 1 | Generator.Core `ProjectLayout.cs:73` | `BuildFinalReportFileNameInfo`, `DateTime.Today.ToString("yyyy-MM-dd")` | `DateTime`, final report filename fallback | **CONFIRMED DEFECT**. Filename date contract is Gregorian and machine-independent. `ar-SA` produced a Hijri date. Remediate with an explicit Gregorian invariant format and regression coverage. |
| 2 | Generator.Core `ProjectLayout.cs:73` | `BuildFinalReportFileNameInfo`, `report.Date.ToString("yyyy-MM-dd")` | `DateTime`, final report filename | **CONFIRMED DEFECT**. Same storage compatibility risk as #1. |
| 3 | Generator.Core `ProjectLayout.cs:75` | `BuildFinalReportFileNameInfo`, `report.Number.ToString()` | `int`, final report filename | **MAINTAINABILITY**. Tested cultures emitted ASCII digits and no path divergence. An explicit invariant contract would clarify the filename rule. |
| 4 | Generator.Core `ProjectLayout.cs:84` | `FormatReportNumber`, `reportNumber.ToString()` | `int`, UI labels and search text | **INTENTIONAL BEHAVIOR**. This is user-facing report-number presentation. No culture difference was measured for tested cultures. |
| 5 | Generator.Core `ProjectLayout.cs:87` | `FormatStorageReportNumber`, `reportNumber.ToString("D4")` | `int`, report directory name | **NOT ACTIONABLE**. The storage directory contract is four ASCII digits in all tested cultures and changing it offers no demonstrated benefit. |
| 6 | Generator.Core `Services/Validation.cs:60` | `ValidateReportForGeneration`, `report.Date.ToString("d")` | `DateTime`, validation error text | **INTENTIONAL BEHAVIOR**. This is a localized validation message, not persisted data. |
| 7 | Generator.Core `Services/ReportSearchService.cs:80` | `BuildSearchableText`, `report.Number.ToString()` | `int`, in-memory search index | **MAINTAINABILITY**. Search text is ephemeral. Explicit invariant digits would make matching stable without changing stored records. |
| 8 | Generator.Core `Services/ReportSearchService.cs:86` | `BuildSearchableText`, `report.Date.ToString("yyyy-MM-dd")` | `DateTime`, in-memory search index | **MAINTAINABILITY**. ISO-like search text should be stable, but no persisted lookup failure was measured. |
| 9 | Generator.Core `Services/ReportSearchService.cs:87` | `BuildSearchableText`, `report.Date.ToString("MMMM d, yyyy")` | `DateTime`, in-memory search index | **INTENTIONAL BEHAVIOR**. Localized month names can support the local UI search experience. |
| 10 | Generator.Core `Services/TemplateFiller.cs:347` | `FormatValue`, `date.ToString("MMMM d, yyyy")` | `DateTime`, generated Word report date | **POTENTIAL DEFECT**. Issued reports may require a stable English convention. No approved cross-culture report presentation contract exists, so remediation requires product-owner confirmation and document fixtures. |
| 11 | Generator.Core `Services/TemplateFiller.cs:350` | `FormatValue`, `date.ToString(NormalizeDateFormat(format))` | `DateTime`, generated Word report field | **POTENTIAL DEFECT**. Template-selected date formats can change under culture. Preserve current template behavior until the report contract is approved. |
| 12 | Generator.App `Views/ApplicationSettingsWindow.xaml.cs:11` | `_hourOptions`, `DateTime.Today.AddHours(hour).ToString("h:00 tt")` | `DateTime`, settings UI hour label | **INTENTIONAL BEHAVIOR**. Local time presentation is appropriate. |
| 13 | Generator.App `Views/ApplicationSettingsWindow.xaml.cs:28` | `PopulateForm`, `RecentProjectLimit.ToString()` | `int`, settings UI | **INTENTIONAL BEHAVIOR**. UI-only value with no storage effect. |
| 14 | Generator.App `ReportMatchSnippetBuilder.cs:62` | `EnumerateCandidates`, `report.Date.ToString("yyyy-MM-dd")` | `DateTime`, search-result snippet | **MAINTAINABILITY**. Stable ISO text would clarify search behavior, but no defect was measured. |
| 15 | Generator.App `ReportMatchSnippetBuilder.cs:62` | `EnumerateCandidates`, `report.Date.ToString("MMMM d, yyyy")` | `DateTime`, search-result snippet | **INTENTIONAL BEHAVIOR**. Localized presentation is useful in the UI. |
| 16 | Generator.App `ReportMatchSnippetBuilder.cs:68` | `BuildReportNumberText`, `reportNumber.ToString()` | `int`, search-result snippet | **INTENTIONAL BEHAVIOR**. UI-only report number. |
| 17 | Generator.App `Views/ReportEditorWindow.xaml.cs:39` | constructor, `report.Number.ToString()` | `int`, report editor UI | **INTENTIONAL BEHAVIOR**. UI-only value. |
| 18 | Generator.App `Views/ReportEditorWindow.xaml.cs:502` | `WriteErrorLog`, `DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")` | `DateTime`, diagnostic log | **NOT ACTIONABLE**. Logs are diagnostics and are not used as identifiers or persisted project references. |
| 19 | Generator.App `ViewModels/TemperatureAssistanceSession.cs:198` | `RefreshAsync`, rounded temperature `.ToString()` | `int`, temperature UI field | **INTENTIONAL BEHAVIOR**. Local numeric presentation is appropriate. |
| 20 | Generator.App `Services/OpenMeteoProjectTemperatureService.cs:83` | `GetHistoricalDaytimeAverageAsync`, `date.ToString("yyyy-MM-dd")` | `DateTime`, external API query parameter | **CONFIRMED DEFECT**. Under `ar-SA`, the API date became a Hijri date. Remediate with an explicit Gregorian invariant query format and regression coverage. |
| 21 | Generator.App `Services/OpenMeteoProjectTemperatureService.cs:102` | `GetHistoricalDaytimeAverageAsync`, `DateTime.Parse(entry.timeText)` | `string`, external API response parsing | **CONFIRMED DEFECT**. Parsing the ISO response failed under `ar-SA`. Use an explicit ISO parsing contract in a separately authorized correction. |
| 22 | Generator.App `Views/ProjectWindow.xaml.cs:352` | `RefreshReportCounts`, `TotalReports.ToString()` | `int`, dashboard UI | **INTENTIONAL BEHAVIOR**. UI-only count. |
| 23 | Generator.App `Views/ProjectWindow.xaml.cs:353` | `RefreshReportCounts`, `FinalReports.ToString()` | `int`, dashboard UI | **INTENTIONAL BEHAVIOR**. UI-only count. |
| 24 | Generator.App `Views/ProjectWindow.xaml.cs:354` | `RefreshReportCounts`, `DraftReports.ToString()` | `int`, dashboard UI | **INTENTIONAL BEHAVIOR**. UI-only count. |
| 25 | Generator.App `Views/ProjectWindow.xaml.cs:780` | `DeleteSelectedReport`, `item.Report.Number.ToString()` | `int`, confirmation message | **INTENTIONAL BEHAVIOR**. UI-only report number. |
| 26 | Generator.App `Views/ProjectWindow.xaml.cs:1042` | `ReportListItem.DateText`, `Report.Date.ToString("MMMM d, yyyy")` | `DateTime`, report list UI | **INTENTIONAL BEHAVIOR**. Localized presentation is appropriate. |
| 27 | Importer.Core `Models/HistoricalReviewItem.cs:115` | `DisplayReportNumber`, `WorkingRequest.Number.ToString()` | `int`, importer review UI | **INTENTIONAL BEHAVIOR**. Display-only value. |
| 28 | Importer.Core `Models/HistoricalReviewItem.cs:120` | `DisplayDate`, `WorkingRequest.Date.ToString("yyyy-MM-dd")` | `DateTime`, importer review UI | **MAINTAINABILITY**. A stable review date is desirable, but source and persisted values are unaffected. |
| 29 | Importer.Core `Models/HistoricalReportParseResult.cs:42` | `ReportNumberText`, `ReportNumber?.ToString()` | `int`, parse review UI | **INTENTIONAL BEHAVIOR**. Display-only value. |
| 30 | Importer.Core `Models/HistoricalReportParseResult.cs:44` | `DateText`, `Date?.ToString("yyyy-MM-dd")` | `DateTime`, parse review UI | **MAINTAINABILITY**. Stable display would improve clarity, with no demonstrated import defect. |
| 31 | Importer.App `MainWindow.xaml.cs:417` | `LoadSelectedReviewItem`, `WorkingRequest.Number.ToString()` | `int`, editable review UI | **INTENTIONAL BEHAVIOR**. Display-only value. |
| 32 | Importer.App `MainWindow.xaml.cs:652` | `FormatNullableInt`, `value?.ToString()` | `int?`, review UI | **INTENTIONAL BEHAVIOR**. Display-only value. |
| 33 | Importer.App `MainWindow.xaml.cs:655` | `FormatNullableDate`, `value?.ToString("yyyy-MM-dd")` | `DateTime?`, review UI | **MAINTAINABILITY**. Stable display would improve clarity, with no demonstrated persisted-data impact. |

## Culture characterization

The disposable harness set both `CurrentCulture` and `CurrentUICulture` for each case and restored them in `finally`. It used fixed date `2024-02-03`, report number `12`, project name `Müller SPIN Ω`, and the `ProjectLayout` public APIs. Measured filename results were identical for en-US, en-GB, de-DE, fr-FR and tr-TR, and used `2024-02-03`. `ar-SA` produced `1445-07-22 Müller SPIN Ω SPIN Report #12.docx` because the culture's default calendar is Um Al Qura. Invariant culture produced the expected Gregorian `2024-02-03` filename. Storage directory `0012` remained unchanged across these cultures.

The same harness measured `DateTime.Parse` with `02/03/2024`, `13/02/2024`, `02/29/2024` and `2024-02-03`. en-US interpreted the ambiguous value as February 3, while en-GB, de-DE, fr-FR and tr-TR interpreted it as March 2. The day-first cultures rejected the US leap-date spelling. ISO input parsed consistently in those Gregorian cultures but failed under ar-SA. This demonstrates why ambiguous historical input must not be silently reinterpreted.

The harness did not change machine regional settings, access production data or use the real RecentProjectStore path. Full multi-culture DOCX generation was not performed because the authorized slice prohibits production logic and template changes. The existing smoke suite remains the authoritative generated-document verification. The TemplateFiller findings are therefore measured at the formatting API level and are explicitly marked as potential rather than confirmed report defects.

## Storage, import and report compatibility

Project and report directory names use `FormatStorageReportNumber` and remained four ASCII digits in the tested cultures. Project folder sanitization does not use culture-sensitive formatting. The final report filename date does use culture-sensitive `yyyy-MM-dd`, and the ar-SA result is a reproducible compatibility failure against the established Gregorian filename convention. No records were renamed and no production project was opened.

Historical importer display values are culture-sensitive presentation only. The assessed importer code does not use these display properties to derive persisted paths. Ambiguous date parsing is a general risk, but this slice did not broaden or reinterpret supported historical formats. Existing importer smoke assertions remained unchanged.

Generated inspection reports retain the existing TemplateFiller formatting behavior. The analyzer alone does not establish whether issued report month names should be localized. That is a product and document-contract decision. No template or generated report behavior was changed.

## SPINgen formatting policy proposal

- Storage identifiers, report directory names, report filenames and external API date parameters should use explicit invariant Gregorian formats where the existing contract is machine-independent.
- Report numbers in paths should remain ASCII digits with the existing four-digit directory rule.
- Persisted JSON dates should retain their existing serializer contract. Do not migrate existing records in this slice.
- Historical parsing should accept only explicitly supported formats and use explicit cultures. Ambiguous input should be rejected or surfaced for review.
- Issued Word report presentation needs an explicit product-approved date and number contract before changing TemplateFiller.
- UI labels, dashboard counts, settings values and user messages may remain localized.
- Diagnostic logs may remain local or adopt an explicit sortable format independently.
- Do not introduce a global application culture override.

## Recommended corrective slices

1. **M11.3.2 storage and API date contracts**. Correct `ProjectLayout.BuildFinalReportFileNameInfo` and `OpenMeteoProjectTemperatureService` with explicit Gregorian invariant formatting and ISO parsing. Add culture-matrix regression coverage for en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA and invariant culture. Preserve existing Gregorian filenames and report numbering. Include rollback by reverting the isolated code and tests together.
2. **M11.3.3 historical parsing contract**. Inventory supported historical filename and date formats, add explicit parsers and reject ambiguous input without silent reinterpretation. Add importer fixtures and user acceptance coverage.
3. **M11.3.4 report presentation decision**. Obtain product approval for issued-report date and numeric presentation, then add TemplateFiller characterization and permanent DOCX assertions before any correction.
4. **M11.3.5 UI and maintainability cleanup**. Consider explicit providers for stable search text and review displays after storage and document contracts are settled. Keep this separate from correctness fixes.

No global CA1305 enforcement is recommended yet.

## Accepted verification and preservation

| Check | Result |
| --- | --- |
| Normal and win-x64 dependency audits | Pass for all six projects, no known blocking vulnerabilities |
| Normal solution restore | Pass |
| Debug solution build | Pass, 0 warnings, 0 errors |
| Debug smoke | Pass, 53 sections, 868 assertions |
| Release solution build | Pass, 0 warnings, 0 errors |
| Release smoke | Pass, 53 sections, 868 assertions |
| UpdateTemplateTags Release build | Pass, 0 warnings, 0 errors, not executed |
| Target frameworks and shared compiler configuration | Unchanged, six `net10.0-windows` projects |
| Release artifact inventory | Pass, all 476 paths, sizes and SHA-256 values unchanged |

Temporary analyzer checkout and culture harness were outside the repository. No production data, user settings, real recent-project storage, templates, installer generation or release packaging were accessed. Only this assessment document is authorized to change in the tracked diff.

## Findings summary

- Unique CA1305 diagnostics reproduced: **33**.
- Confirmed defect diagnostics: **4**, grouped into **2 contract-level findings** covering the filename date formatting and Open-Meteo date query/parsing pair.
- Potential defects: **2**, both generated report presentation operations pending an approved contract.
- Intentional culture-sensitive operations: **18**.
- Maintainability findings: **7**.
- Non-actionable findings: **2**.

The next corrective slice recommended is M11.3.2. No production formatting correction, M11.3.2 implementation or M10 installer work was started.

