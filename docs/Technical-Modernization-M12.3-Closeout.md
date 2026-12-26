# SPINgen — M12.3 Modernization Closeout and Release Readiness Register

## Closeout status

**M12.3: accepted with qualifications. M12: closed with qualifications. General technical modernization: concluded.** M10 remains suspended, M13 remains pending, and production release is not accepted or authorized. This record was prepared on `modernization/net10` from clean commit `f15e4b259332e767a466d82b731c166d334bcb67`. Hosted Build 125 is successful. The accepted hosted regression baseline is 118 sections and 2,756 assertions. Those assertions are execution evidence, not a code-coverage percentage.

Historical implementation records are preserved unchanged. This record consolidates their dispositions and does not convert qualified acceptance, source inspection, smoke execution or technical review into production release acceptance.

## Modernization objective and current baseline

The modernization objective was to move the six existing build targets to the supported .NET 10 Windows baseline, remediate package and OpenXML compatibility risks, establish locked dependency and vulnerability controls, strengthen CI security and regression execution, preserve existing release artifacts, and reconcile the active documentation without changing application contracts unnecessarily.

Current technical baseline:

- Five projects are solution members: `CEI.ReportGenerator.App`, `CEI.ReportGenerator.Core`, `CEI.ReportGenerator.SmokeTests`, `CEI.ReportImporter.App`, and `CEI.ReportImporter.Core`. `tools/UpdateTemplateTags` is a standalone sixth target.
- All six targets use `net10.0-windows`; the two App projects are WPF applications, and the importer App also enables Windows Forms for folder dialogs.
- `global.json` selects stable SDK `10.0.405` with `latestPatch` and prerelease disabled.
- Central Package Management is enabled in `src/Directory.Packages.props`. Direct versions are `DocumentFormat.OpenXml` 3.5.1, `System.Drawing.Common` 10.0.16 and `System.IO.Packaging` 10.0.16. Relevant transitive assets include `DocumentFormat.OpenXml.Framework` 3.5.1 (with a lower Packaging edge resolved under the direct constraint) and `Microsoft.Win32.SystemEvents` 10.0.16.
- Six normal and six `win-x64` `packages.lock.json` files are committed. Locked restore, lock inventory/hash checks and NuGet audit are separate controls.
- The audit script covers normal and RID graphs, uses `NuGetAuditMode=all`, fails on NU1900/NU1903/NU1904/NU1905 and treats low/moderate advisory results according to the documented policy. The synthetic advisory fixture is suspended and incomplete.
- GitHub Actions uses immutable pins: checkout v7.0.1, setup-dotnet v6.1.0 and upload-artifact v7.0.2. Workflows grant `contents: read`; checkout uses `persist-credentials: false`.
- The ordinary Build enforces `TreatWarningsAsErrors=true`, locked restore, Debug and Release solution builds/smoke tests, and standalone utility Release compilation. No explicit LangVersion, PathMap or permanent byte-reproducibility policy was adopted.

## Completed improvements

M1 through M9 established the package remediation, SDK/CI alignment, compatibility coverage, configuration-specific smoke invocation, .NET 10 migration, System.Drawing and Packaging modernization, OpenXML modernization, central package management, dependency locking, audit integration, CI security hardening and regression workflow. M11 added shared compiler/analyzer standards, culture-safe formatting, historical date compatibility corrections, importer close protection, targeted analyzer enforcement, lock/audit hardening, EXIF coverage and RecentProjectStore isolation coverage. M12 reconciled active guidance and recorded the remaining limitations without changing runtime behavior.

## Milestone disposition register

| Milestone | Objective and evidence | Disposition | Qualifications and release impact |
|---|---|---|---|
| M0 | Baseline audit of frameworks, dependencies, build, CI, installer and recovery; M0.1/M0.2 records establish tag/branch and recovery guidance. | Accepted with qualifications | Independent production/artifact backup and restore were deferred; no release gate waived. |
| M1 | System.IO.Packaging package remediation and isolated verification. | Accepted | .NET lifecycle and interactive/installed-app testing remained outside scope. |
| M2 | SDK 10.0.405 pinning, CI provisioning and .NET 8-to-10 runtime alignment. | Accepted | SDK servicing and host availability remain operational considerations. |
| M3 | Compatibility regression coverage and disposable synthetic fixtures. | Accepted | Automated coverage does not establish Word rendering, arbitrary templates or user acceptance. |
| M4 | Configuration-specific smoke DLL selection in release script. | Accepted | Packaging and deployment remained outside scope. |
| M5 | Atomic migration of all six targets to `net10.0-windows`. | Accepted with qualifications | Interactive Generator/Importer verification was not completed in the implementation record. |
| M6 | System.Drawing.Common modernization. | Accepted | EXIF and image integration limitations remain in the debt register. |
| M7 | OpenXML and System.IO.Packaging modernization and nullable compatibility. | Accepted | Malformed-document protections are automated; real Word rendering remains unverified. |
| M8 | Dependency constraint reconciliation. | Accepted | Direct constraints and transitive graph behavior are documented; no package refresh is authorized here. |
| M9 | Actions version modernization, workflow security, dependency auditing and CI regression reconciliation. | Accepted | Synthetic advisory matrix remains suspended. |
| M10 | Installer audit, licensing assessment and migration options. | **Suspended** | Do not resume without product-owner licensing/technology decisions and release authorization. |
| M11 | Compiler/analyzer standards, culture contracts, importer protections, locking/reproducibility and regression completion. | Closed with qualifications | EXIF, RecentProjectStore, reproducibility, advisory fixture and interactive UAT limitations remain. |
| M12 | Documentation audit, reconciliation and closeout. | Documentation closeout | Does not constitute release acceptance. |
| M13 | Production Release Acceptance. | **Pending** | M13 is a release-acceptance milestone, not feature development. Future UI/UX, themes, field notes, project documents, filename configuration and AI remain separate feature initiatives. |

