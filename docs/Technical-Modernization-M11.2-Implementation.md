# SPINgen M11.2 Shared Compiler Configuration

Date: 19 December 2026  
Branch: `modernization/net10`  
Starting commit: `b93196e8f96bfbcead81cdc1570e5e177a45f38c`

## Status

M11.2 is implemented locally and ready for technical review. The accepted M11.1 baseline was clean at the starting commit. Its hosted Build succeeded at [run 50541749199](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50541749199), with SDK 10.0.405, zero compiler warnings and errors, and 53 sections with 868 assertions in each smoke run. M1 through M9 configuration and the suspended M10 installer implementation were unchanged.

## Exact changes

The new `src/Directory.Build.props` contains only:

```xml
<PropertyGroup>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
```

The new `tools/UpdateTemplateTags/Directory.Build.props` imports that file through `$(MSBuildThisFileDirectory)..\..\src\Directory.Build.props`. This is location-independent and permits the utility to build from the repository root or its own directory.

The six application and utility project files remove only their inline `Nullable` and `ImplicitUsings` elements. SDK declarations, target frameworks, WPF and Windows Forms settings, references, package declarations, metadata, versions, resources and publish settings remain unchanged. No repository-root props file was created.

## Effective property evidence

Before implementation, M11.1 recorded all six projects as `net10.0-windows`, SDK-inferred C# 14, nullable enabled, implicit usings enabled, warning level 10, analysis level `latest` resolving to 10.0, SDK analyzers enabled, deterministic compilation enabled, portable symbols, unchanged warning lists and unchanged version metadata. The two win-x64 Release evaluations recorded Generator.App as self-contained x64 and Importer.App as framework-dependent.

After implementation, Debug and Release MSBuild evaluations for all six projects retained those values. The utility evaluated `Nullable=enable`, `ImplicitUsings=enable`, `TargetFramework=net10.0-windows`, and the shared import was discovered through the utility shim. No analyzer, warning, runtime, dependency or version property changed. SDK 10.0.405 continued to select C# 14. The only expected metadata change is `DirectoryBuildPropsPath` provenance.

The shared file is below `src`, so it is discovered by the six intended projects and is outside the installer directory. The utility has an explicit import. Static inspection found no installer project reference to either props file. No WiX restore or build was performed.

## Compiler and WPF verification

The accepted commands were run after a fresh solution restore with command-scoped warning enforcement.

| Verification | Result |
| --- | --- |
| Normal solution restore | Pass |
| Debug solution build | Pass, 0 warnings, 0 errors |
| Debug smoke DLL | Pass, 53 sections, 868 assertions |
| Release solution build | Pass, 0 warnings, 0 errors |
| Release smoke DLL | Pass, 53 sections, 868 assertions |
| UpdateTemplateTags Release build | Pass, 0 warnings, 0 errors |

Both WPF applications compiled successfully, including generated temporary WPF projects. Smoke execution found no missing namespace imports, duplicate generated usings, duplicate assembly attributes or new diagnostics. The utility was built but not executed.

Representative compiler inputs remain equivalent for nullable, language version, warning level and promotion, analyzers, generated global usings, optimization, portable symbols and deterministic compilation. Temporary paths and generated file names are expected to differ. Equivalent settings do not constitute a claim of byte-identical binaries.

## Dependency and security preservation

Normal and win-x64 dependency audits passed for all six projects. Direct package declarations, resolved versions, transitive graphs, framework pruning and runtime assets remain unchanged, including OpenXML 3.5.1 and the System.IO.Packaging and System.Drawing.Common 10.0.16 floor. No central package management, lock files, NuGet configuration or package versions were added.

`scripts/Test-DependencySecurity.ps1`, both workflows, immutable action SHAs, least-privilege permissions, disabled checkout credential persistence and command-scoped warning enforcement were unchanged. High and critical findings, missing audit data and audit failures remain blocking under the accepted M9 policy.

## Release artifact preservation

The accepted inventory was rechecked by case-sensitive relative path, byte length and SHA-256. All 476 files under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` matched. No release or installer script was run, and no artifact was generated or replaced.

## Authorized tracked files

The complete diff contains exactly these nine files:

- `src/Directory.Build.props`
- `tools/UpdateTemplateTags/Directory.Build.props`
- `src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj`
- `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`
- `src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj`
- `src/CEI.ReportImporter.Core/CEI.ReportImporter.Core.csproj`
- `src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj`
- `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`
- `docs/Technical-Modernization-M11.2-Implementation.md`

No application source, XAML, tests, installer configuration, release scripts, security scripts, workflows, main branch or baseline tag changed.

## Limitations and rollback

The hosted Build for this implementation will be verified after publication. No installer build or interactive UAT was authorized. Rollback is the single commit reverting the two shared props files and the six inline declaration removals together, while retaining this implementation record as appropriate for repository history.

