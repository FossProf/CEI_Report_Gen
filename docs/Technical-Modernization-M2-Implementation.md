# SPINgen M2 — SDK pinning and CI alignment

13 December 2026 · `modernization/net10` · Clean starting commit `2a6b207537e6b76adc88df84ddd940efe36e4a39`

## Changes

| File | Purpose |
| --- | --- |
| `global.json` | Require 10.0.405 as the stable SDK floor. `latestPatch` allows newer installed patches within 10.0.4xx. `allowPrerelease: false` excludes previews. |
| `.github/workflows/build.yml` | Set up both versions and verify SDK and Desktop runtime before restore on push and pull request. |
| `.github/workflows/release.yml` | Apply the same prerequisites before the existing manual release pipeline. |
| `README.md` | Separate development SDK, application target and execution runtime. Correct the Debug smoke DLL path and show selection checks. |
| `docs/Technical-Modernization-M2-Implementation.md` | Record verification and rollback. |

The five solution projects and `tools/UpdateTemplateTags` retain `net8.0-windows`. No change to package declarations, project files, compiler settings, installer or release scripts. The starting Generator Core project already contained the M1 Packaging 8.0.1 reference.

## Toolchain and provisioning

Windows x64, MSBuild 18.9.25. Preflight `dotnet --info` reported the following versions.

| Component | Installed versions |
| --- | --- |
| SDK | 9.0.306, 9.0.321, 10.0.405 |
| Microsoft.NETCore.App and Microsoft.WindowsDesktop.App | 8.0.21, 8.0.34, 9.0.10, 9.0.23, 10.0.16 |
| Microsoft.AspNetCore.App | 8.0.21, 9.0.10, 9.0.23, 10.0.16 |

The default before pinning was 10.0.405. After pinning, `dotnet --version` returned **10.0.405** at the root, `src/CEI.ReportGenerator.Core`, `src/CEI.ReportImporter.App` and `tools/UpdateTemplateTags`. Microsoft lists [SDK 10.0.405](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and documents [latestPatch selection](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json). This policy allows patch-level variation across machines.

Both Windows jobs previously requested only `8.0.x`. [setup-dotnet v4](https://github.com/actions/setup-dotnet/blob/v4/README.md#using-the-global-json-file-input) installs both requested SDKs when given `global-json-file` and `dotnet-version` together. Retaining `8.0.x` explicitly provisions the Windows Desktop runtime through the Windows SDK distribution. Microsoft's [.NET 8 download inventory](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) lists Desktop 8.0.34 with SDK 8.0.428. SDK 10 alone supplies no Desktop 8 runtime. Each job checks the selected stable 10.0.4xx SDK and lists runtimes, failing before the workload if Desktop 8 is absent. Keep this transitional requirement through M5. The .NET 8 lifecycle risk remains.

## Local verification

Commands from the repository root, with the checked SDK selected.

```powershell
dotnet --info
dotnet --version
dotnet --list-runtimes
$solution = 'CEI_Report_Gen.sln'
$tool = 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj'
foreach ($target in $solution, $tool) {
    dotnet restore $target --force --no-cache
}
foreach ($target in $solution, $tool) {
    dotnet package list --project $target --no-restore --include-transitive --vulnerable
}
foreach ($config in 'Debug', 'Release') {
    dotnet build $solution --configuration $config --no-restore --no-incremental
    dotnet "src/CEI.ReportGenerator.SmokeTests/bin/$config/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll"
}
dotnet build $tool --configuration Release --no-restore --no-incremental
```

| Verification | Observed result |
| --- | --- |
| Fresh solution and utility restores | Passed. All six normal target graphs in `obj/project.assets.json` matched the M1 package IDs and versions. |
| M1 protection | All six resolved System.IO.Packaging 8.0.1. No known vulnerabilities reported by either transitive query against the configured sources. |
| Solution Debug and Release | Both passed with zero warnings and zero errors. |
| Debug and Release smoke DLLs | Each passed 51 sections with 786 success messages. Six pre-existing template validation errors remained. |
| Standalone UpdateTemplateTags | Release build passed with zero warnings and zero errors. The utility was not executed. |
| Target frameworks | Read each csproj TargetFramework using PowerShell XML parsing. All six remained net8.0-windows. |
| Release preservation | Compared relative paths, lengths and `Get-FileHash -Algorithm SHA256` before and after local checks. All 476 files under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` matched. |

## Workflow verification

Parsed both YAML files with PyYAML 6.0.4 using BaseLoader in a temporary directory. Compared each parsed workflow against `git show 2a6b207:<path>` after excluding the new check and restoring the prior setup name and inputs for comparison. All remaining structures matched, including event triggers, permissions, runner labels, action majors, release command and artifact settings. Both extracted PowerShell check blocks passed locally. No repository dependency was added for this validation.

The implementation push `dd2a531f091b15ec254392543acc3621bd9b03ae` triggered [Build run 49161125463](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49161125463). **Passed.** The Windows job found SDK 8.0.428 already installed, installed and selected SDK 10.0.405, and listed Microsoft.WindowsDesktop.App 8.0.6, 8.0.22 and 8.0.34. Restore passed, the Release build reported zero warnings and errors, and the framework-dependent smoke DLL passed.

The hosted image already contained the 8.x SDK, so this run verified runtime availability and execution without exercising a fresh 8.x installation. The release workflow remains manual and was not dispatched. No release, installation, deployment or production data access occurred.

## Acceptance and rollback

**PASS for M2.** Review the pinned SDK, dual provisioning and runtime diagnostics together. M3 has not begun.

To roll back on `modernization/net10`, revert the documentation commit and then `git revert dd2a531`. This removes the pin and restores both workflows and README as a unit while preserving M1. Recheck SDK selection, rerun the local verification commands and confirm the push-triggered Build job. No main or baseline tag update is needed.