## Current architecture

The Generator App orchestrates WPF UI and delegates persistence, validation, numbering, photo normalization and Word generation to Core. `ProjectStore`, `ReportStore`, `JsonStore`, `ProjectLayout`, `TemplateValidator`, `TemplateFiller`, `ReportGenerator` and `SignatureStore` define the protected deterministic contracts. The Word pipeline validates the project/report/template, stages a working DOCX, fills OpenXML placeholders and media, writes `Reports\\NNNN\\working\\preview.docx`, then stages and promotes the issued document after finalization.

The Historical Importer discovers `.docx` files, parses them deterministically, exposes confidence/provenance and warnings, wraps results in an editable review session, validates corrected items, selects a destination project, commits selected items through `HistoricalImportCommitEngine`, records `report.json` and `import-metadata.json`, supports cancellation and protects the window from closing during an active operation. Import metadata records the original source path and SHA-256; the source document is not copied into the project by the current service.

Project-local storage and per-user settings are distinct. The authoritative paths and responsibilities are in [Project Structure](ProjectStructure.md#exact-storage-paths-and-responsibilities); active build and regression guidance is in [Development Guidelines](DevelopmentGuidelines.md#authoritative-verification-and-build-policy).

## Regression and verification baseline

Independently inspected hosted Build 124 completed dependency audit, locked restore, strict Debug build, Debug smoke, strict Release build, Release smoke and standalone utility compilation. Logs independently inspected for Build 124 show `Assertions passed: 2756`, `ALL SMOKE TESTS PASSED` for both configurations, and zero warnings/errors on the builds. This is hosted native execution evidence. It is distinct from source inspection, prior reported results, interactive user acceptance and production validation. The historical A0 baseline was 785 success lines; later records distinguish console/assertion totals from sections. No percentage code coverage is claimed.

## Engineering debt register

| ID | Existing evidence | Missing evidence / impact | Recommended disposition and authority | Release impact |
|---|---|---|---|---|
| D-01 Synthetic advisory verification | Production audit is active and hosted audit passes. Fixture evaluator controls exist. | Complete native synthetic severity matrix is suspended; advisory-source cases are not release evidence. | Provide an isolated permitted fixture environment or formally retire the fixture; product owner and technical reviewer must accept the decision. | Release-blocking until explicitly accepted or removed from the gate. |
| D-02 Reproducibility | SDK pin, locks, action pins and manifests exist. | Controlled native experiments did not establish byte-identical binaries; no PathMap/repro policy. | Define a separate reproducibility experiment/policy if needed; technical owner. | Maintenance debt; release artifact identity still requires manifest/hash review. |
| D-03 Local MSB4184 | Reproduced Windows SDK lookup restriction in the managed local environment; hosted build succeeds. | No evidence of a production defect. | Use hosted Windows verification or repair the local environment; technical owner. | Not itself a release gate. |
| D-04 EXIF | Permanent standalone EXIF regression coverage exists. | Limited transformed metadata checks; no separate valid JPEG-without-EXIF test; incomplete exact association, dimensions/quadrants and mutation controls. | Add targeted tests and visual/integration review under a future authorized slice; technical owner. | Release qualification for image-heavy workflows. |
| D-05 RecentProjectStore | Fifteen assertions cover explicit-path load/record/remove and isolation. | No explicit absolute-path validation; incomplete invalid-project pruning, retention clamp, timestamp, byte-level isolation and persistence-failure assertions; mutation controls unexecuted. | Expand isolated tests and review persistence failures; technical owner. | Release qualification for recent-project behavior. |

No item is silently waived. The product owner and technical reviewer retain acceptance authority for release-impacting qualifications.

## User acceptance testing register

The following are product-owner reported results, not independently observed execution: M5 Generator UAT passed application launch, main window, synthetic project creation, draft report generation, Word preview, photo attachment/preview, project reopening and clean shutdown. M5 Historical Importer UAT passed application launch, main window and clean shutdown; synthetic scanning was **NOT TESTED**. M11 date-format UAT is recorded as **PASS 10/10**; UAT-M11-001 was closed after product-owner confirmation of successful shutdown. These results are retained and are not invalidated by earlier implementation records that predated the acceptance report.

Still pending are Historical Importer date UAT, Historical Importer lifecycle UAT, installer lifecycle UAT and comprehensive production release acceptance. The remaining synthetic scenarios are the historical ISO/slash/fallback/conflict/correction/import/preservation cases, active-import close/cancel protection and clean-machine install/upgrade/repair/uninstall/second-user checks. Automated smoke assertions and source inspection remain distinct evidence classes.

## Production backup and preservation

The repository contains historical installed/release evidence and the 476-file prospective preservation manifest. Fresh comparison in this slice reports **476 expected, 476 actual, 0 missing, 0 unexpected, 0 size mismatches and 0 SHA-256 mismatches** against `docs/verification/Release-Artifact-Preservation-Baseline.json`. Historical limitations remain: the recovered manifest notes that a complete historical 476-file manifest was not originally recovered and the ZIP covers the 470-file publish directory rather than installer/symbol/release metadata files.

No independent production backup or restore verification has been completed, and no production data was accessed. Before deployment, preserve default and custom project roots, project metadata, drafts and issued reports, templates, signatures, photographs, external historical source DOCX files, current and legacy application settings, RecentProjectStore, the installed application and all existing release artifacts.

## Installer decision register

M10 found an existing WiX 5 installer and assessed a matched WiX modernization path, licensing interpretation, MSI upgrade identity, UI correction, future version metadata, upgrade/downgrade, repair, uninstall, second-user and clean-machine lifecycle requirements. The current branch does not select a new technology, accept terms, download binaries or make a new licensing determination. The product owner's personal-use/non-revenue statements are recorded in M10.1.1 and do not establish employer licensing eligibility. Installer modernization remains suspended.

## Release readiness decision register

| ID | Requirement | Status | Missing evidence / next action | Acceptance authority | Blocking |
|---|---|---|---|---|---|
| R-01 | Installer technology selection | Pending | Choose whether and how to modernize existing WiX after review. | Product owner + technical reviewer | Yes |
| R-02 | Licensing acceptance | Pending | Obtain explicit eligibility decision; do not extrapolate personal-use statements. | Product owner/legal authority | Yes |
| R-03 | Independent backup and restore | Pending | Owner-approved external backup and synthetic restore rehearsal covering data/settings/artifacts. | Product owner | Yes |
| R-04 | Installer lifecycle verification | Pending | Clean-machine install, upgrade/downgrade, repair, uninstall, second-user and data-preservation tests. | Product owner + technical reviewer | Yes |
| R-05 | Historical Importer UAT | Pending | Execute synthetic date/import and active-close/cancel scenarios; record sign-off. | Product owner | Yes |
| R-06 | Synthetic advisory verification | Suspended | Decide whether to provide permitted fixture environment or retire this evidence requirement. | Technical reviewer + product owner | Yes until decision |
| R-07 | Production release version approval | Pending | Select version and reconcile release manifest/version metadata. | Product owner | Yes |
| R-08 | Final production deployment approval | Pending | Approve all gates, backup, UAT, installer and release package. | Product owner | Yes |

Deferred maintenance such as reproducibility experiments and expanded regression depth is not a waiver of these mandatory gates.

## Future roadmap and recommended sequence

Planned, not implemented, capabilities remain UI/UX modernization, application color themes, independent field notes, project PDF/document management, dynamic report filename configuration and optional Local AI Toolkit integration. SPINgen remains authoritative for deterministic report generation, persistence and finalization; any AI integration must remain optional and subordinate to those contracts.

Recommended sequence: (1) review and accept this documentation closeout; (2) obtain product-owner decisions on licensing, installer technology, backup/restore, UAT and advisory evidence; (3) resolve mandatory release gates; (4) resume installer modernization only if explicitly authorized; (5) perform production release acceptance and deployment approval; (6) only then prioritize subsequent feature work. If the product owner defers release, retain the modernization branch as a reviewed technical baseline and continue no release or M13 work until a new authorization is issued.

## Preservation and rollback

All twelve locks, the artifact manifest, source, tests, workflows, scripts, project files, dependencies, installer configuration, templates and historical records remain unchanged. Rollback is a normal revert of the M12.3 documentation commit on `modernization/net10`; do not modify `main` or the baseline tag.

The living issue register is [TechnicalDebt.md](TechnicalDebt.md). This closeout is the historical modernization summary; `TechnicalDebt.md` is the authoritative maintained register, and earlier modernization records remain supporting evidence.
