# SPINgen F0 — Feature Development Foundation and UI Baseline

## Scope and disposition

F0 is a source-inspection and architectural-assessment slice. No XAML, production source, project file, dependency, workflow, script, template or regression test was changed. The feature branch `feature/application-modernization` was created from the accepted modernization commit `ea8f0c07a002996579c928441bd0df556dfc4e87`; `modernization/net10` and `main` remain unchanged. General technical modernization is concluded, M12 is closed with qualifications, M10 remains suspended and M13 remains pending as Production Release Acceptance. Feature preparation does not authorize deployment.

The historical A0 audit remains supporting evidence. Its .NET 8 baseline and historical file counts are not treated as current facts without source reinspection.

## Technical-debt preflight

The 17 issues in [TechnicalDebt.md](TechnicalDebt.md) were reviewed. UI work is directly affected by:

- TD-003: local MSB4184 can block native local verification; hosted verification remains authoritative.
- TD-007: RecentProjectStore path, retention, timestamp, isolation and persistence-failure coverage is limited.
- TD-009: Historical Importer date/lifecycle UAT remains pending; UI changes must retain synthetic UAT coverage.
- TD-010 through TD-013: backup, installer, lifecycle and release gates remain mandatory and are not waived by feature work.
- TD-015: overlapping contract documents require evidence-based reconciliation rather than assumed duplication.

No new evidence-backed debt was established in this assessment. No unrelated debt was resolved or reprioritized.

## Current UI inventory

### Generator application

`src/CEI.ReportGenerator.App/App.xaml` merges five dictionaries in this order: `Colors.xaml`, `Brushes.xaml`, `Typography.xaml`, `Controls.xaml`, and `Icons.xaml`. The Generator has eight Window roots:

1. `MainWindow` — launch, new/open project and recent-project selection.
2. `ApplicationSettingsWindow` — project-root, recent-project and temperature preferences.
3. `ProjectSetupWindow` — project identity, folders, template and signatures.
4. `ProjectWindow` — project readiness, Reports/Search workspaces, grid, actions and status.
5. `NewReportFromExistingConfirmationWindow` — duplicate-report confirmation.
6. `ReportEditorWindow` — report fields, photos, draft save and generation.
7. `GenerationResultWindow` — preview result, open/return/finalize actions.
8. `GenerationErrorDialog` — diagnostics, copy and log-location actions.
No UserControls or custom control subclasses were found.

The Generator owns shared presentation resources and uses WPF implicit styles plus explicit `StaticResource` references. The current dictionaries contain 22 literal colors, 22 brush objects, typography styles, shared control templates and 18 vendored Bootstrap geometry resources. A source scan found no `DynamicResource` references. The current Generator palette and brush roles are documented in [UI Design System](UI-Design-System.md).

### Historical Importer application

`src/CEI.ReportImporter.App/App.xaml` has an empty application resource dictionary and starts `MainWindow.xaml` directly. The Importer has one WPF Window combining source-folder selection, destination-project selection, scan controls, filters, a results grid, review metadata, editable fields, source-document opening, ready/exclude/reset actions and import/cancel controls. It uses Windows Forms folder dialogs from code-behind. It does not consume Generator dictionaries or shared semantic brushes.

### Resource ownership and loading

Generator resources are application-owned and merge before any Window is constructed. Brushes and styles depend on earlier dictionaries through static lookups. Code-behind also resolves and assigns readiness brushes in `ProjectWindow`; those local assignments would need explicit refresh or dynamic references for live theme changes. Importer resources are application-local and currently platform-default plus literal values.

Observed source facts include 22 color definitions, 22 brush definitions, 75 control-dictionary static references, 8 typography static references, 2 icon static references and no dynamic resource references. These are current source counts, not visual-quality scores.

## Current workflow assessment

- **Launch/project selection:** Generator opens its main window, loads settings and recent projects, and offers new/open workflows. Importer opens directly to its scan/review window.
- **Project creation:** Setup collects identity, project root, template and signatures; Core owns validation and persistence.
- **Workspace:** `ProjectWindow` combines readiness summary, report grid, Search workspace and action menus. The shared grid supports search and report matches.
- **Report editor:** `ReportEditorWindow` presents date and report fields, observations, discrepancy fields and a photo list with add/remove/reorder/caption controls.
- **Preview/finalization:** Generation result and error windows expose preview, finalization and diagnostics while Core owns staged output and rollback behavior.
- **Settings/recent projects:** `ApplicationSettingsStore` uses `%LOCALAPPDATA%\\SPINgen\\settings.json` with legacy fallback; `RecentProjectStore` uses `%APPDATA%\\CEIReportGenerator\\recent-projects.json`.
- **Historical Importer:** The single Window combines scan, review, correction, destination selection, import and cancellation. Active-import close protection is source-implemented but interactive lifecycle UAT remains pending.

