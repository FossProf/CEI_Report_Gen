# Project Structure

This guide describes the repository layout and the on-disk structure of runtime SPINgen projects.

## Repository Structure

```text
CEI_Report_Gen/
|-- CHANGELOG.md
|-- CEI_Report_Gen.sln
|-- README.md
|-- assets/
|-- docs/
|-- projects/
|   `-- .gitkeep
|-- scripts/
|-- src/
|   |-- CEI.ReportGenerator.App/
|   |-- CEI.ReportGenerator.Core/
|   |-- CEI.ReportGenerator.SmokeTests/
|   |-- CEI.ReportImporter.Core/
|   `-- CEI.ReportImporter.App/
|-- templates/
|   `-- CEI_Base_Template_Refined.docx
`-- tools/
    `-- UpdateTemplateTags/
```

The solution contains the five `src` projects above. `tools/UpdateTemplateTags` is a standalone utility and is not a solution member.

## Project Data Root

By default, SPINgen stores user projects under:

`%USERPROFILE%\\Documents\\SPINgen\\Projects\\`

The repository `projects\\` folder exists for local development convenience and is ignored by Git as user data.

## Single Project Layout

```text
<Project Folder>/
|-- project.json
|-- Template.docx
|-- Signatures/
|   |-- Inspector.png
|   `-- Manager.png
`-- Reports/
    |-- 0001/
    |   |-- report.json
    |   |-- working/
    |   |   `-- preview.docx
    |   |-- photos/
    |   `-- 2026-08-08 Demo Project SPIN Report #1.docx
    `-- 0002/
```

## Folder Responsibilities

- `project.json`
  Stores project-level metadata and numbering state.

- `Template.docx`
  Stores the project-local working copy of the approved template.

- `Signatures\\`
  Stores project-local inspector and project manager signature assets.

- `Reports\\0001\\report.json`
  Stores the persisted draft/final report fields.

- `Reports\\0001\\working\\preview.docx`
  Stores the current preview document.

- `Reports\\0001\\photos\\`
  Stores project-local copies of report photos.

- `Reports\\0001\\{final docx}`
  Stores the finalized report document.

## Data Ownership Rule

SPINgen runtime data lives in project folders, not in the installation directory and not in source-controlled repository content.

That separation protects:

- uninstall behavior
- project portability
- Git hygiene
- field data retention

## Exact storage paths and responsibilities

- Default project root: `%USERPROFILE%\\Documents\\SPINgen\\Projects\\`; the user may configure a different absolute project root in application settings.
- Project metadata: `<project root>\\<project folder>\\project.json`.
- Project template: `<project folder>\\Template.docx`.
- Signatures: `<project folder>\\Signatures\\`.
- Report metadata: `<project folder>\\Reports\\NNNN\\report.json`, where `NNNN` is the internal four-digit storage directory; report numbering and directory layout are separate from the final filename.
- Photos and attachments: `<project folder>\\Reports\\NNNN\\photos\\`.
- Working previews: `<project folder>\\Reports\\NNNN\\working\\preview.docx`.
- Issued/final documents: `<project folder>\\Reports\\NNNN\\YYYY-MM-DD {project name} SPIN Report #{number}.docx`.
- Archive location: there is no separate archive directory in the current layout; finalized documents remain in their numbered report directory.
- Historical import metadata: `<project folder>\\Reports\\NNNN\\import-metadata.json` with source filename, source path at import, source SHA-256, parser profile and warnings.
- Preserved historical source documents: no project-local copy is currently made; the original `.docx` remains at its selected source path and is referenced by import metadata.
- Current application settings: `%LOCALAPPDATA%\\SPINgen\\settings.json`.
- Legacy application settings: `%LOCALAPPDATA%\\CEI Report Generator\\settings.json`, read only when the current settings file is absent.
- Recent-project storage: `%APPDATA%\\CEIReportGenerator\\recent-projects.json`.

Project-local data and per-user application storage are distinct. Do not access real user data when validating these paths.
## Current six-project solution

The active solution inventory is `CEI.ReportGenerator.App`, `CEI.ReportGenerator.Core`, `CEI.ReportGenerator.SmokeTests`, `CEI.ReportImporter.App`, `CEI.ReportImporter.Core`, and `tools/UpdateTemplateTags`. Historical modernization records and release notes are evidence documents, not additional projects or active build targets.
