# SPINgen M11.3.1c Issued Report Presentation Audit

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `4cedd1aeab2847e3609a422ec98e0c7950f014dd`  
Status: **PASS** (assessment only; no production correction was implemented)

## Baseline and scope

M11.3.1b.1 is the accepted baseline. Its hosted Build is [run 50572024582](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50572024582), conclusion `success`, job `156045933473`. The baseline commit was `4cedd1aeab2847e3609a422ec98e0c7950f014dd`.

The worktree was clean before this slice. M1 through M9, the M11.3.1 filename correction, the M11.3.1b Open-Meteo correction and M11.3.1b.1 regression helper remain unchanged. M10 remains suspended and unchanged. No application version, production source, template, dependency, workflow, installer or permanent regression-test change was made.

The accepted technical baseline remains six `net10.0-windows` projects, SDK 10.0.405 with `latestPatch`, SDK-inferred C# 14, shared nullable and implicit-usings settings, OpenXML and Framework 3.5.1, Packaging and Drawing.Common 10.0.16, 55 smoke sections, 1,057 assertions per smoke execution, zero compiler warnings and errors, and 29 unique Recommended-mode CA1305 diagnostics.

## TemplateFiller findings and supported contracts

The two TemplateFiller CA1305 findings documented by the M11.3.1 culture audit are:

| Source | Operation | Consumer | Classification before this audit |
| --- | --- | --- | --- |
| `src/CEI.ReportGenerator.Core/Services/TemplateFiller.cs:347` | Default `DateTime.ToString("MMMM d, yyyy")` | Issued Word report inspection-date field | Potential presentation defect |
| `src/CEI.ReportGenerator.Core/Services/TemplateFiller.cs:350` | `DateTime.ToString(NormalizeDateFormat(format))` | Issued Word report date field with an explicit template format | Potential presentation defect |

`ReportGenerator.GenerateDraft` calls `TemplateFiller.Generate`. The generated preview is then consumed by finalization, which copies it to the issued report path, and by the historical DOCX parser. `TemplateFiller.Generate` also receives the shipped template directly in the smoke and application generation paths.

The shipped template and `BuildValueDictionary` support these aliases: `project.name`, `project.num`, `project.owner`, `project.contract`, `project.general`, `project.report.num`, `project.report.date`, `project.report.temp`, `project.report.weather`, `project.report.location`, `project.report.inspector`, `project.report.personnel`, `project.report.description`, `project.report.drawing`, `project.report.observations`, `project.report.new_discrepancies`, `project.report.old_discrepancies`, `project.inspector.name`, `project.projectManager.name`, plus photo image and caption slots and the two signature areas. Placeholder whitespace is normalized. A semicolon introduces a supplied format string. Date `mm` is normalized to `MM` before formatting. Unsupported aliases are left unresolved and are rejected by output validation when they use the project placeholder form.

Current formatting contracts are:

- Default inspection date: `MMMM d, yyyy`, using `CultureInfo.CurrentCulture` and therefore the active calendar and month names.
- Explicit date format: the supplied format after the `mm` to `MM` normalization, still using `CurrentCulture`.
- Report number: `ProjectLayout.FormatReportNumber(report.Number)` produces a stable ASCII decimal string before TemplateFiller sees it.
- Temperature: the report model stores a user-supplied string, so TemplateFiller does not reformat its numeric content.
- Numeric formatting: no numeric model value is exposed through the current supported report aliases. A numeric format string is therefore not a supported production contract.
- Photo references: photo slots are numbered sequentially and captions are copied as user-entered text. Image relationships and captions are handled by `PhotoTable` and `TemplateFiller`, not by culture-sensitive numeric formatting.
- Project metadata, inspector names and free-text report fields are copied as supplied. No culture transformation is applied.
- Signature presentation uses the two required signature areas and typed or derived display names.

These are observed capabilities, not proposed future template features. No new tag or formatting syntax was added.

## Synthetic fixture and actual DOCX methodology

An isolated disposable harness referenced the existing `CEI.ReportGenerator.Core` project and copied `templates/CEI_Base_Template_Refined.docx` without changing the tracked template. It created a synthetic project and report with Unicode project metadata, fixed dates, report number 42, temperature `72.5°F`, inspector and manager names, representative reason, observations, results and no photos. Signature images were extracted from the shipped template package into the disposable fixture only. No production project, RecentProjectStore, user settings or issued report was accessed.

`CurrentCulture` and `CurrentUICulture` were set sequentially and restored in `finally` for each run. The same synthetic data and shipped template were used for every equivalent culture comparison. Seven actual DOCX files were generated and reopened through OpenXML:

| Culture | Date input | Actual generated inspection-date text | Other compared fields |
| --- | --- | --- | --- |
| en-US | 2024-02-03 | `February 3, 2024` | Report number, temperature, project metadata, names and free text unchanged |
| en-GB | 2024-02-29 | `February 29, 2024` | unchanged |
| de-DE | 2024-11-23 | `November 23, 2024` | unchanged |
| fr-FR | 2025-01-01 | `January 1, 2025` | unchanged |
| tr-TR | 2024-02-03 | `February 3, 2024` | unchanged |
| ar-SA | 2024-02-29 | `Rajab 22, 1445` under `UmAlQuraCalendar` | unchanged |
| InvariantCulture | 2024-11-23 | `November 23, 2024` | unchanged |

The date inputs were distributed across the required fixed-date set `2024-02-03`, `2024-02-29`, `2024-11-23` and `2025-01-01`. The seven generated package text parts and relationships were inspected after generation. No user-entered Unicode content was normalized, translated or otherwise changed. The only measured presentation difference was the default date field under `ar-SA`.

