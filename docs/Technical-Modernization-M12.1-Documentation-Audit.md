# M12.1 — Documentation Audit and Reconciliation Assessment

## Result and baseline

**PARTIAL — assessment complete; no documentation corrections made.**

- Branch: `modernization/net10`
- Starting commit: `1770ee458209b0063b4f24578a7d1fd6bf9aaab5`
- Latest independently verified hosted Build: **121, success**
- Observed smoke output: **118 sections, 2,756 assertions**
- Accepted prior baseline: 2,756 assertions after M11.6.2
- The synthetic advisory fixture remains suspended and is not represented as completed.

## Documentation inventory

The repository contains active user/developer documentation, release/history records, and modernization evidence. Historical records are evidence of their slice and must not be rewritten as current operating guidance.

| Group | Documents | Audience/status | Disposition |
|---|---|---|---|
| Active entry points | `README.md`, `docs/README.md`, `docs/QuickStart.md`, `docs/UserGuide.md`, `docs/Deployment.md`, `docs/Troubleshooting.md` | Operators and developers; active | Reconcile SDK, target framework, build, release-state and backup wording in M12.2 |
| Active architecture/contracts | `docs/Architecture.md`, `docs/DeveloperArchitecture.md`, `docs/ProjectStructure.md`, `docs/ProjectAdministration.md`, `docs/ReportLifecycle.md`, `docs/Project- and report schema files`, `docs/Template*.md`, `docs/SearchGuide.md` | Developers/operators; active | Reconcile against source and current storage behavior |
| Release guidance | `docs/ReleaseGuide.md`, `docs/releases/*.md`, `CHANGELOG.md`, `docs/Changelog.md` | Release maintainers; mixed active/historical | Mark historical releases and distinguish source metadata from released artifacts |
| Modernization evidence | `docs/Technical-Modernization-*.md`, including M0–M11.6.2 records | Technical reviewers; historical evidence | Retain unchanged; add an index/status map in M12.2 |
| Design/roadmaps | `docs/UI-Design-System.md`, `docs/UI-Modernization-A0-Audit.md`, `docs/HistoricalImporterRoadmap.md` | Product/design planning; mixed current/planned | Mark planned and deferred capabilities explicitly |
| Verification baseline | `docs/verification/Release-Artifact-Preservation-Baseline.json` | Maintainers; prospective preservation manifest | Retain; do not describe as a recovered complete historical baseline |
| Fixture guidance | `tools/DependencyAuditVerification/README.md` | Developers; suspended development fixture | Mark suspended and not release evidence |

## Current authoritative technical facts

### Architecture and storage

The six projects are `CEI.ReportGenerator.App`, `CEI.ReportGenerator.Core`, `CEI.ReportGenerator.SmokeTests`, `CEI.ReportImporter.App`, `CEI.ReportImporter.Core`, and `UpdateTemplateTags`. The App projects provide WPF/Windows Forms entry points; Core projects own report, project, image, template and historical-import services; SmokeTests is the executable regression harness; UpdateTemplateTags is a standalone utility. Project/report JSON, stored photos, signatures, previews and final DOCX files are managed beneath the selected project folder through `ProjectLayout`, while application settings and the recent-project list use separate per-user application-data locations. The current RecentProjectStore public API retains its default ApplicationData path and has internal explicit-path test operations.

Report generation validates project/report/template inputs, normalizes photographs through `ImageNormalizer`, fills the Word template, writes a preview, and finalization persists report metadata and the issued DOCX. Historical import stages source documents, validates metadata, commits report data and preserves source documents. These are implemented behaviors; roadmap notes for project document management, themes and AI integration are not current features.

### Development and CI

The repository pins SDK `10.0.405` with `latestPatch`; projects target `net10.0-windows`. Nullable and implicit usings are enabled in `src/Directory.Build.props`; no repository-wide explicit C# language version, deterministic/path-map policy, or publish trimming policy is documented as a permanent setting. Build provisions the pinned SDK, audits dependencies, restores locked normal assets, builds Debug and Release with `TreatWarningsAsErrors=true`, runs both smoke configurations, and builds UpdateTemplateTags Release without executing it. Existing checkout credentials are disabled and workflow permissions are read-only. Release Build behavior and installer production remain separate from the ordinary Build.

### Dependencies and locks

Central Package Management is active. Six normal and six `win-x64` lock files are committed. Native NuGet locked restore, repository inventory/hash checks and vulnerability auditing are distinct controls. The synthetic advisory fixture under `tools/DependencyAuditVerification` is suspended and its integrated matrix is not complete evidence. Current hosted Build 121 provides legitimate audit and locked-restore evidence.

### Regression evidence

Hosted Build 121 observed 118 smoke sections and 2,756 assertions. This is execution evidence, not code-coverage percentage. It includes culture-independent filenames, date formatting/parsing, weather request culture behavior, importer lifecycle protection, EXIF normalization and RecentProjectStore isolation. Negative mutation controls remain unexecuted. User acceptance testing and historical importer UAT are separate evidence classes and are not implied by smoke assertions.

## EXIF and RecentProjectStore qualifications

M11.6.1b has permanent standalone orientations 1–8 coverage plus ReportStore persistence and DOCX image-embedding smoke coverage, but the documentation should retain its qualifications: transformed metadata verification is limited, valid JPEG-without-EXIF identity coverage and complete orientation-specific DOCX association/dimension or caption mapping are not fully demonstrated, and mutation controls were not executed.

M11.6.2 preserves the public RecentProjectStore API and default ApplicationData path while adding internal explicit-path operations for tests. Fifteen assertions were added. Residual gaps are absolute-path validation, broader invalid-project pruning, full retention-clamping boundaries, exact timestamp assertions, byte-level cross-store checks, broad persistence-failure matching, and unexecuted mutation controls.

