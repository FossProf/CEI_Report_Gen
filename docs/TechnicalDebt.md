# SPINgen Technical Debt Register

## Authority and maintenance policy

This is the living authoritative register for unresolved technical debt, verification limitations, documentation inconsistencies and release requirements. The [M12.3 closeout](Technical-Modernization-M12.3-Closeout.md) is the historical modernization summary; earlier `Technical-Modernization-*.md` records are supporting evidence.

Before every implementation slice, review this register, identify affected issues and release requirements, and decide whether any debt must be resolved in scope. During implementation, preserve stable identifiers, record newly discovered issues, do not silently expand scope or waive acceptance criteria, and record debt affected, discovered, resolved, remaining, priority changes and verification evidence in the implementation record. When an affected component changes, reconsider its associated issues. Unrelated debt need not block feature work. Resolved issues remain with their evidence. Review every release-blocking issue before production release acceptance.

Issue fields use these statuses: **OPEN**, **DEFERRED**, **BLOCKED**, **IN PROGRESS**, **RESOLVED**, and **ACCEPTED RISK**. Priority and release blocking are independent. Incomplete verification is not itself proof of a production defect.

## Issue register

### TD-018 — Overview report refresh was synchronous and potentially mutating

- **Category / origin:** Startup safety assessment; F1.6.1 review correction.
- **Evidence:** F1.6.2 adds `ReportStore.LoadReportSummaries` and `OverviewRefreshCoordinator`; operational `LoadAllReports` remains unchanged for editor workflows.
- **Affected components:** Overview startup and refresh, recent-project report summary.
- **Description / impact:** The Overview summary path does not perform abandoned-folder cleanup, blocks only one bounded background operation at a time and lets unaffected projects render when another is unreadable. Preference pruning remains synchronous and operational report/editor loads remain intentionally separate.
- **Priority / status / release gate:** MEDIUM / RESOLVED for summary mutation and refresh concurrency; QUALIFIED for startup/UAT limitations / not automatically release-blocking.
- **Resolution / criteria:** Met by the non-mutating summary API, bounded latest-request coordinator, identity validation and synthetic preservation/cancellation coverage. Filesystem calls already in progress cannot be forcefully interrupted; recent-project preference validation remains synchronous.
- **Authority / resolution:** F1.6.2a implementation; independent technical review pending.

F1.7a qualification: workspace switching retains TabItem/content ownership but normal WPF visual-tree attachment may raise `Loaded`/`Unloaded`; keyboard-focus retention and full MainWindow STA integration are not yet established. Workspace selection is intentionally not persisted.

F1.8 qualification: positioning now has production editing-model coverage and a native header-drag path, but full STA visual feedback, keyboard focus behavior and manual drag usability remain product-owner UAT concerns. Layout persistence, resizing and collision displacement remain deferred.

F1.8a qualification: drag lifecycle, bounded destination-row mapping and model/host failure handling are implemented. Full pointer-capture loss, focus, scrolling and visual preview behavior remain manual/hosted UAT concerns; persistence, resizing and collision displacement remain deferred.

F1.8b qualification: completed drag synchronization is implemented and covered by the live host pathway, but full STA visual, pointer-capture-loss, focus and scrolling verification remains product-owner UAT work.

F1.9 qualification: title/grip visibility and resize candidate validation are implemented, while full STA visual guide, resize-handle, focus, scrolling and pointer interaction verification remains product-owner UAT work. F1.9a adds bounded registry-backed optional membership and an edit-only toolbox; profiles and new widgets remain deferred.

F1.9a.1 qualification: shared `Auto` plus minimum-row geometry is implemented and actual WPF bounds remain stable across repeated edit/lock cycles. Product-owner verification at minimum/maximized windows and normal scrolling remains a UAT concern.