### Source-established usability findings

These are source-based findings, not claims of observed visual defects:

1. Generator benefits from a shared semantic resource system, but all theme-sensitive consumers use static lookups and some readiness colors are assigned imperatively.
2. Importer presentation is visually and architecturally separate: literal `DimGray`, panel, border and warning colors repeat in one large Window with no shared resource dictionary.
3. Generator has repeated local ComboBox padding and diagnostic-dialog typography; these are consistency opportunities, not confirmed defects.
4. Importer has a large minimum window (`1280x760`) and dense review grid/detail layout; resizing, DPI, keyboard traversal and accessibility require interactive verification.
5. System dialogs and native control templates are platform-owned and cannot be assessed completely from repository XAML.

Potential concerns requiring interactive UAT include high-DPI scaling, keyboard focus visibility, screen-reader order, calendar and ComboBox popup contrast, disabled states, text truncation, resize behavior and mixed palettes in already-open windows. Subjective preferences such as exact accent colors or navigation style are not defects and remain design decisions.

## A0 comparison and A1 status

A0 proposed an additive four-color semantic-token pilot using current resolved values and explicitly deferred consumer migration, theme selection, Importer changes and live switching. No A1 implementation was found in the current feature baseline: the proposed `TextPrimaryColor`, `TextSecondaryColor`, `ActionPrimaryColor` and `TextOnActionPrimaryColor` additions are absent, and no theme loader or palette selector exists. The current source still has the A0 resource structure, with the Importer remaining separate.

The A0 historical audit's .NET 8, 51-section and 785-line observations are historical. Current modernization evidence is the .NET 10 source and hosted 118-section/2,756-assertion baseline.

## Theme architecture assessment

The Generator is a good candidate for an additive semantic-token pilot, but not for an immediate live theme switch. A safe architecture would:

- retain existing public brush keys and merge order;
- add semantic color tokens first, with exact current values;
- map existing brushes to tokens only after parity verification;
- migrate consumers incrementally, preserving styles and geometry;
- use dynamic resources only for theme-sensitive properties when live switching is actually authorized;
- refresh code-assigned readiness values or bind them to resource-aware properties;
- load one complete palette before dependent windows are constructed for startup selection;
- persist only a validated preference in application settings, never in project/report JSON;
- test Generator and Importer participation separately rather than assuming shared ownership.

Exploratory concepts—Classic, Graphite, Blueprint and Industrial—are not palette selections. No final colors, theme dictionaries, dependencies or runtime switching are authorized by F0. Contrast calculations and high-contrast behavior require rendered, interactive verification before any palette approval.

## Protected application contracts

UI work must not alter project or report JSON contracts, project directory layout, positive report numbering, `Reports\\NNNN` storage conventions, invariant `YYYY-MM-DD` issued filenames, template placeholder/signature processing, draft generation, preview/finalization staging, photo normalization/embedding, historical import semantics, search behavior, settings persistence, RecentProjectStore behavior or existing issued documents. Presentation changes belong in App and resources; validation, persistence, numbering, generation and importer commit rules remain in Core services.

## Future feature compatibility boundaries

- **F3 Independent Field Notes:** Use project-scoped, independently identified and persisted notes with optional report association. Notes must be fully useful without AI and must not alter report persistence until separately designed.
- **F4 Project Document Management:** Add a project-scoped library for PDFs, drawings, specifications, RFIs and submittals with revision identity and future search references. Do not overload report photos or templates.
- **F5 Dynamic Report Filenames:** Add deterministic validated tokens and project preferences while preserving existing issued filenames and the default `YYYY-MM-DD` convention. Never change internal report identifiers or directory layout.
- **F6 Optional Local AI Toolkit:** Keep AI optional, project-scoped and user-reviewed. AI may propose extraction or narrative assistance but may not autonomously finalize, issue or mutate reports. SPINgen remains authoritative for persistence and deterministic DOCX generation.

These are compatibility assessments, not implementation designs or authorizations.

## Product-owner roadmap established after the F0 source assessment

The following roadmap records newly established product direction from product-owner
discussions. It is distinct from the source findings and compatibility assessments
above; it does not claim that any of these future capabilities already exist.

