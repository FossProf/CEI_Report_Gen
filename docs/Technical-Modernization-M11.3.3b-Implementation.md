# Technical Modernization M11.3.3b — Permanent Targeted Analyzer Configuration

**Status:** Implementation complete; awaiting technical review  
**Date:** 2026-12-23  
**Branch:** `modernization/net10`  
**Starting commit:** `01e6764accee49c7ca6a6cf7ecc4a504c57c0ace`

## Scope and change

M11.3.3b permanently enables CA2213 at warning severity. CA2000 remains deferred; no suppression, dependency, source, workflow, template, or target-framework change was made.

The only permanent configuration is the repository-root `.editorconfig`:

```ini
root = true

[*.cs]
dotnet_diagnostic.CA2213.severity = warning
```

No ancestor `.editorconfig` was present. The only tracked files authorized for this slice are this document and `.editorconfig`.

## Analyzer evidence

The six application/utility projects were rebuilt in an isolated disposable checkout in both Debug and Release with `TreatWarningsAsErrors=true`; all twelve builds exited 0 and emitted zero CA2213 diagnostics. The root configuration was therefore discovered by both the application and utility project trees.

Independent controls were added only to the disposable checkout. An undisposed `StreamWriter` fixture in `CEI.ReportImporter.App` and `UpdateTemplateTags` emitted CA2213 as a warning in ordinary builds and failed strict builds with CA2213 as the sole diagnostic. Adding `_writer.Dispose()` made both strict builds pass with zero diagnostics. The fixtures were removed and were never committed.

The existing production tree has zero CA2213 findings. A Recommended-mode comparison reported CA1305=54, CA1001=4, CA2000=0 and CA2213=0 warning lines in the solution output; the previously accepted M11.3.3a inventory remains the authoritative production-location count (CA1305 27, CA1001 2, CA2000 2, CA2213 0). CA2000 is intentionally not enabled in this slice.

Three baseline and three CA2213-only Rebuild timings for `CEI.ReportGenerator.Core` Debug were observed in the pilot: baseline 5224/3110/3952 ms and CA2213 3480/3368/6207 ms. These are machine-load-sensitive observations, not a performance claim.

## Build and regression verification

- Isolated solution Release build with strict warnings: **passed**, 0 warnings, 0 errors.
- Isolated Release smoke assembly: **passed**, `Assertions passed: 2609`; `ALL SMOKE TESTS PASSED`.
- Per-project strict Debug and Release Rebuilds for all six projects: **passed**.
- Utility Release build: **passed**; utility execution was intentionally not run.
- The primary checkout’s existing Release output remained locked by the user’s running application; it was not killed or modified. The isolated checkout provided the clean Release verification.
- Accepted compatibility baseline remains 57 sections and 2609 assertions.
- M1 remediation and existing target frameworks were unchanged.

## Dependency and artifact checks

The existing 476-file release inventory was rechecked: `artifact_files=476`, `artifact_mismatches=0`. No release artifact was modified. The dependency-audit script was invoked, but its restore was blocked by the sandbox’s denied access to `C:\Users\AnthonyWintergerst\AppData\Local\Microsoft SDKs` (MSB4184); this is an environment limitation, not a package or source change. The prior accepted M11.3.3a dependency result remains unchanged.

The accepted hosted M11.3.3a Build was run `51510344395` and completed successfully: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51510344395. The M11.3.3b push-triggered Build was run `51513543111` and completed successfully for commit `6198444da300089a3b59e15d96927657aef04d8d`: https://github.com/FossProf/CEI_Report_Gen/actions/runs/51513543111.

## Rollback

To revert this slice, revert the implementation commit (or remove only `.editorconfig` and this document) on `modernization/net10`. Do not alter `main`, the baseline tag, release artifacts, or production data.

## Known limitations and review boundary

The local primary Release lock and sandbox SDK-profile denial prevented a fresh primary Release build and fresh dependency-audit restore. No production application was launched, installed, or replaced. No M11.3.3c or later slice was started. Interactive UAT remains outside this analyzer-configuration slice.