F1.10 qualification: versioned Overview layout persistence is implemented in a separate local-app-data JSON file with validated startup restore, atomic save, stored-widget recall state and safe corruption fallback. Named profiles, export/import, per-project layouts and cross-device synchronization remain deferred to later authorized work.

### TD-001 — Incomplete synthetic native advisory verification

- **Category / origin:** Incomplete security verification; M11.5.2b.
- **Evidence:** `Technical-Modernization-M11.5.2b.4*.md`, `scripts/Test-DependencySecurity.ps1`, suspended `tools/DependencyAuditVerification` fixture, hosted Build 125 audit success.
- **Affected components:** NuGet audit policy and verification fixture.
- **Description / impact:** Production audit remains active, but the synthetic native advisory severity matrix is incomplete and suspended; it cannot be represented as successful security evidence.
- **Priority / status / release gate:** HIGH / DEFERRED / **release-blocking**.
- **Dependencies:** Permitted isolated fixture environment or explicit retirement decision.
- **Resolution / criteria:** Execute all native fixture cases with expected blocking/nonblocking behavior, retain diagnostics and verify no lock or production changes, or obtain an explicit decision to retire the fixture requirement.
- **Authority / resolution:** Technical reviewer and product owner; unresolved.

### TD-002 — Incomplete build and publish reproducibility experiments

- **Category / origin:** Deferred engineering improvement; M11.5.3.
- **Evidence:** `Technical-Modernization-M11.5.3-Reproducibility-Assessment.md`; pinned SDK, locks and release manifests.
- **Affected components:** Native builds, publish output, ZIP/MSI metadata.
- **Description / impact:** Controlled same-commit experiments did not establish byte-identical output; no permanent PathMap or reproducibility policy was adopted.
- **Priority / status / release gate:** MEDIUM / DEFERRED / not automatically release-blocking.
- **Dependencies:** Controlled Windows hosts, runner/image and runtime-pack capture.
- **Resolution / criteria:** Compare separate clean builds, DLL/EXE/PDB inventories and archive metadata under recorded toolchains; adopt a policy only if product needs it.
- **Authority / resolution:** Technical owner; unresolved.

### TD-003 — Local MSB4184 Windows SDK environment restriction

- **Category / origin:** Environmental restriction; M12 documentation records.
- **Evidence:** Repeated local Windows SDK lookup `MSB4184` failures contrasted with successful hosted Builds 124/125.
- **Affected components:** Local native restore/build environment.
- **Description / impact:** Managed local environment cannot complete some native SDK evaluation; no production application defect has been demonstrated.
- **Priority / status / release gate:** MEDIUM / BLOCKED / not a release blocker by itself.
- **Dependencies:** Local machine permissions/SDK environment or hosted Windows verification.
- **Resolution / criteria:** Repair or replace the local environment, or continue using hosted evidence without changing project targeting.
- **Authority / resolution:** Technical owner; unresolved.

### TD-004 — Limited EXIF transformed metadata verification

- **Category / origin:** Incomplete regression verification; M11.6.1.
- **Evidence:** `Technical-Modernization-M11.6.1-Implementation.md` and M11.6.1b; permanent EXIF smoke coverage.
- **Affected components:** Photo normalization and EXIF handling.
- **Description / impact:** Transformed metadata checks are limited and do not fully establish behavior for every production image profile.
- **Priority / status / release gate:** MEDIUM / OPEN / not automatically blocking unrelated feature work.
- **Dependencies:** Synthetic image corpus and permitted native execution.
- **Resolution / criteria:** Expand metadata fixtures and assert normalized output across supported transformations.
- **Authority / resolution:** Technical owner; unresolved.

### TD-005 — Missing separate valid JPEG-without-EXIF identity regression