## Documentation discrepancy register

| ID | Severity | Location | Discrepancy and factual position | Proposed disposition |
|---|---|---|---|---|
| D-01 | Major | README/QuickStart/developer prerequisites | Some guidance may still describe .NET 8/9-era development while the pinned SDK is .NET 10 and applications target `net10.0-windows`. | Reconcile active prerequisites and commands in M12.2. |
| D-02 | Major | Architecture/project structure guides | Architecture descriptions need explicit six-project inventory and current service ownership. | Update one authoritative architecture guide; cross-link others. |
| D-03 | Major | ReleaseGuide/Deployment | Historical installer and portable artifacts are not equivalent to a current release; M10 installer modernization/licensing remains suspended. | Mark historical artifacts and unresolved release gates. |
| D-04 | Major | dependency/build guidance | Native locking, inventory checks, vulnerability audit and suspended synthetic advisory verification can be conflated. | Add one dependency-control explanation. |
| D-05 | Major | regression/modernization records | Assertion totals are evidence, not code coverage; current observed total is 2,756 and section count is 118. | Add an authoritative verification summary while retaining historical records. |
| D-06 | Minor | EXIF records | M11.6.1b qualifications are easy to lose when reading later records. | Preserve limitations in the M12.2 verification summary. |
| D-07 | Minor | RecentProjectStore records | New internal test-path mechanism and residual limitations are not summarized in active developer guidance. | Add a concise storage-testing note. |
| D-08 | Historical | M0–M11 implementation records | Older slice outcomes and limitations are accurate for their commits but superseded by later hosted evidence. | Retain unchanged and label historical in an index. |
| D-09 | Historical | `docs/releases/*.md`, changelogs | Release notes describe historical versions, not the current modernization branch state. | Retain; distinguish source metadata from released artifacts. |
| D-10 | Critical gate risk | Release/backup guidance | Independent production backup/restore, installer lifecycle validation and release acceptance remain outstanding. | Do not waive; keep as explicit closeout gates. |

Counts: **0 critical factual documentation errors established**, **5 major**, **2 minor**, **2 historical classification findings**, and **1 release-gate risk**.

## Deferred verification register

| Item | Status/evidence | Missing evidence and impact | Recommended disposition / product-owner decision |
|---|---|---|---|
| Synthetic advisory matrix | Suspended; protocol fixture retained, integrated matrix incomplete | No six-case integrated native matrix; security release evidence gap | Decide whether to authorize hosted execution before release |
| Build/publish reproducibility | M11.5.3 PARTIAL; local MSB4184 documented | No current cross-path byte comparison | Authorize a permitted Windows assessment if reproducibility is a release requirement |
| Local MSB4184 | Reproduced during local restore/build | Local native verification unavailable; hosted Build succeeds | Treat as environment limitation; no production workaround |
| EXIF limitations | Hosted smoke passed; qualifications above | Full association/dimension/oracle mutation evidence incomplete | Accept current risk or authorize focused follow-up |
| RecentProjectStore limitations | Hosted smoke passed; residual gaps above | Mutation and boundary breadth incomplete | Accept current risk or authorize targeted follow-up |
| Negative mutation controls | Unexecuted | Regression sensitivity not mutation-proven | Product owner decides whether required for release |
| Historical importer date/lifecycle UAT | Separate UAT evidence, not smoke evidence | User acceptance record is not a hosted build result | Obtain product-owner UAT sign-off |
| Independent production backup/restore | Deferred in M0.2 | Recovery of live data/settings unverified | Product owner must approve destination and execute backup |
| Installer technology/licensing | M10 suspended | No accepted installer technology or license decision | Product owner decides installer path and licensing |
| Installer lifecycle validation | Not executed | Upgrade/downgrade/repair/uninstall behavior unknown | Release gate remains open |
| Production release acceptance | Not authorized | No final production-data, backup, installer and UAT acceptance package | Do not declare release-ready |

## Proposed documentation structure

Retain all historical implementation and release records unchanged. Correct the active README, QuickStart, DevelopmentGuidelines, Deployment/ReleaseGuide, Architecture/DeveloperArchitecture and storage/regression guidance. Consolidate current facts into a single authoritative modernization status/verification summary rather than duplicating claims across every historical slice. Mark roadmaps and release notes as planned or historical where appropriate. Do not delete or move files.

### Exact proposed M12.2 file list

1. `README.md`
2. `docs/README.md`
3. `docs/QuickStart.md`
4. `docs/DevelopmentGuidelines.md`
5. `docs/Architecture.md`
6. `docs/DeveloperArchitecture.md`
7. `docs/Deployment.md`
8. `docs/ReleaseGuide.md`
9. `docs/ProjectStructure.md`
10. `docs/Technical-Modernization-M12.2-Documentation-Reconciliation.md`

M12.2 should not modify source, workflows, dependencies, locks, templates or release artifacts.

## Recommended M12.3 closeout scope

M12.3 should publish a concise modernization closeout/status document only after product-owner decisions on advisory verification, backup/restore, installer technology/licensing, installer lifecycle validation and historical importer UAT are recorded. It should link the accepted hosted Build, current regression totals, artifact-preservation manifest, known limitations and explicit open release gates. It must not silently waive deferred evidence or reclassify historical records as current.

## Preservation checks

The current repository contains six normal and six RID lock files. A fresh comparison against `docs/verification/Release-Artifact-Preservation-Baseline.json` reports **476 expected, 476 actual, 0 missing, 0 unexpected, 0 size mismatches and 0 SHA-256 mismatches**. The manifest is prospective and scope-limited; it is not a complete recovered historical artifact baseline.

