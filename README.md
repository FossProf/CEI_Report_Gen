# SPINgen

> Current modernization baseline (M12.2): development uses .NET SDK 10.0.405 (`global.json` with `latestPatch`); five solution projects and the standalone utility target `net10.0-windows`. Hosted Build 122 passed with 118 smoke sections and 2,756 assertions. Historical release artifacts and installer instructions below are not a declaration of a current production release.

A standalone Windows desktop application that generates Cornerstone Engineering & Inspection
(CEI) special inspection reports from an approved Word template.

The app takes a filled-in inspection report and a project's configuration (project info,
inspector/PM signatures, approved template) and produces a populated `.docx` report in the
project's `Reports` folder without requiring Microsoft Word.

Project folders, reports, signatures, photos, previews, logs, and generated documents are
runtime/user data and must not be committed to the repository.

## Documentation

- [Documentation Index](docs/README.md)
- [Quick Start](docs/QuickStart.md)
- [User Guide](docs/UserGuide.md)
- [Project Administration](docs/ProjectAdministration.md)
- [Template Guide](docs/TemplateGuide.md)
- [Project Structure](docs/ProjectStructure.md)
- [Report Lifecycle](docs/ReportLifecycle.md)
- [Search Guide](docs/SearchGuide.md)
- [Import Contract](docs/ImportContract.md)
- [Historical Importer Roadmap](docs/HistoricalImporterRoadmap.md)
- [Developer Architecture](docs/DeveloperArchitecture.md)
- [Template Contract](docs/TemplateContract.md)
- [Project Schema](docs/project-schema.md)
- [Report Schema](docs/report-schema.md)
- [Development Guidelines](docs/DevelopmentGuidelines.md)
- [Architecture Baseline](docs/Architecture.md)
- [Report Search Contract](docs/report-search.md)
- [Deployment](docs/Deployment.md)
- [Release Guide](docs/ReleaseGuide.md)
- [Release 0.4.0-alpha](docs/releases/0.4.0-alpha.md)
- [Troubleshooting](docs/Troubleshooting.md)
- [Documentation Changelog](docs/Changelog.md)
- [Repository Changelog](CHANGELOG.md)

## Requirements

- Use a supported Windows 10/11 x64 installation.
- Developers need the repository-pinned [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0); `global.json` selects 10.0.405 with `latestPatch`.
- The five solution projects target `net10.0-windows`; `tools/UpdateTemplateTags` is a separate standalone utility. `CEI.ReportGenerator.App` and `CEI.ReportImporter.App` use WPF; the importer app also enables Windows Forms for folder dialogs.
- Operators running a self-contained packaged application do not need the .NET SDK or a separate runtime. Framework-dependent local builds and smoke tests require the Windows Desktop runtime matching the target framework.

## Build and run

From the repository root, confirm the selected SDK and check for `Microsoft.WindowsDesktop.App 10.0.x` before running the app.

```powershell
dotnet --version
dotnet --list-runtimes
.\scripts\Restore-LockedDependencies.ps1 -Mode normal -Target solution
dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore -p:TreatWarningsAsErrors=true
dotnet run --project src/CEI.ReportGenerator.App --configuration Debug --no-build
```

For complete hosted-equivalent verification, run `.\scripts\Test-DependencySecurity.ps1`, then `.\scripts\Restore-LockedDependencies.ps1 -Mode normal -Target all`, strict Debug and Release solution builds and smoke DLLs, and `dotnet build tools/UpdateTemplateTags/UpdateTemplateTags.csproj --configuration Release --no-restore -p:TreatWarningsAsErrors=true`. The utility is compiled, not executed, by the ordinary Build workflow.

## Building a Release

Release packaging is not authorized on `modernization/net10`. M10 installer modernization is suspended; existing MSI/ZIP artifacts must remain preserved, independent production backup/restore is outstanding, and installer lifecycle validation is outstanding. The commands below document future authorized operations only. Do not run them as diagnostics.

```powershell
.\scripts\build-release.ps1
```

Publish output: `artifacts/publish/win-x64/`

Installer output: `artifacts/installer/SPINgen_0.4.0-alpha_x64.msi`

Release output: `artifacts/release/`

`build-release.ps1` is the authoritative future release command. It:

- cleans stale artifact directories
- restores, builds, and optionally smoke-tests the solution
- publishes the current application to `artifacts/publish/win-x64/`
- verifies the published executable version against the source version
- generates a publish `release-manifest.json`
- builds the MSI only from verified publish output
- creates a portable ZIP from the verified publish directory
- writes SHA-256 hashes and a final release manifest

Useful options:

- `.\scripts\build-release.ps1 -SkipInstaller`
- `.\scripts\build-release.ps1 -SkipTests`
- `.\scripts\build-release.ps1 -KeepArtifacts`

These switches are not inherently safe or read-only. Initial cleanup of publish, installer, staging, release, and generated installer paths occurs regardless of `-KeepArtifacts`; `-KeepArtifacts` only suppresses cleanup in the failure handler. It does not preserve pre-existing outputs. `-SkipInstaller` still performs clean, restore, build, test (unless separately skipped), publish, ZIP and manifest generation. `publish-release.ps1` delegates to that same operation and is not a diagnostic command. Existing historical artifacts are distinct from any newly generated outputs.

Deployment guidance: [Deployment](docs/Deployment.md)

## How it works

1. New Project: enter the project name, Cornerstone project number, owner, contract
   manager, and general contractor; select a project folder, the approved CEI Word
   template, and the Special Inspector and Project Manager signature images.
