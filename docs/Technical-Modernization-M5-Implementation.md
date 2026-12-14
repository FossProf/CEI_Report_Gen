# M5 — Atomic .NET 10 framework migration

The clean starting point on `modernization/net10` was `e05668417a6e2a60a53f16e9db3207fe65a410a3`. Implementation commit `075c1578fd2143c91334a3b44f5155f83321970a` migrates all six projects together. This record is the only additional file.

## Active references and scope

Each project below changed only its `TargetFramework` from `net8.0-windows` to `net10.0-windows`.

- `src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj`
- `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`
- `src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj`
- `src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj`
- `src/CEI.ReportImporter.Core/CEI.ReportImporter.Core.csproj`
- `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`

MSBuild evaluated all six as `net10.0-windows` with the default C# 14.0. Project references, package declarations, WPF and Windows Forms options, nullable and implicit using settings, versions and assembly identities are unchanged.

| Other changed file | Before and after |
| --- | --- |
| `src/CEI.ReportGenerator.App/Properties/PublishProfiles/win-x64.pubxml` | Target moved from .NET 8 to 10. Release, win-x64, self-contained, multi-file and output settings remain intact. |
| `scripts/build-release.ps1` | Smoke DLL moved from `bin\$Configuration\net8.0-windows` to `bin\$Configuration\net10.0-windows`. |
| `run-current-commit.ps1` | Generator executable path uses the same framework replacement and preserves configuration selection. |
| `.github/workflows/build.yml` | Removed extra SDK 8.0.x provisioning, changed Desktop check from 8 to 10 and moved Release smoke invocation to the new TFM. |
| `.github/workflows/release.yml` | Same SDK and runtime changes. Continues to call the release script only on manual dispatch. |
| `README.md` | Replaced transitional SDK 10 plus Desktop 8 guidance and Debug smoke path with .NET 10 instructions. |

Tracked searches for .NET 8, TFM and runtime references found no remaining active paths. Prior A0, M0 and M1–M4 records remain historical. M2 `global.json` still selects stable 10.0.405 with `latestPatch`. Local `dotnet --version` returned 10.0.405 and `dotnet --list-runtimes` showed Core and Desktop 10.0.16 x64.

## Restore and dependency comparison

Before and after retargeting, ran `dotnet restore <target> --force --no-cache` and repeated with `--runtime win-x64` for `CEI_Report_Gen.sln` and the standalone utility project. Saved all six `obj/project.assets.json` files at each stage outside the repository. Compared normal and RID targets, package versions, dependency edges and selected assets.

- Both .NET 8 graphs contained DocumentFormat.OpenXml and DocumentFormat.OpenXml.Framework 3.0.2, Microsoft.Win32.SystemEvents 8.0.0, System.Drawing.Common 8.0.8 and System.IO.Packaging 8.0.1 in all six projects.
- Both .NET 10 graphs retain those five packages in the two Core projects, SmokeTests and UpdateTemplateTags. The M1 direct Packaging constraint remains 8.0.1.
- In both WPF app graphs, framework pruning leaves the two OpenXML packages. Windows Desktop supplies SystemEvents, Drawing and Packaging. In these graphs Generator.Core retains its OpenXML edge and loses the separate Drawing and Packaging edges. OpenXml.Framework loses its Packaging edge. Common package asset paths are unchanged. No package was added or upgraded.
- Project framework metadata moved from v8.0 to v10.0. The former 8.0.34 reference and applicable apphost downloads are satisfied by installed SDK packs for 10. Normal restore lists no pack downloads. The RID restore lists Core, Desktop and ASP.NET Core win-x64 runtime packs at 10.0.16 in place of 8.0.34. Only Core and Desktop appear in the Generator runtime manifest.
- After each migrated restore, `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` reported no known vulnerable packages across all six projects. No restore diagnostics required remediation.

## Regression evidence

Ran `dotnet build CEI_Report_Gen.sln -c Release --no-restore` for the baseline. For migrated builds used `dotnet build <target> -c <configuration> --no-restore --no-incremental`. Solution Debug and Release and utility Release all succeeded with zero warnings and zero errors. The utility was never executed. No warning or compiler policy changed.

Ran `dotnet src/CEI.ReportGenerator.SmokeTests/bin/<configuration>/<TFM>/CEI.ReportGenerator.SmokeTests.dll`.

| Framework | Execution | Sections per run | Assertions passed per run |
| --- | --- | ---: | ---: |
| .NET 8 | Release baseline | 52 | 860 |
| .NET 10 | Debug | 52 | 860 |
| .NET 10 | Release twice | 52 | 860 |
| .NET 10 | Isolated script default, Release and Debug | 52 | 860 |

