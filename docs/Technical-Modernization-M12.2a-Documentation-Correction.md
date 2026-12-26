# M12.2a — Documentation Consistency Correction

## Result and evidence

This documentation-only correction started from `c33a258938cf40d0d4b956e8c0e6f54062b60310` on `modernization/net10`. It preserves the accepted hosted baseline of 118 smoke sections and 2,756 assertions. No source, tests, projects, dependencies, locks, workflows, scripts, templates, installer configuration, artifacts or historical records were changed.

## Corrections by finding

| Finding | Corrected document and section | Correction |
|---|---|---|
| F01 | `README.md` — Requirements; Build and run; Smoke tests; Building a Release | Replaced unlocked restore and incomplete build examples with the supported locked restore and strict build/smoke commands; separated routine startup, complete verification, utility compilation and future packaging. |
| F02 | `README.md` — Building a Release; `docs/Deployment.md` — Installer Procedure; `docs/ReleaseGuide.md` — Authoritative Release Command | Put release authorization and preservation gates before commands; documented cleanup behavior and the limits of `KeepArtifacts`, `SkipInstaller` and `publish-release.ps1`. |
| F03 | `docs/Architecture.md` — Current project inventory; `docs/ProjectStructure.md` — Repository Structure | Corrected the inventory to five solution projects plus one standalone `UpdateTemplateTags` utility and identified the WPF/Windows Forms application projects. |
| F04 | `docs/DeveloperArchitecture.md` — Historical Importer Application Flow and Importer Review Boundary | Replaced future-tense importer descriptions with the implemented discovery, deterministic parsing, review/validation, destination selection, commit, cancellation and close-protection flow. Clarified that import metadata records source path/hash; the source document is not copied into the project. |
| F05 | `docs/DevelopmentGuidelines.md` — Authoritative verification and build policy | Established one authoritative verification section with hosted evidence, assertion-count qualification, EXIF and RecentProjectStore limitations, suspended advisory verification and deferred reproducibility work. |
| F06 | `docs/ProjectStructure.md` — Exact storage paths and responsibilities | Reconciled project roots, report numbering/layout, previews, issued documents, import metadata, per-user settings, legacy settings and recent-project storage from source constants. |
| F07 | `docs/QuickStart.md` — Runtime and developer requirements | Separated self-contained operator requirements, framework-dependent runtime requirements and SDK/developer requirements. |
| F08 | `docs/README.md` and cross-links in active developer documents | Kept active-document authority clear and linked the authoritative verification section without changing historical records. |

## Actual supported commands

Routine startup uses:

```powershell
dotnet --version
dotnet --list-runtimes
.\scripts\Restore-LockedDependencies.ps1 -Mode normal -Target solution
dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore -p:TreatWarningsAsErrors=true
dotnet run --project src/CEI.ReportGenerator.App --configuration Debug --no-build
```

Complete hosted-equivalent verification uses `Test-DependencySecurity.ps1`, `Restore-LockedDependencies.ps1 -Mode normal -Target all`, strict Debug and Release solution builds/smoke DLLs, and a strict Release build of `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. The utility is not executed.

## Verification and preservation

- Branch and starting state: `modernization/net10`, clean, starting commit `c33a258938cf40d0d4b956e8c0e6f54062b60310`.
- Only the nine authorized active documents and this record are changed.
- All twelve dependency lock files remain unchanged.
- Existing artifact comparison remains `476 expected, 476 actual, 0 missing, 0 unexpected, 0 size mismatches, 0 SHA-256 mismatches`.
- No packaging command, local native build, application launch, production-data access or user-settings access was performed.

## Remaining limitations

The local MSB4184 Windows SDK restriction remains an environment limitation. EXIF metadata verification and image association/dimensions/quadrant coverage remain limited; RecentProjectStore path/retention/timestamp/isolation/persistence-failure gaps remain; negative mutation controls, synthetic advisory verification and reproducibility experiments remain deferred. Historical importer UAT, production backup/restore, installer lifecycle validation and production release acceptance remain open gates.

## Rollback

Revert the single M12.2a documentation commit on `modernization/net10` after review. Do not alter `main`, the baseline tag, source, artifacts or historical records.
