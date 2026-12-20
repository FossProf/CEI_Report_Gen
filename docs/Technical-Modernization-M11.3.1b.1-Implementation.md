# SPINgen M11.3.1b.1 Open-Meteo Regression Completion

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `661e5a529bb9fd5b213f75643bac7cbf4d7f11b9`

## Status and baseline

Status: **PARTIAL**. Permanent regression coverage and all accepted build, smoke, dependency, analyzer and artifact-preservation checks passed. One requested independent negative control (timestamp formatting against the pre-correction service) did not reproduce a failure in this runtime, so the result is reported with that limitation rather than overstated as a complete negative-control set.

This test-only slice expands `OpenMeteoCultureChecks.cs`. The Open-Meteo production service is unchanged and remains byte-identical to the accepted M11.3.1b commit. The accepted hosted Build was [run 50567687695](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50567687695), with a successful conclusion.

The accepted baseline had 55 smoke sections, 973 assertions and 29 unique Recommended-mode CA1305 diagnostics. Six projects remain `net10.0-windows` on SDK 10.0.405 with shared nullable and implicit usings. M1 through M9, the filename correction and the Open-Meteo production correction remain intact.

## Completed permanent coverage

Only `src/CEI.ReportGenerator.SmokeTests/OpenMeteoCultureChecks.cs` changed in the regression source. `Program.cs` registration was retained unchanged.

- Four literal historical dates are exercised under en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA and invariant culture: `2024-02-03`, `2024-02-29`, `2024-11-23` and `2025-01-01`.
- Each date verifies literal `start_date` and `end_date`, a matching synthetic response, a successful 70°F result and one captured request.
- Six-decimal coordinates `38.211567` and `-85.556543` are checked in current and historical URIs under en-US, de-DE and ar-SA. The signs, decimal separators and supplied precision are verified literally.
- Existing cache keys retain four-decimal coordinate rounding. A repeated high-precision request is verified to reuse the one existing cache entry.
- Minute and second timestamp formats are both covered. The test includes start and end hour boundaries, outside-hour values, malformed text and an invalid calendar date. The expected inclusive-hour average is 80°F.
- Current cache coverage now includes en-US to de-DE transition, equal-to-ten-minute refresh and the existing coordinate differentiation behavior.
- Historical cache coverage includes en-US to de-DE and en-US to ar-SA transitions. Both verify equal successful results and exactly one HTTP request. ar-SA is verified to use `UmAlQuraCalendar`.
- Historical cache-key differentiation independently covers inspection date, start hour, end hour, timezone identifier and coordinates at cache precision. Each changed key creates one distinct entry and a repeated base request reuses the original entry.
- HTTP status failure, malformed JSON, missing current data, empty historical data and cancellation preserve existing behavior.

All culture mutations are sequential, set both current culture values and restore them in `finally`. Every `HttpClient` and handler uses deterministic `using` ownership and remains alive through awaited operations. No external testing package or production dependency was introduced.

## Independent negative controls

Each control ran in a disposable checkout with the service reverted to the pre-M11.3.1b implementation. No primary worktree source was changed.

| Control | Test exercised | Result |
| --- | --- | --- |
| A, non-Gregorian historical date | Fixed-date matrix under the old service | Exit 1. de-DE emitted a culture-dependent date URI instead of the literal Gregorian date. |
| B, coordinate serialization | High-precision URI matrix under the old service | Exit 1. de-DE emitted culture-dependent coordinate formatting. |
| C, historical timestamp parsing | Supported ISO minute and second response under the old service | Exit 0. The old parser accepted this exact supported timestamp on the current runtime, so an independent failure was not observed. The permanent test still enforces the explicit supported-format contract. |
| D, current cache key | en-US to de-DE current cache transition under the old service | Exit 1. The second equivalent request was not served from the culture-dependent cache key. |
| E, historical cache key | en-US to de-DE historical cache transition under the old service | Exit 1. The second equivalent request was not served from the culture-dependent cache key. |

The accepted M11.3.1 assessment previously measured culture-sensitive `DateTime.Parse` behavior for ambiguous and ar-SA values. This slice does not claim a supported-ISO runtime failure that was not reproduced.

## Analyzer and source preservation

The isolated Recommended analyzer experiment remains at 29 unique CA1305 diagnostics. No Open-Meteo diagnostic returned and no new test-only diagnostic was introduced. The production service file has no diff against the accepted M11.3.1b commit. ProjectLayout, FilenameCultureChecks, TemplateFiller, HistoricalTemperatureAverager, TemperatureAssistanceSession, interfaces, models, XAML, shared compiler configuration, dependencies, security scripts, workflows, installer configuration and release scripts are unchanged.

## Verification results

| Check | Result |
| --- | --- |
| Normal and win-x64 dependency audits | Pass for all six projects, no known blocking vulnerabilities |
| Normal solution restore | Pass |
| Debug solution build | Pass, 0 warnings, 0 errors |
| Debug smoke | Pass, 1,057 assertions |
| Release solution build | Pass, 0 warnings, 0 errors |
| Release smoke run 1 | Pass, 1,057 assertions |
| Release smoke run 2 | Pass, 1,057 assertions |
| UpdateTemplateTags Release build | Pass, 0 warnings, 0 errors, not executed |
| Regression sections | 55 accepted sections preserved, Open-Meteo section expanded |
| Release artifact inventory | Pass, all 476 paths, sizes and SHA-256 values unchanged |
| Production source preservation | Pass, Open-Meteo service byte-identical |
| External weather requests | None |

The proposed updated baseline is 55 sections and 1,057 assertions. All weather regression responses are synthetic and injected.

## Authorized tracked files

The complete tracked diff contains exactly two files:

- `src/CEI.ReportGenerator.SmokeTests/OpenMeteoCultureChecks.cs`
- `docs/Technical-Modernization-M11.3.1b.1-Implementation.md`

No production source was changed.

## Known limitation and rollback

The independent timestamp negative control did not fail for the exact supported ISO timestamp under the current runtime. This is recorded as an observed limitation rather than an inferred defect. The permanent tests cover both supported timestamp formats, malformed input, invalid dates and local-hour filtering.

Rollback is one commit reverting the helper expansion and this implementation document. The accepted production service remains untouched.

