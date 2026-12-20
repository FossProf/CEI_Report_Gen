# SPINgen M11.3.1a Final Report Filename Formatting

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `a63a583be54a1a24cc888dff07701175ac7751f6`

## Status

M11.3.1a corrects only final report filename date formatting and adds permanent smoke coverage. The accepted M11.3.1 hosted Build succeeded at [run 50558346144](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50558346144), with job conclusion `success`. The M11.2 shared compiler policy, M1 through M9 configuration and suspended M10 installer state were preserved.

## Source inspection and exact correction

The affected implementation is `src/CEI.ReportGenerator.Core/ProjectLayout.cs`, method `BuildFinalReportFileNameInfo(Project, InspectionReport)`. It selects `report.Date` unless the value is `default`, then uses `DateTime.Today`. It sanitizes the project name, uses the existing report number formatting, constructs the existing `yyyy-MM-dd <project> SPIN Report #<number>.docx` name and leaves path length and collision behavior to the existing callers.

Both date operations now use the existing format string with `CultureInfo.InvariantCulture`:

```csharp
DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
report.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
```

Local `DateTime.Today` semantics and the fallback condition remain unchanged. `FormatReportNumber`, `FormatStorageReportNumber`, project-name sanitization, punctuation, Unicode handling, extension, collision handling and callers were unchanged. No automatic rename or migration was added.

## Defect reproduction

Before correction, actual `ProjectLayout` APIs were exercised with date `2024-02-03`, report number `12` and project name `Müller SPIN Ω`.

| Culture | Existing filename date |
| --- | --- |
| en-US | `2024-02-03` |
| Invariant | `2024-02-03` |
| ar-SA | `1445-07-22` |

The ar-SA culture reported an `UmAlQuraCalendar`, so the existing filename used a Hijri year and day. The corrected implementation returns `2024-02-03 Müller SPIN Ω SPIN Report #12.docx` for every tested culture. The fallback branch was exercised separately under ar-SA and produced the local Gregorian date captured immediately before or after the call, accounting for a genuine midnight boundary.

## Permanent regression coverage

`src/CEI.ReportGenerator.SmokeTests/FilenameCultureChecks.cs` sets both `CurrentCulture` and `CurrentUICulture` for en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA and invariant culture, then restores both in `finally`.

The helper uses fixed dates `2024-02-03`, `2024-02-29`, `2024-11-23` and `2025-01-01`. It verifies literal Gregorian filenames, the non-Gregorian ar-SA calendar, Unicode project-name preservation, report number `12`, `Reports\\0012` storage formatting, punctuation and `.docx` extension. It also verifies the `DateTime.Today` fallback without a midnight-flaky assertion.

The new section adds 68 assertions. The original 53 sections remain intact.

## Negative control

In a disposable checkout, the new smoke test was run against the pre-correction `ProjectLayout.cs`. It failed at the expected assertion:

`ar-SA: Gregorian filename for 2024-02-03`

The corrected implementation was restored in the primary worktree, and the new section then passed for all cultures.

## Existing record compatibility

The existing lookup contract loads `report.json` through `ReportStore` and displays the stored `OutputFileName`. It does not reconstruct a final DOCX path from the current culture when reopening a saved report. A synthetic legacy fixture used the prior representative name `1445-07-22 Müller SPIN Ω SPIN Report #12.docx`, stored it in `OutputFileName`, loaded it through the existing report API and verified the DOCX bytes and report JSON bytes were unchanged. No migration or rename occurred.

Project discovery and report-number discovery continue to use the invariant four-digit report directory contract. The smoke helper verified `Reports\\0012` across all cultures.

## Generated document preservation

Only the filename expression changed. `TemplateFiller`, templates and report content logic were untouched. Isolated pre-correction and corrected smoke workspaces shared 47 generated DOCX paths. Of those, 46 were valid OpenXML packages. Comparing all non-core and non-application package entries showed zero differences in part inventory or uncompressed part contents, including document text and embedded media. One intentionally invalid fixture was excluded from OpenXML comparison. The corrected smoke suite preserved all existing OpenXML validation identities and assertions.

## Analyzer verification

Recommended analysis was reproduced in a disposable checkout. The pre-correction inventory had 33 unique CA1305 diagnostics. The corrected inventory had 31 unique diagnostics, with the two `ProjectLayout` date operations removed. No analyzer suppression or permanent analyzer configuration was added.

## Verification results

| Check | Result |
| --- | --- |
| Normal and win-x64 dependency audits | Pass for all six projects, no known blocking vulnerabilities |
| Normal solution restore | Pass |
| Debug solution build | Pass, 0 warnings, 0 errors |
| Debug smoke | Pass, 53 original sections plus new section, 936 assertions |
| Release solution build | Pass, 0 warnings, 0 errors |
| Release smoke run 1 | Pass, 936 assertions |
| Release smoke run 2 | Pass, 936 assertions |
| UpdateTemplateTags Release build | Pass, 0 warnings, 0 errors, not executed |
| Six target frameworks and shared compiler configuration | Unchanged |
| Release artifact inventory | Pass, all 476 paths, sizes and SHA-256 values unchanged |

The repeated Release run confirms culture restoration and repeatability. No production project data, user settings, RecentProjectStore path, installer generation or release packaging was accessed.

## Authorized tracked files

The complete tracked diff contains exactly four files:

- `src/CEI.ReportGenerator.Core/ProjectLayout.cs`
- `src/CEI.ReportGenerator.SmokeTests/Program.cs`
- `src/CEI.ReportGenerator.SmokeTests/FilenameCultureChecks.cs`
- `docs/Technical-Modernization-M11.3.1a-Implementation.md`

No Open-Meteo, TemplateFiller, historical importer, search, UI, dependency, shared compiler, installer, workflow, security script, release script, main branch or baseline tag changes were made.

## Limitations and rollback

Cross-culture finalization through the full interactive WPF workflow was not launched. The isolated ProjectLayout, report lookup, smoke generation and OpenXML comparisons cover the authorized filename contract. A separate synthetic UAT can exercise culture transitions through the UI if product review requires it.

Rollback is one commit reverting the `ProjectLayout` correction and the associated smoke helper and registration together. Existing files are never renamed by this change.

