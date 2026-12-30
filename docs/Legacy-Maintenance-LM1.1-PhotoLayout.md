# LM1.1 — Final Report Photograph Formatting and Pagination

## Scope and baseline

- Repository: `FossProf/CEI_Report_Gen`
- Maintenance branch: `fix/legacy-report-photo-layout`
- Protected baseline: `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`
- Modernization branches were not changed.
- Implementation commit: `96544c0` (implementation and first delivery commit; this report correction follows it).

LM1.1 changes the legacy report generator's photograph section only. The previous implementation expanded a placeholder table and placed each photograph and caption in table cells. The implementation now removes that photo table and inserts ordinary centered body paragraphs: one inline-image paragraph followed immediately by its caption paragraph for each photograph.

## Implementation

`TemplateFiller.FillPhotoSlots` now:

- derives usable width and height from the document section's page size and margins;
- reserves caption, two-line caption-to-next-photo spacing and pagination safety allowance before calculating the maximum height for two photographs per page;
- scales each source image down as needed while preserving its aspect ratio and `NoChangeAspect` lock;
- clones the template image and caption paragraph formatting into body-level paragraphs;
- keeps each image immediately with its following caption, leaves two normal text lines after each caption before the next photograph, and inserts a page break before photographs 3, 5, and so on;
- removes the original photo placeholder table and instruction paragraph; and
- leaves unrelated narrative, report tables, headers, signatures and logos on their existing paths.

No installer, project data, dependencies, target frameworks or protected branches were changed.

## Verification

Commands run from the repository root:

```text
dotnet build src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj -c Release --no-restore -v:minimal
src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.exe
dotnet publish src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj -c Release --no-restore -o tmp/lm11-uat-review -v:minimal
```

Results:

- Release smoke build: PASS, 0 warnings and 0 errors.
- Production-path smoke execution: PASS, 869 assertion lines, ending with `ALL SMOKE TESTS PASSED`.
- Photo coverage includes 0, 1, 2, 3, 4 and 5 photographs, including zero spacing between each photo and caption, two-line spacing after each caption, centered formatting, positive dimensions, aspect-ratio preservation, no photo drawings in tables, and a page break after each pair.
- Existing report content checks, signatures, headers/logos, validation checks, failure-safety checks and repository hygiene checks remained passing.
- The dependency vulnerability audit completed against the legacy baseline and reported the pre-existing transitive `System.IO.Packaging 8.0.0` high advisories (`GHSA-f32c-w444-8ppv` and `GHSA-qj66-m88j-hmgj`). Dependency remediation is outside LM1.1 and no package was changed.
- The isolated UAT publish contains `CEI.ReportGenerator.App.exe` and its dependencies under `tmp/lm11-uat-review/`.
- Physical UAT and smoke output remains local and is ignored by `/tmp/`; no existing release artifact was deleted or overwritten.

## Installer refresh

The legacy WiX installer was rebuilt from a self-contained `win-x64` Release publish at commit `601ee1b876279ca3b9267127cc037c60aca7f02e`. The refreshed MSI is available locally at `tmp/lm11-installer-output/SPINgen_0.4.0-alpha_x64.msi` (SHA-256 `FC6F96AE4BDABA168B3868DF49D01572B71707967F18F67F477687876D400AFF`). Administrative extraction into an isolated temporary directory completed successfully, and the packaged `CEI.ReportGenerator.App.exe` hash matched the publish input exactly. The installer was not installed over the current application.

The automated verification inspects the generated OpenXML produced by the actual report-generation path. Microsoft Word interactive rendering was not available in this execution environment, so visual product-owner review remains required for the published UAT executable and a representative generated report.

## Product-owner UAT

Use the isolated executable in `tmp/lm11-uat-review/CEI.ReportGenerator.App.exe` and synthetic project data. Generate reports with 0, 1, 2, 3 and 5 photographs and confirm that:

1. each photograph is centered, followed immediately by its matching caption, then separated from the next photograph by two visible line spaces;
2. no photograph is inside a visible table;
3. no page contains more than two photographs;
4. a third photograph begins on a new page;
5. portrait and landscape images remain undistorted; and
6. narrative tables, headers and signatures are unchanged.

Do not point the UAT build at production project data without separate authorization.

## Rollback

Before review, discard the unpushed branch changes or create a revert commit for the LM1.1 delivery commit. The protected `main` baseline remains available at `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`; no tag or protected branch was moved.

## Limitations and risks

- Interactive Word pagination was not independently rendered here; product-owner UAT is the remaining visual check.
- The legacy generator remains on its existing .NET 8 target framework and dependency set.
- The maintenance branch is intentionally separate from modernization work.
