# SPINgen M11.3.1b Open-Meteo API Culture Contracts

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `d2bcc83b75663b8deb09dc009a13f2a8c8df3861`

## Status and baseline

M11.3.1b corrects culture-sensitive Open-Meteo request formatting, cache keys and ISO timestamp parsing. No issued-report presentation, historical importer, shared compiler configuration, dependency, installer or workflow changes were made.

The accepted M11.3.1a hosted Build succeeded at [run 50562425415](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50562425415). Its job concluded successfully. The accepted baseline contained 54 smoke sections and 936 assertions. The six projects remain `net10.0-windows` on SDK 10.0.405 with shared nullable and implicit usings.

## Official API contract references

The implementation was checked against the [Open-Meteo forecast API documentation](https://open-meteo.com/en/docs) and [historical weather API documentation](https://open-meteo.com/en/docs/historical-weather-api). The Open-Meteo OpenAPI definitions specify WGS84 latitude and longitude query values, `start_date` and `end_date` in ISO 8601 date format, Fahrenheit as a supported temperature unit, IANA timezone names, and ISO 8601 timestamps as the default time format. These references establish the external contract. They do not replace the deterministic synthetic tests in this repository.

## Original defects and exact correction

The affected source is `src/CEI.ReportGenerator.App/Services/OpenMeteoProjectTemperatureService.cs`.

Before correction:

- Historical dates used `DateTime.ToString("yyyy-MM-dd")` under the workstation culture.
- Current and historical URL coordinates used culture-sensitive interpolation.
- Current and historical cache keys used culture-sensitive interpolation, including `F4` coordinate formatting.
- Historical timestamps used `DateTime.TryParse` followed by `DateTime.Parse`, both culture-sensitive.

The correction preserves endpoints, query parameters, coordinate precision, timezone escaping, Fahrenheit units, requested variables, cache structure, ten-minute current TTL and exception policy.

- URL dates use `yyyy-MM-dd` with `CultureInfo.InvariantCulture`.
- URL coordinates use `double.ToString(CultureInfo.InvariantCulture)` without rounding.
- Cache coordinates use the existing four-decimal `F4` precision with invariant culture.
- Historical cache dates use invariant `yyyy-MM-dd`.
- Response timestamps use one `DateTime.TryParseExact` operation with invariant culture, `DateTimeStyles.None` and exactly these formats: `yyyy-MM-dd'T'HH:mm` and `yyyy-MM-dd'T'HH:mm:ss`.

`DateTimeStyles.None` preserves the timestamp as an unspecified project-local wall-clock value. No UTC conversion, workstation timezone conversion or broader date parsing was introduced. The inclusive filter remains `Hour >= startHour && Hour <= endHour`. Malformed timestamps continue to be skipped, and an empty valid-value set continues to return the existing manual-entry failure result.

## Measured culture matrix

`OpenMeteoCultureChecks.cs` sets both `CurrentCulture` and `CurrentUICulture` for en-US, en-GB, de-DE, fr-FR, tr-TR, ar-SA and invariant culture, then restores both in `finally`. Each case uses coordinates `38.2115, -85.5565`, timezone `America/New_York`, date `2024-02-03`, and an injected handler. No request reaches the network.

| Area | Result across all seven cultures |
| --- | --- |
| Current endpoint | Exact expected `/v1/forecast` URI, invariant decimal coordinates and escaped timezone |
| Historical endpoint | Exact expected `/v1/archive` URI, Gregorian `2024-02-03` for both dates and invariant coordinates |
| Temperature unit and variables | Existing `fahrenheit`, `current=temperature_2m` and `hourly=temperature_2m` preserved |
| Historical averaging | Values at 07:00, 12:00 and 17:00 included, 06:00 and 18:00 excluded, malformed input skipped, result 80°F |
| Current temperature | Synthetic 72.4°F preserved exactly |
| Non-Gregorian verification | ar-SA reports `UmAlQuraCalendar` and still emits Gregorian request dates |

Fixed-date coverage also includes `2024-02-29`, `2024-11-23` and `2025-01-01`. The day greater than 12 and leap-year cases make month/day swaps observable.

## Cache behavior

The helper uses actual service instances and captured request counts. An equivalent current request made first under en-US and then ar-SA made one HTTP request. An equivalent historical request made under de-DE and then fr-FR made one HTTP request. A coordinate change from `38.2115` to `38.2116` made a distinct current request, preserving the existing coordinate precision semantics. Existing current-cache expiration behavior remains covered by the pre-existing smoke assertions. Historical cache entries remain non-expiring and retain the existing key components.

## Failure and cancellation preservation

Synthetic handlers verified the existing behavior for HTTP 503, malformed JSON, missing current temperature data, no valid historical timestamps and cancellation. Failure responses remain manual-entry results. A canceled request still propagates `OperationCanceledException`.

## Negative control

In a disposable checkout using the pre-correction service, the new helper passed en-US and then failed under de-DE with the expected invariant-coordinate assertion. The old implementation emitted culture-sensitive decimal formatting in the request URI. The accepted M11.3.1 assessment had separately measured the old ar-SA historical request date as non-Gregorian and the old ISO timestamp parse as failing under ar-SA. The corrected implementation passes all seven cultures.

## Analyzer verification

Recommended analysis in a disposable checkout produced 29 unique CA1305 diagnostics, down from the accepted M11.3.1a count of 31. Both Open-Meteo diagnostics were eliminated. The remaining diagnostics are outside this slice. No suppression or permanent analyzer configuration was added.

## Accepted verification

| Check | Result |
| --- | --- |
| Normal and win-x64 dependency audits | Pass for all six projects, no known blocking vulnerabilities |
| Normal solution restore | Pass |
| Debug solution build | Pass, 0 warnings, 0 errors |
| Debug smoke | Pass, 973 assertions |
| Release solution build | Pass, 0 warnings, 0 errors |
| Release smoke run 1 | Pass, 973 assertions |
| Release smoke run 2 | Pass, 973 assertions |
| UpdateTemplateTags Release build | Pass, 0 warnings, 0 errors, not executed |
| Regression sections | 54 accepted sections preserved plus the Open-Meteo culture section |
| Release artifacts | All 476 paths, sizes and SHA-256 values unchanged |

The proposed updated baseline is 55 smoke sections and 973 assertions. The repeated Release run confirms culture restoration and repeatability. No production projects, user settings, RecentProjectStore paths or live Open-Meteo endpoints were accessed.

## Authorized tracked files

The complete tracked diff contains exactly four files:

- `src/CEI.ReportGenerator.App/Services/OpenMeteoProjectTemperatureService.cs`
- `src/CEI.ReportGenerator.SmokeTests/Program.cs`
- `src/CEI.ReportGenerator.SmokeTests/OpenMeteoCultureChecks.cs`
- `docs/Technical-Modernization-M11.3.1b-Implementation.md`

`ProjectLayout.cs`, `FilenameCultureChecks.cs`, TemplateFiller, historical importer source, models, XAML, shared compiler configuration, dependencies, installer files, workflows and security scripts remain unchanged.

## Limitations and rollback

No live weather request was made. The API behavior is characterized through the documented contract and deterministic injected responses. Live connectivity acceptance remains a separate release activity. The tests do not alter machine regional settings and run sequentially.

Rollback is one commit reverting the service correction, the dedicated helper and its Program registration together. No cache migration or persisted-data migration is required.