- **Category / origin:** Incomplete regression verification; M11.6.1.
- **Evidence:** M11.6.1/M11.6.1b limitations.
- **Affected components:** Photo identity and normalization.
- **Description / impact:** A valid JPEG with no EXIF profile is not covered by a separate permanent identity assertion.
- **Priority / status / release gate:** MEDIUM / OPEN / not automatically release-blocking.
- **Dependencies:** Synthetic JPEG fixture.
- **Resolution / criteria:** Add an isolated no-EXIF JPEG and verify byte/content identity contract.
- **Authority / resolution:** Technical owner; unresolved.

### TD-006 — Incomplete DOCX image association, orientation, dimension and quadrant verification

- **Category / origin:** Incomplete regression verification; M11.6.1.
- **Evidence:** M11.6.1 records limited integration checks; existing OpenXML smoke coverage.
- **Affected components:** DOCX photo embedding and report layout.
- **Description / impact:** Exact image-to-slot association, orientation, dimensions and quadrant placement are not comprehensively asserted.
- **Priority / status / release gate:** MEDIUM / OPEN / release qualification for image-heavy workflows.
- **Dependencies:** Disposable DOCX fixtures and visual/structural inspection.
- **Resolution / criteria:** Assert each photo relationship, dimensions and quadrant mapping in both configurations and retain representative visual review.
- **Authority / resolution:** Technical reviewer; unresolved.

### TD-007 — RecentProjectStore regression limitations

- **Category / origin:** Incomplete regression verification; M11.6.2.
- **Evidence:** Fifteen explicit-path smoke assertions and `RecentProjectStore.cs`.
- **Affected components:** Recent-project storage at `%APPDATA%\\CEIReportGenerator\\recent-projects.json`.
- **Description / impact:** Coverage remains limited for explicit absolute-path validation, invalid-project pruning, independent retention clamping, timestamps, byte-level isolation and persistence-failure behavior; mutation controls are not executed.
- **Priority / status / release gate:** MEDIUM / OPEN / release qualification for recent-project behavior.
- **Dependencies:** Isolated filesystem fixtures and permitted native execution.
- **Resolution / criteria:** Add focused assertions for each listed behavior without touching real user settings.
- **Authority / resolution:** Technical owner; unresolved.

### TD-008 — Unexecuted negative mutation controls

- **Category / origin:** Incomplete verification; M11.5/M11.6.
- **Evidence:** M11 records define negative controls but managed native execution did not run all mutations.
- **Affected components:** Lock enforcement, audit fixture, EXIF and RecentProjectStore tests.
- **Description / impact:** Passing controls do not yet prove that deliberate mutations fail as intended.
- **Priority / status / release gate:** MEDIUM / DEFERRED / not automatically blocking unrelated feature work.
- **Dependencies:** Permitted isolated native environment.
- **Resolution / criteria:** Execute each mutation in disposable workspaces and verify nonzero/failing outcomes with cleanup.
- **Authority / resolution:** Technical reviewer; unresolved.

### TD-009 — Historical Importer date and lifecycle UAT

- **Category / origin:** Product-owner acceptance; M5, M11.3.1 and M11.3.2.
- **Evidence:** M5 importer launch/window/shutdown PASS with scan NOT TESTED; M11 date UAT PASS 10/10; M11.3.2a close-during-import remains NOT TESTED.
- **Affected components:** Historical Importer UI, parser review, import commit and active-operation close protection.
- **Description / impact:** Historical date scenarios and active import/cancel lifecycle have not received complete product-owner synthetic UAT.
- **Priority / status / release gate:** HIGH / OPEN / **release-blocking**.
- **Dependencies:** Isolated Windows profile, synthetic documents and synthetic destination project.
- **Resolution / criteria:** Product owner records date, fallback/conflict/correction/import/preservation and close/cancel scenarios with explicit PASS/FAIL/NOT TESTED outcomes.
- **Authority / resolution:** Product owner; unresolved.

### TD-010 — Independent production backup and restore verification

