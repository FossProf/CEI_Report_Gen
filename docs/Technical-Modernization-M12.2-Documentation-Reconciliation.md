# M12.2 — Active Documentation Reconciliation

## Scope and evidence

This documentation-only reconciliation updates the nine authorized active documents and leaves historical implementation records, release notes, source, workflows, locks and artifacts unchanged.

- Starting commit: `d07e379c7fe35ac7bf5efedaefe42bb92b25c16c`
- Branch: `modernization/net10`
- Latest pre-change hosted Build 122: **success**
- Observed regression baseline: **118 sections, 2,756 assertions**
- These totals are hosted execution evidence, not code-coverage percentages.

## Corrections made

| Document | Correction | Evidence |
|---|---|---|
| `README.md`, `docs/QuickStart.md`, `docs/DevelopmentGuidelines.md` | Current SDK is .NET 10.0.405 with `latestPatch`; projects target `net10.0-windows`; strict hosted verification and locked restore are authoritative. | `global.json`, six project files, Build workflow |
| `docs/Architecture.md`, `docs/DeveloperArchitecture.md`, `docs/ProjectStructure.md` | Added the actual six-project inventory and responsibilities; separated implemented behavior from roadmap items. | Solution/project files and service call sites |
| `docs/Deployment.md`, `docs/ReleaseGuide.md` | Historical MSI/ZIP and packaging commands are distinguished from a current production release; `0.5.0-alpha` is not claimed as released. | Artifact manifest, release scripts, M10 suspension records |
| `docs/README.md` | Established active-document authority versus historical modernization/release evidence. | Repository documentation inventory |

## Current technical facts

Central Package Management is enabled in `src/Directory.Packages.props`: `DocumentFormat.OpenXml` 3.5.1, `System.Drawing.Common` 10.0.16 and `System.IO.Packaging` 10.0.16. Six normal and six RID lock files are committed. Native locked restore, lock inventory/hash enforcement and legitimate vulnerability auditing are separate controls; the synthetic advisory fixture remains suspended and incomplete.

The ordinary Build provisions the pinned SDK, runs dependency audit, restores locked assets, builds Debug and Release with `TreatWarningsAsErrors=true`, runs both smoke configurations, and builds (without executing) UpdateTemplateTags Release. The current local MSB4184 Windows SDK restriction is an environment limitation; hosted Build evidence is authoritative.

Storage guidance now distinguishes project-root JSON/report/photo/template storage from per-user application settings and RecentProjectStore storage. The active documents do not claim dynamic report filename templates, AI integration, themes, or project document management as implemented features.

## Qualifications retained

EXIF coverage and RecentProjectStore coverage are documented with their accepted limitations. The suspended synthetic advisory matrix, reproducibility assessment, negative mutation controls, historical importer UAT, independent production backup/restore, installer technology/licensing, installer lifecycle validation and production release acceptance remain deferred. No release gate is waived.

Related documents (`ImportContract.md`, `TemplateContract.md`, `template-contract.md`, `TemplateGuide.md`, `SearchGuide.md`, `report-search.md`, `project-schema.md`, `report-schema.md`, `ProjectAdministration.md`, `ReportLifecycle.md`, `UserGuide.md`, and `Troubleshooting.md`) were inventoried. They remain unchanged in M12.2; any narrower contract wording corrections should be separately reviewed rather than silently duplicated here.

## Link and command review

The newly added references use repository-relative paths or existing script names. Commands named in the active guidance correspond to `scripts/Test-DependencySecurity.ps1`, `scripts/Restore-LockedDependencies.ps1`, `scripts/build-release.ps1`, and the ordinary Build workflow. The release workflow is not dispatched by this slice.

## Out-of-scope discrepancy register

The following remain for later review: detailed EXIF qualification wording in historical M11.6.1b evidence, overlapping contract-guide terminology, full installer lifecycle/backup procedures, and the suspended security/reproducibility evidence. Historical records were intentionally not rewritten.

## Preservation

A fresh artifact comparison reports **476 expected, 476 actual, 0 missing, 0 unexpected, 0 size mismatches and 0 SHA-256 mismatches**. All twelve dependency locks remain present and unchanged. No production data, user-profile files, release binaries or templates were accessed or modified.

