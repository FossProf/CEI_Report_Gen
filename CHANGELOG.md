# Changelog

## Unreleased

### Reporting

- photo tables render without visible cell borders while preserving captions and layout
- typed Special Inspector and Project Manager names print beneath signatures
- legacy projects fall back to signature-file-derived names until edited

### Templates

- bundled template replaces static signature names with supported placeholders
- legacy templates with static signature-name lines are rewritten during generation
- bundled template photo cells use hidden borders

## 0.4.0-alpha - Historical Import and Temperature Baseline

### Reporting

- automatic current and historical temperature assistance
- persisted project coordinates for explicit temperature/location resolution
- finalization rollback hardening for unsaved-photo edge cases
- pilot workflow polish for numbering, final-mode behavior, and photo handling

### Historical Import

- historical DOCX scan-session model and deterministic parser foundation
- import review and correction workflow
- destination-safe commit engine for importing selected historical reports
- importer staging and contract hardening for real-project testing

### Release

- release metadata advanced to `0.4.0-alpha`
- installer and portable package naming updated for the frozen importer checkpoint
- current release documentation refreshed to point at the new baseline

## 0.3.1-alpha - Documentation and Release Refresh

### Documentation

- initial SPINgen documentation suite added
- quick-start, user, administration, lifecycle, search, release, and troubleshooting guides added
- developer architecture and template-contract references expanded
- documentation index added to the root README

### Process

- documentation-is-code policy established
- documentation updates are now part of the definition of done for user-visible changes

### Release

- release metadata advanced to `0.3.1-alpha`
- installer and release output naming updated for the new checkpoint

## 0.3.0-alpha - Search & Workspace Baseline

### Report Management

- safe report deletion with confirmation
- atomic delete staging
- abandoned-delete cleanup
- corrected final report naming
- natural report-number formatting
- duplicate-SPIN filename prevention

### Search

- project-wide keyword search
- multi-word AND matching
- search across report fields
- status filtering
- weather filtering
- inspection-date filtering
- live search
- search result counts
- search result context snippets
- match-field identification

### Navigation

- Reports workspace
- Search workspace
- shared report grid
- Ctrl+1 / Ctrl+2 workspace switching
- Enter/Escape search navigation
- workspace search-state preservation

### UI/UX

- compact project readiness indicator
- reclaimed report-list space
- CEI-branded workspace controls
- more information-dense ProjectWindow

### Stability

- existing report generation preserved
- schemas unchanged
- regression suite expanded

## 0.2.0-alpha - SPINgen UI Baseline

### Project Management

- project creation and opening
- editable Project Settings after creation
- project-local template and signature storage
- recent project handling
- application preferences and startup reopen behavior

### Reporting

- draft reports and report persistence
- validation and approved weather enforcement
- photo import, storage, and deduplication
- Word generation through Open XML template filling
- preview/final workflow with rollback protection
- report numbering synchronization and manual override handling
- final-report overwrite protection
- finalized naming contract: `YYYY-MM-DD {project name} SPIN Report #{report number}`

### Productivity

- New Report from Selected via `ReportDraftFactory`
- dashboard report counts
- readiness status and validation summary

### User Interface

- conventional Windows menus
- MainWindow -> ProjectWindow shell flow
- application settings window
- project dashboard and reports grid
- status bar and readiness indicators
- CEI visual identity
- Cornerstone branding
- SPINgen application naming

### Deployment

- self-contained Windows publish for `win-x64`
- MSI installer build support
- release runner script for launching the current commit

### Manual Verification Status

- automated baseline passed on August 9, 2026
- manual UI and installer validation remains partially documented
- GUI launch verification from this environment may be limited by sandbox/desktop restrictions

## Version 0.1 Foundation

- Established the first stable end-to-end baseline for project creation, persistence, report editing, validation, preview generation, and finalization.
- Hardened report numbering, preview/final workflow, and failure recovery.
- Stabilized signature handling, photo storage, template validation, and OpenXML generation.
- Added regression coverage for numbering, collisions, rollback behavior, malformed JSON handling, path safety, and repository hygiene.
- Added baseline architecture, schema, and template-contract documentation.