- **Category / origin:** Recovery protection; M0.1/M0.2/M10.
- **Evidence:** M0.2 records owner-deferred external backup; no production data was accessed. The 476-file manifest protects repository artifacts only.
- **Affected components:** Project roots, reports, templates, settings, recent projects, installed application and release artifacts.
- **Description / impact:** A loss or failed migration could leave project/settings data unrecoverable without an independent backup and restore rehearsal.
- **Priority / status / release gate:** CRITICAL / OPEN / **release-blocking**.
- **Dependencies:** Product-owner-approved destination and synthetic restore environment.
- **Resolution / criteria:** Back up all required data categories outside repository/build trees, hash copies, restore synthetic data and record owner sign-off.
- **Authority / resolution:** Product owner; unresolved.

### TD-011 — Installer technology selection and licensing acceptance

- **Category / origin:** Installer audit; M10.1/M10.1.1.
- **Evidence:** Existing WiX installer, WiX modernization assessment and licensing record.
- **Affected components:** Installer project, WiX toolchain and distribution terms.
- **Description / impact:** No approved technology or licensing eligibility decision exists for a new production installer.
- **Priority / status / release gate:** HIGH / OPEN / **release-blocking**.
- **Dependencies:** Explicit product-owner/legal decision; no terms were accepted in modernization.
- **Resolution / criteria:** Select technology and record licensing eligibility before implementation or packaging.
- **Authority / resolution:** Product owner/legal authority; unresolved.

### TD-012 — Installer lifecycle validation

- **Category / origin:** Installer audit; M10.1.
- **Evidence:** M10 lifecycle matrix and clean-machine acceptance plan.
- **Affected components:** MSI UI, upgrade identity, repair/uninstall and per-user behavior.
- **Description / impact:** Fresh installation, upgrade, downgrade protection, installer UI, repair, uninstall, second-user behavior, data preservation and rollback have not been validated.
- **Priority / status / release gate:** HIGH / OPEN / **release-blocking**.
- **Dependencies:** TD-011, clean Windows VM, approved synthetic data and backup.
- **Resolution / criteria:** Execute the full lifecycle matrix and verify external data preservation and rollback.
- **Authority / resolution:** Product owner and technical reviewer; unresolved.

### TD-013 — Production release version implementation and final release acceptance

- **Category / origin:** Release readiness; M12.3.
- **Evidence:** No current production release declaration; historical 0.4.0-alpha artifacts are preserved evidence only.
- **Affected components:** Version metadata, release manifest, installer and deployment approval.
- **Description / impact:** No approved production version or final deployment decision exists.
- **Priority / status / release gate:** HIGH / OPEN / **release-blocking**.
- **Dependencies:** TD-001, TD-009, TD-010, TD-011 and TD-012.
- **Resolution / criteria:** Approve version, complete all mandatory evidence, review hashes/manifests and obtain explicit deployment approval.
- **Authority / resolution:** Product owner; unresolved.

### TD-014 — Report-number storage terminology

- **Category / origin:** Documentation inconsistency; F15.
- **Evidence:** `ProjectLayout.FormatStorageReportNumber(int)` uses `D4`; `InspectionReport.Number` is `int`; validation requires `Number > 0`.
- **Affected components:** `docs/ProjectStructure.md`.
- **Description / impact:** Prior wording could imply a four-digit maximum.
- **Priority / status / release gate:** LOW / RESOLVED / not blocking.
- **Dependencies:** None.
- **Resolution / criteria:** Document `int` positive validation and explain that D4 is minimum display width. **Resolution evidence:** corrected in the containing administrative closeout commit; SHA is reported in the completion response, not embedded here.
- **Authority / resolution:** Technical reviewer; verified by source inspection and link/diff checks.

### TD-015 — Overlapping documentation, unverified contracts and outstanding discrepancies

