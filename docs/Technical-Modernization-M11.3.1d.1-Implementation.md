# M11.3.1d.1 — Historical Date Fallback Warning Correction

Date: 2026-12-23  
Branch: `modernization/net10`  
Starting commit: `195e671e7bea45e6d10fc424411499a1ef89ea64`

## Outcome

The historical importer now propagates the existing field-level warning
`Inspection date was inferred from the filename.` to the parse result and the
import request. The warning is added once, before status and confidence are
computed. No date parsing rules, filename parsing rules, templates, dependency
versions, workflows, or application UI were changed.

The correction is intentionally limited to
`src/CEI.ReportImporter.Core/Services/HistoricalDocumentParser.cs`. The smoke
suite adds one permanent regression section in
`HistoricalDateFallbackChecks.cs` and invokes it from `Program.cs`.

## Regression coverage

The new section exercised 24 generated DOCX inputs (eight invalid/missing
document-date values across `en-US`, `de-DE`, and `ar-SA`) using synthetic
project data. It verified `ParsedWithWarnings`, filename fallback to
2024-02-03, report number 42, filename provenance, medium date confidence,
one warning in field/top-level/request diagnostics, unchanged overall
confidence, and the `ar-SA` Um Al Qura calendar characterization.

Non-regression controls covered matching dates, conflicting dates, valid dates
without a valid filename, missing identity, unrelated warnings, and duplicate
warning prevention. A production `HistoricalReportImportService.Import` path
was exercised with synthetic data; persisted metadata contained one fallback
warning and the source DOCX SHA-256 remained unchanged.

Focused Debug smoke result: **2,444 assertions passed** (`ALL SMOKE TESTS
PASSED`). The suite generated 31 temporary fallback documents and performed no
production-data access.

## Verification commands and results

- `dotnet restore CEI_Report_Gen.sln -p:TreatWarningsAsErrors=true` — passed.
- `dotnet build CEI_Report_Gen.sln --no-restore -c Debug -p:TreatWarningsAsErrors=true` — passed, 0 warnings/errors.
- `dotnet build src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj --no-restore -c Debug -p:TreatWarningsAsErrors=true` — passed.
- Debug smoke execution — passed, 2,444 assertions.
- `powershell -File scripts/Test-DependencySecurity.ps1` — passed for all six projects in normal and `win-x64` graphs.
- All six application/utility projects retain `net10.0-windows`.
- Existing release inventory verification — 476 files, 0 relative-path/size/SHA-256 mismatches.

The normal Release solution build could not acquire a file lock because the
already-open interactive SPINgen instance was using the Release application
output. An isolated-output attempt requires a separate restore layout and was
not treated as an application or artifact change. The existing release smoke
binary was not replaced. `UpdateTemplateTags` was not executed, per scope.

## Negative control

A detached disposable worktree removed only the new warning-propagation block.
Its otherwise identical smoke suite failed at the first fallback case:
`Assertion failed: en-US fallback missing: ParsedWithWarnings` (exit 1).
This demonstrates that the new regression section detects the original defect.
The disposable worktree and its generated files were removed.

## CI and artifact status

No workflow or release trigger was changed. The prior accepted M11.3.1d hosted
Build run remains the baseline: run `51465163717` on GitHub Actions. The
push-triggered Build for this commit completed successfully as run
`51478375985`: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51478375985.

The 476-file release inventory remains unchanged. No production project data,
installed application, installer, or release artifact was accessed or replaced.

## Interactive UAT

The accepted M11.3.1c.1 interactive UAT remains the baseline. For this slice,
the product owner can run the historical importer with synthetic data and
confirm that an invalid/missing document date plus a filename date produces the
warning above in the import diagnostics, while a valid document date does not
produce that fallback warning. This document does not claim a new interactive
UAT pass.

## Rollback

Revert the implementation commit on `modernization/net10` (or restore the two
source and one smoke-harness files listed below) and rerun the smoke suite. Do
not move `main` or the baseline tag. No production artifact rollback is
required because no artifact was modified.

## Tracked files changed

- `src/CEI.ReportImporter.Core/Services/HistoricalDocumentParser.cs`
- `src/CEI.ReportGenerator.SmokeTests/HistoricalDateFallbackChecks.cs`
- `src/CEI.ReportGenerator.SmokeTests/Program.cs`
- `docs/Technical-Modernization-M11.3.1d.1-Implementation.md`