## Explicit template formatting characterization

Temporary copies of the shipped template were used to exercise the existing explicit date format contract. No tracked template changed. The same `2024-02-03` report was generated under en-US, de-DE and ar-SA:

| Format | en-US | de-DE | ar-SA |
| --- | --- | --- | --- |
| `yyyy-MM-dd` | `2024-02-03` | `2024-02-03` | `1445-07-22` |
| `MMMM d, yyyy` | `February 3, 2024` | `Februar 3, 2024` | `Rajab 22, 1445` |
| `MM/dd/yyyy` | `02/03/2024` | `02.03.2024` | `07/22/1445` with direction marks in the DOCX text run |
| `yyyy/mm/dd` | `2024/02/03` | `2024.02.03` | `1445/07/22` with direction marks in the DOCX text run |

This demonstrates that explicit format strings remain supported but still depend on the active culture and calendar. Numeric formatting was documented as unsupported because the current template value dictionary exposes no numeric model value to which such a format could be applied. The existing `mm` normalization is an implementation compatibility rule, not a new format language.

## Defect classification

| Finding | Classification | Evidence and implication |
| --- | --- | --- |
| Default date uses the workstation calendar and localized month names | **POTENTIAL DEFECT** | Actual DOCX generation under `ar-SA` rendered `Rajab 22, 1445` for Gregorian input `2024-02-29`. This is a compatibility risk if issued reports require a stable Gregorian or English convention. No approved product presentation contract currently establishes that requirement. |
| Explicit date formats vary with culture and calendar | **POTENTIAL DEFECT** | Actual DOCX outputs showed Gregorian values under en-US/de-DE and Um Al Qura values under ar-SA, including `yyyy-MM-dd` producing `1445-07-22`. The behavior is internally consistent with the existing contract but may not meet a future issued-report policy. |
| Report number, temperature, project metadata, inspector names, free text, photos and signatures | **INTENTIONAL BEHAVIOR / NOT ACTIONABLE** | Actual generated content remained unchanged across cultures. Report number is already ASCII-stable, temperature is user text, and user-entered or Unicode content should remain unmodified. |

No **CONFIRMED DEFECT** was established because the repository does not contain a product-approved issued-report culture contract requiring English month names or Gregorian date rendering. The CA1305 diagnostics identify a maintainability and compatibility decision point, not a defect by themselves.

## Proposed policy assessment

The proposed policy of explicit en-US formatting for generated reports is technically suitable for the two date operations if the product owner approves stable English/Gregorian issued-report presentation. It would preserve current en-US output for the default format and would change non-en-US output, especially ar-SA. It should not be implemented as a global application culture override. User-entered observations, project names, Unicode content, temperatures and persistent storage should remain unchanged. UI localization can remain independent.

The smallest subsequent corrective slice, if approved, is limited to `TemplateFiller.FormatValue` and its date-format path. It should use an explicitly selected provider and Gregorian calendar only for the approved issued-report date contract, preserve the current en-US strings, retain the existing explicit-format syntax, and add permanent DOCX assertions for the seven cultures, all four fixed dates, default and explicit formats, ar-SA, Unicode content and report-number stability. Product-owner acceptance of changed non-en-US issued output and historical parser compatibility is required before implementation. Rollback is a revert of that isolated production change and its permanent regression tests.

## OpenXML and compatibility results

All seven generated DOCX packages were closed and reopened with the existing OpenXML tooling. `TemplateFiller` output validation reported no new validation error relative to the shipped template. The six known template `Sch_UndeclaredAttribute` identities remain baseline findings from `word/document.xml`; no culture-related validation identity was introduced. The zero-photo fixture intentionally removed the photo table, so photo-layout occurrence counts were not generalized from this fixture. Existing smoke coverage remains authoritative for zero through four photos, signatures, finalization and photo-layout counts.

The existing invariant filename and storage-directory behavior was preserved by the accepted `ProjectLayout` correction and the smoke suite. A real cross-culture finalization workflow was not launched because this is an assessment-only slice. The synthetic generation path and package reopen covered report content and relationships without touching real report storage.

## Accepted local verification

The accepted sequence was rerun after the characterization and passed:

- `scripts/Test-DependencySecurity.ps1`: win-x64 and normal audits passed for all six projects with no blocking vulnerabilities.
- Normal solution restore: passed and up to date.
- Debug solution build with `--no-restore -p:TreatWarningsAsErrors=true`: passed, 0 warnings, 0 errors.
- Debug smoke execution: passed, 55 sections and 1,057 assertions.
- Release solution build with the same warning policy: passed, 0 warnings, 0 errors.
- Release smoke execution: passed, 55 sections and 1,057 assertions.
- `UpdateTemplateTags` Release build with the same warning policy: passed, 0 warnings, 0 errors. It was not executed, as required.

The dependency graph, shared compiler configuration, production source and tracked templates were unchanged. All 476 existing release artifacts were rehashed by relative path, byte length and SHA-256. Result: `files=476`, `mismatches=0`.

## Limitations and cleanup

The characterization harness and generated DOCX files were disposable and were not tracked. No production project data, user settings, RecentProjectStore data, existing issued reports, installer generation or Release Build dispatch was used. The explicit numeric-format result is a capability assessment, not a request to add numeric tags. A full interactive WPF UI culture walk-through and cross-culture finalization were outside the safe assessment boundary.

Only this assessment document is authorized to change in this slice. No presentation correction is implemented. The next action requires technical review and, for any correction, product-owner approval of the issued-report presentation contract.