2. A project folder is created with `project.json`, a copy of the template, the signature
   images, and a `Reports` folder. Everything is plain JSON plus files, with no database.
3. New Report: enter the inspection date, weather, locations, inspectors, personnel,
   description of work, drawings reviewed, observations, discrepancies, and photo captions.
4. Generate Report: the app validates the project and report, stores report photos safely,
   fills the approved Word template using Open XML, and writes a preview to
   `Reports\0001\working\preview.docx`.
5. Accept as Final: after review, the preview is promoted to
   `Reports\0001\2026-08-05 Demo Project SPIN Report #1.docx`, the report is marked Final, and the
   project's next report number advances to at least the finalized report number plus one.

Projects can be closed and reopened from the main window; all state is reloaded from disk.

Signatures are managed per-project in the project's `Signatures` folder. When creating or
editing a project you can import signature images (PNG/JPG), refresh the list, and open the
signatures folder from the UI; the Inspector and Project Manager signature targets are
picked with dropdowns.

## Project structure

```text
CEI_Report_Gen/
|-- templates/
|   `-- CEI_Base_Template_Refined.docx
|-- projects/
|-- tools/
|   `-- UpdateTemplateTags/
`-- src/
    |-- CEI.ReportGenerator.Core/
    |-- CEI.ReportGenerator.App/
    |-- CEI.ReportGenerator.SmokeTests/
    |-- CEI.ReportImporter.Core/
    `-- CEI.ReportImporter.App/
```

`projects/` holds app-created project folders and should stay local-only.

A project folder created by the app looks like:

```text
<Project Folder>/
|-- project.json
|-- Template.docx
|-- Signatures/
`-- Reports/
    `-- 0001/
        |-- working/
        |   `-- preview.docx
        |-- report.json
        |-- 2026-08-05 Demo Project SPIN Report #1.docx
        `-- photos/
```

`project.json` stores `folderPath` as `.` and stores project-local assets relative to the
project folder when possible, so a complete project directory can be copied and reopened on
another machine.

## Template placeholders

The approved template (`templates/CEI_Base_Template_Refined.docx`) may use these placeholders:

| Placeholder | Content |
| --- | --- |
| `{project.name}` | Project name |
| `{project.num}` | Cornerstone project number |
| `{project.owner}` | Owner |
| `{project.contract}` | Contract manager |
| `{project.general}` | General contractor |
| `{project.report.num}` | Report number |
| `{project.report.date}` | Inspection date |
| `{project.report.temp}` | Temperature |
| `{project.report.weather}` | Weather |
| `{project.report.location}` | Locations inspected |
| `{project.report.inspector}` | Cornerstone Inspector(s) |
| `{project.report.personnel}` | Personnel on site |
| `{project.report.description}` | Description of work inspected |
| `{project.report.drawing}` | Drawing sheets and sections |
| `{project.report.observations}` | General observations |
| `{project.report.new_discrepancies}` | Discrepancies and direction given |
| `{project.report.old_discrepancies}` | Previous discrepancy corrections |
| `{project.inspector.name}` | Special Inspector name printed under the signature |
| `{project.projectManager.name}` | Project Manager name printed under the signature |
| `{project.report.photos[1].image}` / `{project.report.photos[1].caption}` | Photo 1 image / caption |

More photo slots are cloned automatically from the template's photo table when a report has
more photos than the template provides. Photo table cell borders are suppressed during
generation so inserted photos print without a visible frame. Empty optional fields render as `N/A`.

### Signature content controls

The two reviewer signatures live in Word content controls tagged
`inspection.signature.inspector` and `inspection.signature.projectManager`. The app replaces
those controls' embedded images with the project's chosen signature files. The template must
contain both tags; generation fails at preflight with a clear message if they are missing.
The names printed beneath each signature come from the project's typed inspector and project
manager names, with a file-name-derived fallback for legacy projects. Legacy templates that still
contain static names in that line are rewritten during generation.

### Generation failure behavior

Generation runs through a staged pipeline so failures are reported early and nothing partial
is written:

| Stage | What is checked |
| --- | --- |
| `ValidateProject` | Photos and signature files are present and safe |
| `ValidateReport` | Required fields are filled and photo inputs are supported |
| `ValidateTemplate` | Placeholders, signature controls, and the photo table exist |
| `CopyTemplate` | A temporary document is created without touching the final report |
| `FillTemplate` | Temp-file population, validation, and promotion into preview/final paths |

On failure the app shows a dialog (with copy/open-log actions) and writes
`generation-error.log` in the report folder. Failed drafts never leave a partial `.docx`,
never overwrite the final report, and never consume the report number.

## Smoke tests

```powershell
dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore -p:TreatWarningsAsErrors=true
dotnet src\CEI.ReportGenerator.SmokeTests\bin\Debug\net10.0-windows\CEI.ReportGenerator.SmokeTests.dll
dotnet build CEI_Report_Gen.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true
dotnet src\CEI.ReportGenerator.SmokeTests\bin\Release\net10.0-windows\CEI.ReportGenerator.SmokeTests.dll
```

Set `CEI_KEEP_WORKSPACE=1` to keep the temporary workspace the test uses for inspection.

## Release Troubleshooting

- If you see `SPINgen is currently running`, close the application and retry.
- If artifact cleanup fails, close Explorer windows or processes holding files under `artifacts\`.
- If WiX packaging is unavailable during a future authorized release, consult `docs/Deployment.md`; do not invoke `-SkipInstaller` as a diagnostic operation.
- Windows SmartScreen may warn because current alpha installers are unsigned.