| Future feature | Direction |
|---|---|
| F0 | Feature Development Foundation. |
| F1 | Application Shell, UI/UX Modernization and Overview Dashboard. The future dashboard may be customizable and theme-compatible, with registered widget identifiers, configurable visibility, future position/size preferences, persistent preferences, asynchronous refresh, offline/disconnected states, internal navigation and external website navigation. Proposed widgets are active projects, recent projects, draft reports, recently issued reports, field notes, recent documents, weather, Outlook email, Outlook Calendar, quick tools and custom website shortcuts. Basic website shortcuts belong in F1; authenticated connectors belong in F8. |
| F2 | Themes and Appearance Customization, including separately authorized runtime switching and preference persistence. |
| F3 | Historical Importer Integration while retaining the standalone Importer until integrated behavior is verified. |
| F4 | Template Wizard and Library. |
| F5 | Independent Field Notes. |
| F6 | Project Document Management. |
| F7 | Dynamic Report Filenames. |
| F8 | External Connectors and Widgets. Website shortcuts are Level 1; optional authenticated widgets are Level 2; optional embedded viewers and project-specific integration are Level 3. Future authenticated work may evaluate Microsoft Graph, MSAL, delegated read-only permissions, secure token storage and optional WebView2 rendering, but corporate authorization remains unverified and SPINgen must work without connectivity. |
| F9 | Optional Local AI Toolkit Integration. |

Dashboard widget implementation, Importer integration, template-wizard implementation,
external authentication and AI integration are not part of this slice.

## Proposed implementation slices

| Slice | Objective and benefit | Expected scope/dependencies | Debt, regression and UAT | Acceptance |
|---|---|---|---|---|
| A1.1 semantic resource foundation | Add four additive compatibility tokens and map the three existing semantic brushes to them, preserving current resolved values. | Generator `Resources/Colors.xaml` and `Brushes.xaml`; preserve keys and merge order. | Recheck TD-003; no business contracts; strict builds/smoke and exact resource parity. No interactive UAT is mandatory because rendered consumers are unchanged. | Exactly four additions, exactly three mappings, no removals or consumer changes, hosted baseline preserved. **Implemented in F1.1.** |
| A1.2 consumer migration | Incrementally replace remaining literal and imperative theme-sensitive consumers. | Targeted Generator views/code-behind; no Core changes. | Recheck TD-007 for settings surfaces and TD-009 for Importer boundary; Debug/Release and focused UI UAT. | No mixed palette, preserved keyboard/focus behavior and zero regression changes. |
| A3 consumer migration | Incrementally replace literals and imperative theme-sensitive assignments. | Targeted Generator views/code-behind; no Core changes. | Recheck TD-007 for settings surfaces and TD-009 for Importer boundary; Debug/Release and focused UI UAT. | No mixed palette, preserved keyboard/focus behavior and zero regression changes. |
| A4 alternative palette | Introduce one reviewed startup palette after role parity. | New Generator palette dictionary; no final palette chosen in F0. | Contrast and high-DPI UAT; no Importer assumption. | Product-owner visual approval, accessibility checks and rollback to Classic. |
| A5 runtime switching | Swap complete palette for already-open windows only if required. | Resource replacement, window refresh strategy and preference validation. | Revisit settings debt and TD-007; interactive switch-twice test. | No stale brushes, persisted preference round-trip and no project/report changes. |
| A6 theme preference persistence | Persist validated theme choice in application settings. | `ApplicationSettings` and store only after separate authorization. | Settings migration and isolated profile UAT; do not touch project JSON. | Missing/invalid values default safely and legacy settings remain readable. |
| A7 workflow/layout refinement | Address specific source-supported clutter or discoverability findings. | Small named views only; no speculative shell rewrite. | Source finding plus interactive UAT at supported DPI; preserve all protected contracts. | Product owner approves tangible workflow improvement with regression evidence. |

### F1.1 implementation disposition

F1.1 combines the previously proposed A1 token addition and A2 brush mapping into
one additive, narrow and reversible semantic resource foundation. The four tokens
are compatibility tokens, not final alternative-theme colors. Consumer migration,
semantic action foregrounds, alternative palettes, runtime switching, preference
persistence, shell/navigation work, dashboard implementation and basic website
widgets remain separately authorized future slices. Runtime switching must be
testable without persistence, and persistence requires its own acceptance criteria.

## Verification and limitations

Independently verified in this slice: repository identity, accepted source commit, current branch creation from the accepted commit, source inventory, current XAML/resource counts, settings paths from source, absence of A1 token keys, absence of DynamicResource references, and the existing technical-debt register. Historical A0 build/smoke results and product-owner UAT are reported evidence, not independently repeated here. No application was launched, no visual rendering, screen-reader, DPI or keyboard test was performed, and no native build was repeated due the established MSB4184 restriction.

The branch contains documentation only. Existing 12 locks, the artifact preservation manifest, `modernization/net10`, `main`, tags, release artifacts and TB1 artifacts remain unchanged. Hosted verification of this documentation commit is expected through the ordinary push workflow; no workflow changes are permitted.