- **Category / origin:** Documentation audit; M12.1/M12.2.
- **Evidence:** Inventory in M12.2 of `ImportContract.md`, `TemplateContract.md`, `template-contract.md`, `SearchGuide.md`, `report-search.md`, `project-schema.md` and `report-schema.md`.
- **Affected components:** Active and historical contract guides.
- **Description / impact:** Similar terminology and contract boundaries require a focused review; overlap has not been proven to be duplication.
- **Priority / status / release gate:** LOW / OPEN / not blocking.
- **Dependencies:** Contract-owner review and source comparison.
- **Resolution / criteria:** Compare each document to source behavior, retain distinct contracts, and correct only evidenced discrepancies in a separately authorized documentation slice.
- **Authority / resolution:** Technical documentation owner; unresolved.

### TD-016 — Historical UAT record discrepancies

- **Category / origin:** Administrative record correction; F13.
- **Evidence:** Product-owner acceptance results supplied for M5 and M11, reconciled against earlier pending wording.
- **Affected components:** M12.3 closeout UAT register.
- **Description / impact:** Earlier records predated later acceptance and could be misread as disproving completed Generator/date UAT.
- **Priority / status / release gate:** LOW / RESOLVED / not blocking.
- **Dependencies:** Supplied product-owner results.
- **Resolution / criteria:** Distinguish product-owner reported results from independently observed execution and retain pending importer/installer UAT. **Resolution evidence:** M12.3 closeout correction in the containing administrative commit; SHA is reported in the completion response.
- **Authority / resolution:** Product owner supplied the results; technical reviewer verifies the record.

### TD-017 — Incorrect M13 milestone definition

- **Category / origin:** Administrative milestone correction; F14.
- **Evidence:** Prior M12.3 table described M13 as future feature work; authorization defines M13 as Production Release Acceptance.
- **Affected components:** M12.3 closeout milestone register.
- **Description / impact:** Incorrect milestone naming could authorize feature work before release gates are resolved.
- **Priority / status / release gate:** LOW / RESOLVED / not blocking.
- **Dependencies:** Authorization in the consolidated closeout task.
- **Resolution / criteria:** Define M13 as Production Release Acceptance and keep future features separate. **Resolution evidence:** M12.3 closeout correction in the containing administrative commit; SHA is reported in the completion response.
- **Authority / resolution:** Product owner and technical reviewer; verified by documentation inspection.

## Release-blocking inventory

The current plan retains TD-001, TD-009, TD-010, TD-011, TD-012 and TD-013 as release-blocking. None is waived by milestone acceptance or this register. TD-002 through TD-008 and TD-015 are qualified engineering/documentation limitations that do not automatically block unrelated feature development, subject to the impact statements above.

## Administrative resolution summary

TD-014, TD-016 and TD-017 are resolved by the authorized corrections in this consolidated administrative task. Their containing commit SHA is intentionally not embedded before commit creation; the completion response records the actual SHA without creating a circular self-reference.

### TD-018 - Persisted workbench layout recovery qualification

- **Category / origin:** Persistent layout hardening; F1.10a.
- **Evidence:** `WorkbenchLayoutStore` shape validation, recovery-backup transaction and Debug/Release smoke suites (3,329 assertions each).
- **Affected components:** Overview workbench layout file under `%LOCALAPPDATA%\SPINgen`.
- **Description / impact:** Invalid or unsupported layout JSON is intentionally retained for diagnosis and copied to a uniquely named recovery file only when a later valid Apply is ready to replace it. This protects customization evidence while allowing safe recovery; it does not provide profiles, cross-device synchronization or automatic corruption repair.
- **Priority / status / release gate:** LOW / RESOLVED / not blocking.
- **Dependencies:** Product-owner approval remains required before deleting or restoring an operational user's layout file.
- **Resolution / criteria:** Null, duplicate, missing-property, schema, membership and geometry failures fall back safely; backup failure prevents replacement; normal updates avoid unnecessary backups. **Resolution evidence:** `c09b2434c5cff6259b1f59bd762a94b24af317ad`.
- **Authority / resolution:** Technical reviewer; verified by production-path regression tests and isolated UAT launch.
