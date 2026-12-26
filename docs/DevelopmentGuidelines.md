# Development Guidelines

## Rule 1

New features should be additive.

- Prefer extending UI or adding new Core entry points.
- Avoid changing proven storage or generation contracts unless fixing a defect.

## Rule 2

UI changes should not change business logic.

- WPF should present and orchestrate.
- Numbering, validation, finalization, and path safety stay in Core.

## Rule 3

Business logic belongs in Core.

- Project and report lifecycle rules belong in `CEI.ReportGenerator.Core`.
- UI code should call Core services instead of duplicating the rules.

## Rule 4

No UI should directly manipulate JSON.

- All project and report persistence goes through `ProjectStore`, `ReportStore`, and `JsonStore`.

## Rule 5

No UI should directly manipulate DOCX.

- Template processing and generated document handling go through `TemplateValidator`, `TemplateFiller`, and `ReportGenerator`.

## Rule 6

Template placeholders are a public contract.

Changing one requires updating:

- the template
- placeholder mapping code
- regression tests
- documentation

## Rule 7

Documentation is code.

- Documentation updates are part of the definition of done for feature work.
- Any user-visible feature, workflow, contract, or release-process change should update the relevant docs in the same change set.
- At minimum, contributors should review the affected user guide, developer guide, schema/contract docs, README links, and changelog entries before considering work complete.
- If behavior changed but no documentation changed, that should be treated as incomplete work unless the change is strictly internal and non-observable.

## Protected Foundation Areas

Future work should not modify these baseline systems unless fixing bugs or intentionally changing a documented contract:

- `ProjectStore`
- `ReportStore`
- `JsonStore`
- `ProjectLayout`
- `Validation`
- `TemplateValidator`
- `TemplateFiller`
- `ReportGenerator`
- `SignatureStore`
- photo storage
- photo normalization
- report numbering
- preview/final lifecycle
- `ReportDraftFactory` creation semantics
- project/report JSON contracts
- template validation
- OpenXML generation

UI/UX features may still evolve, but they should not modify these areas without a documented reason tied to a real defect or contract change.
# Authoritative verification and build policy

The repository pins SDK 10.0.405 with `latestPatch`, enables nullable reference types and implicit usings in `src/Directory.Build.props`, and uses Central Package Management plus six normal and six `win-x64` lock files. Routine developer startup is:

```powershell
dotnet --version
dotnet --list-runtimes
.\scripts\Restore-LockedDependencies.ps1 -Mode normal -Target solution
dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore -p:TreatWarningsAsErrors=true
dotnet run --project src/CEI.ReportGenerator.App --configuration Debug --no-build
```

Complete regression verification is the ordinary Build sequence:

```powershell
.\scripts\Test-DependencySecurity.ps1
.\scripts\Restore-LockedDependencies.ps1 -Mode normal -Target all
dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore -p:TreatWarningsAsErrors=true
dotnet src/CEI.ReportGenerator.SmokeTests/bin/Debug/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll
dotnet build CEI_Report_Gen.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true
dotnet src/CEI.ReportGenerator.SmokeTests/bin/Release/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll
dotnet build tools/UpdateTemplateTags/UpdateTemplateTags.csproj --configuration Release --no-restore -p:TreatWarningsAsErrors=true
```

The utility is compiled but not executed. Do not substitute unlocked restore or `RestoreForce` for the supported locked restore sequence. Release packaging is a separate future-authorized operation documented in `Deployment.md` and `ReleaseGuide.md`.

The accepted hosted baseline is 118 smoke sections and 2,756 assertions. This is an assertion count, not code coverage. Hosted Build evidence is authoritative for native compilation and smoke execution. Local native builds can be blocked by the documented MSB4184 Windows SDK access restriction; do not change SDK targeting or permissions to work around it.

Regression qualifications: permanent standalone EXIF coverage exists, but persistence and embedding coverage is limited; EXIF metadata verification is limited; there is no separate JPEG-without-EXIF test; exact image association, dimensions and quadrant verification remain incomplete. RecentProjectStore has explicit-path operation coverage and the default path is `%APPDATA%\\CEIReportGenerator\\recent-projects.json`, but residual path validation, retention/pruning, timestamp, isolation and persistence-failure limitations remain. Fifteen additional regression assertions cover RecentProjectStore behavior. Negative mutation controls are unexecuted, the synthetic advisory verification is suspended, and reproducibility experiments are deferred. These qualifications are also linked from `DeveloperArchitecture.md` and `Architecture.md`.

The repository does not establish an explicit LangVersion, PathMap, or permanent reproducibility policy.