All three direct migrated runs matched the baseline section headings and 883 diagnostic `ok:` lines in order. The suite counts 860 assertion calls. M3 source and expectations remain unchanged. Coverage includes narrative, metadata, photo and signature embedding, legacy JSON persistence, isolation, search, draft and final handling, historical import and archive integrity. The six reviewed OpenXML validation identities retained their expected multiplicities across two template tables and 1, 2, 2, 3 and 3 tables for zero through four photos respectively.

Both PowerShell scripts parsed successfully. The M4 harness extracted the release parameter block, solution and DLL assignments and only the build and test calls from the PowerShell syntax tree. Invalid input failed parameter binding. Default and explicit Release selected Release. Debug selected its distinct DLL while the Release DLL existed and retained its SHA-256. Each build had zero warnings and errors. Cleanup, installer and release stages were excluded.

## Isolated publish verification

After RID restore, used separate new temporary directories outside the checkout and release tree.

```powershell
dotnet publish src/CEI.ReportGenerator.App -c Release -r win-x64 --self-contained true -o $gen --no-restore
dotnet publish src/CEI.ReportImporter.App -c Release -o $imp --no-restore
```

| Evidence | Generator | Historical Importer |
| --- | --- | --- |
| Deployment | 405 files, self-contained win-x64 | 11 files, framework-dependent default |
| Executable file / product version | 0.4.0.0 / 0.4.0-alpha | 0.1.0.0 / 0.1.0-alpha |
| `runtimeconfig.json` | Core and Desktop 10.0.16 included | Core and Desktop 10.0.0 requested, 10.0.16 available locally |
| `deps.json` | v10.0/win-x64 with both runtime packs, Generator.Core and both OpenXML libraries | v10.0 with both Core projects and both OpenXML libraries |
| Resources | Main window BAML, embedded logo and bundled refined template verified | Main window BAML present, no separate template expected |

Both informational versions carried the starting SHA because publishing preceded commit. Both outputs contained their apphost, app assembly and required project and OpenXML DLLs. Generator included hostfxr, hostpolicy, CoreCLR, CoreLib and PresentationFramework. The logo bytes and template matched their sources. Generator Packaging, Drawing.Common and SystemEvents had product version 10.0.16 and file version 10.0.1626.57010. Each matched the corresponding installed Desktop DLL by SHA-256. Importer ships no private copies and resolves these from Windows Desktop 10. Neither deployment declares a .NET 8 runtime requirement. These are file and manifest checks. Interactive assembly loading remains unobserved.

## Preservation and hosted verification

Compared sorted, case-sensitive relative paths, byte sizes and SHA-256 hashes before migration and after testing. All 476 files matched, including 470 under `artifacts/publish/win-x64`, two under `artifacts/installer` and four under `artifacts/release`. No release, installation, production data access or deployment was performed.

PyYAML 6.0.4 parsed both workflows. Structural comparison with the starting commit confirmed only the described SDK, runtime and smoke changes. Both runtime checks passed locally. Triggers, permissions, action versions, release steps and artifact handling remain unchanged.

[Push build 49413434459](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49413434459) succeeded for `075c157` on Windows. Job `152094604035` selected SDK 10.0.405 and listed Desktop 10.0.16. Release built with zero warnings and errors. The `net10.0-windows` Release smoke DLL passed 52 sections and 860 assertions. The manual release workflow was not dispatched.

## Interactive verification pending

No disposable interactive Windows profile was available. Neither application was launched against the owner's settings. The product owner can complete UAT as follows.

1. Use a disposable Windows x64 profile with Desktop 10, no production shares or synchronized settings, and an empty test directory. Use the isolated publishes without installing them.
2. Open Generator, confirm a responsive main window, create a synthetic project and preview a sample report. Close normally and confirm the process exits.
3. Open Importer, confirm a responsive main window and select only synthetic input and test destinations. Close normally and confirm the process exits. Record both outcomes and any startup or shutdown errors.

## Rollback

On a clean `modernization/net10` checkout, use `git revert 075c1578fd2143c91334a3b44f5155f83321970a` to undo the complete implementation while retaining this record. Restore the .NET 8 Desktop prerequisite for local tests. Repeat the fresh solution and utility restores, Debug and Release builds and baseline smoke checks using `net8.0-windows`. Verify the 52 sections, 860 assertions and unchanged release inventory before publishing a reviewed revert on the same branch. No changes to main, the baseline tag or the installed application are needed.
