# SPINgen M0 — Technical modernization baseline

**12 December 2026 · PASS for audit scope · Implementation pending review**

## 1. Executive summary

Move the Windows product family to **.NET 10 LTS**. Microsoft ended support for .NET 8 and 9 on 10 November 2026. The installed SDK 10.0.405 is current for the 10.0 line. The current runtime patch is 10.0.16 and support runs through 14 November 2028 [1]. Building with this SDK still produces .NET 8 applications today.

**First decision.** Address two high-severity denial-of-service advisories in the resolved packaging library with one narrowly scoped dependency change. Then align SDK selection, protect existing file formats and retarget the full reference graph. Keep image processing, Open XML upgrades, WiX and UI changes independently reviewable. Do not release a new .NET 8 package as the modernization endpoint.

The graph finding is confirmed. Exposure of installed copies is unknown. An older local self-contained publish contains a different assembly version (§8). Keep A1 suspended. No AI, field notes, project document management or product changes are part of this plan.

## 2. Repository and environment baseline

| Evidence | Result |
| --- | --- |
| `git remote -v`, `git status --short --branch`, `git rev-parse HEAD` | [FossProf/CEI_Report_Gen](https://github.com/FossProf/CEI_Report_Gen), `main...origin/main`, initially clean, `341d695b2191cf93038f03d9a6ac0fe3a77a6ad3` |
| `git diff --stat e2e922f HEAD` | Only [accepted A0](UI-Modernization-A0-Audit.md) added, 185 lines. All build inputs unchanged from `e2e922fd71a9961f16467ed09ae2adaea4fb5f9b`. |
| `dotnet --info` | Windows 10.0.26200, x64, win-x64. SDKs 9.0.306, 9.0.321, **10.0.405 selected**. MSBuild 18.9.25, host 10.0.16. No workloads or global.json. Windows PowerShell 5.1.26100.10229 locally. |
| Microsoft.NETCore.App and Microsoft.WindowsDesktop.App | Both have 8.0.21, 8.0.34, 9.0.10, 9.0.23 and 10.0.16. |
| Microsoft.AspNetCore.App | 8.0.21, 9.0.10, 9.0.23 and 10.0.16. No ASP.NET application in this solution. |
| Application project metadata | Generator 0.4.0, file 0.4.0.0, informational 0.4.0-alpha. Importer 0.1.0, file 0.1.0.0, informational 0.1.0-alpha. See each App csproj lines 11–18. |

A0's SDK, target, product, window and resource baselines still apply. A0 §3 recorded successful restore, Debug and Release with zero warnings/errors and 51 sections with 785 success lines per smoke run. Six pre-existing template validation errors were tolerated with no new errors in 0–4 photo cases. These are **prior results**, not fresh M0 runs. M0 used existing restore assets, read-only package queries and property evaluation. No restore, build, publish, installation or production project access was required.

## 3. Framework assessment

`CEI_Report_Gen.sln` contains five Microsoft.NET.Sdk projects. Below, G and I mean `src/CEI.ReportGenerator` and `src/CEI.ReportImporter` respectively, followed by the indicated suffix. Each directory contains a matching csproj. The target change in every row is **net8.0-windows → net10.0-windows**. Keep the Windows boundary and existing output types. Risk describes regression impact, not a predicted compile failure.

| Project | Direct project references | Platform and API evidence | Compatibility assessment [2–4] |
| --- | --- | --- | --- |
| G.Core | None | Library without WPF/Forms. Windows GDI+ via `Services/ImageNormalizer.cs:8–50`, JSON and file replacement in `Services/JsonStore.cs:8–26`, DOCX in `Services/TemplateFiller.cs:80,999–1004`. | **High.** .NET 10 changes some Drawing exceptions and checks JSON property conflicts. Catch-all rotation fallback can return unmodified bytes silently. Verify orientation and persisted data as well as success codes. |
| G.App | G.Core | WPF WinExe, bundled logo and template. `Views/ReportEditorWindow.xaml.cs:214–218` reads in-process PhotoItem and FileDrop data. `GenerationErrorDialog.xaml.cs:31` under Views sets clipboard text. Settings use System.Text.Json. | **High.** .NET 9 disables BinaryFormatter. No direct use located. Check photo reorder, external drop, clipboard and startup. .NET 10 tightens WPF empty row/column declarations and invalid DynamicResource usage. No matching empty shorthand or dynamic references found. Load all eight views. |
| I.Core | G.Core | Library without WPF/Forms. `Services/HistoricalDocumentParser.cs:60` opens WordprocessingDocument read-only. Uses file scanning and extracted text. Windows constraint inherited through G.Core. | **High.** .NET 9 ZIP name/UTF-8 handling changed. Check non-ASCII archives, invalid DOCX handling, parser confidence, dates, source immutability and import outcomes. No direct platform blocker identified. |
| I.App | G.Core, I.Core | WPF WinExe with UseWindowsForms. `MainWindow.xaml.cs:4–10,40,70` aliases Forms and uses FolderBrowserDialog. | **Medium.** .NET 10 introduces MenuItem/ContextMenu ambiguity in mixed projects. No affected unqualified use found here. Compile generated XAML and verify both pickers, grid selection and import dialogs. |
| G.SmokeTests | G.App, G.Core, I.Core | Console Exe, no direct WPF/Forms flag. Release runtimeconfig requires WindowsDesktop through G.App. `Program.cs:20–41,2782,2836,3047` uses temp files, Open XML and validation. | **High gate impact.** Keep Windows runner and Desktop runtime. Verify validator differences, archive handling, settings and DLL invocation. Does not launch I.App. |

**Outside the solution.** `tools/UpdateTemplateTags/UpdateTemplateTags.csproj:5,12` is a sixth net8.0-windows executable referencing G.Core. Retarget and build it in the same change. Never run it on the production template for verification. The separate WiX project consumes publish files and has no application TFM to change.

**Language and package independence.** The default changes from C# 12 to C# 14. Keep inferred language versions. Check new overload resolution, extension methods and contextual `field` in property accessors during compilation. Ordinary parser parameters named field do not warrant a rewrite. No preview features or syntax cleanup. .NET 10 targeting requires SDK 10 or a compatible newer SDK and VS 18.0+ for supported Visual Studio targeting [2]. The current package assets are consumable candidates on a higher Windows TFM. No mandatory direct package upgrade was identified for compilation. Retarget separately after the security fix. Re-evaluate .NET 10 pruning, NU1510, framework-provided assemblies and publish resolution before asserting compatibility. No migration build was performed.

## 4. Dependency inventory

Verified on 12 December 2026 against NuGet.org and local `src/*/obj/project.assets.json`. Only the two Core projects declare application packages. G.Core csproj lines 11–14 and I.Core lines 14–16 contain three references to two IDs. The installer adds one extension and an SDK version outside the solution.

| Direct input | Current → latest stable | Support and advisory result | .NET 10 implications, recommendation and verification |
| --- | --- | --- | --- |
| DocumentFormat.OpenXml (both cores) | 3.0.2 → **3.5.1** [5] | Active upstream, no formal 3.0.2 servicing promise verified. No direct advisory or deprecation reported. Transitive finding below. | Current net8 assets are candidates. 3.5.1 supplies net10 assets. Already on 3.x, so the 3.0 package abstraction break predates this update. No required call-site rewrite identified. Update both together later. Compare validation messages, parts, relationships, headers, signatures, photo tables and historical parsing. |
| System.Drawing.Common (G.Core) | 8.0.8 → **11.0.1** overall, **10.0.16** on 10.x [6] | Windows only. Treat 8.x as past the associated runtime support window. No direct advisory or deprecation reported. | Prefer serviced 10.x for the target. Verify whether Core still needs its explicit reference independently of Desktop. .NET 10 can throw ExternalException for some former OutOfMemoryException cases. Test the actual encoded bytes, EXIF stripping, rotation, malformed input and file handle release. Keep GDI+ for this migration. |
| WixToolset.Sdk (MSBuild SDK) | 5.0.2 → **7.0.1** [8] | WiX 5 consumer security fixes ended 5 February 2026. No advisory banner seen on pinned NuGet page. Outside solution scan. | Build-time tool, independent of app TFM. Verify SDK resolution under .NET 10, generated components, WiX 7 terms and clean packaging. No compatibility guarantee established for 5.0.2 on the future pipeline. |
| WixToolset.UI.wixext (installer PackageReference) | 5.0.2 → **7.0.1** [8] | Same expired WiX 5 consumer window. No advisory banner seen. Full installer exposure unverified. | Move with SDK. Check schema, WixUI_InstallDir, custom path, icon, repair, upgrade, uninstall and ICE validation. WiX 7 consumer fixes run to 5 February 2028. Review binary distribution terms and OSMF/EULA requirements before adopting. |

### Resolved transitive packages

All five solution assets contain the same five package IDs. A direct dependency of one project also flows transitively to its consumers. These are resolved versions, not an inventory of every runtime binary.

| Chain | Resolved | Stable registry comparison and disposition |
| --- | --- | --- |
| OpenXml → DocumentFormat.OpenXml.Framework | 3.0.2 | 3.5.1. Let the parent select its matching framework. No advisory reported. |
| Framework → System.IO.Packaging | **8.0.0** | 11.0.1 overall. **8.0.1** is the patched 8.x floor for both findings [7]. Framework 3.5.1 requires ≥8.0.1 on net8 and ≥10.0.2 on net10 [5]. Verify the actual selected version after each change. |
| Drawing.Common → Microsoft.Win32.SystemEvents | 8.0.0 | 11.0.1 overall. Drawing 10.0.16 requires ≥10.0.16. No advisory reported. Follow the parent unless a specific finding demands intervention. |

The existing tool assets include Packaging 8.0.0 but omit Drawing despite the current G.Core reference. Treat them as potentially stale and restore separately during implementation. Existing installer assets list only the UI extension. SDK-internal tools and the self-contained runtime packs require separate release inventory.

## 5. Build and compiler assessment

`CEI_Report_Gen.sln` offers Debug/Release with Any CPU and x64 solution configurations. x64 maps to Any CPU project configurations. The release RID supplies the deployment architecture. All five csproj files enable nullable and implicit usings. No explicit LangVersion, baseline analyzer package, warning override or deterministic override was found.

Evaluated G.Core with `dotnet msbuild src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj -getProperty:LangVersion,AnalysisLevel,EnableNETAnalyzers,Deterministic,TreatWarningsAsErrors,WarningsAsErrors,NuGetAudit,NuGetAuditMode,NuGetAuditLevel,WarningLevel,RestorePackagesWithLockFile,TargetPlatformVersion`. These SDK defaults were sampled on G.Core, not independently measured on each project.

| Observation | Incremental decision |
| --- | --- |
| LangVersion 12.0, AnalysisLevel 8.0, warning level 8, .NET analyzers enabled, deterministic true | Adopt target defaults first. Record .NET 10 warnings by ID and project. Keep SDK analyzers. Deterministic compilation does not make timestamped ZIP/MSI builds reproducible. |
| TreatWarningsAsErrors false, specific NU1605 and SYSLIB0011 errors | Keep existing guards. No global escalation. Consider individual rules only after Debug, Release, publish and installer baselines. |
| No global.json, SDK follows environment | Pin a serviced 10.0.4xx minimum such as 10.0.405 with latestPatch and prereleases disabled. Provision that band in CI, log selected version and schedule servicing reviews [2]. |
| No tracked Directory.Build.props or .editorconfig | Introduce shared properties only when policy diverges. Scope to src or condition on C# projects to avoid WiX. Add targeted diagnostic severities without reformatting files. |
| No Directory.Packages.props, NuGet.config or packages.lock.json. RestorePackagesWithLockFile unset | Inline versions currently suffice. Consider central management for duplicated Open XML versions only if drift appears. Pilot lock files at executable roots with locked CI restore after validating plain and win-x64 graphs. Keep WiX separate [9]. |
| NuGetAudit true, mode direct, level low | Use explicit transitive audit now. Targeting net10 defaults to all. Monitor audit source failures separately from clean scans [9]. |

## 6. CI/CD assessment

| Entry point | Current behavior | Migration dependency |
| --- | --- | --- |
| `.github/workflows/build.yml:3–27` | Push/PR, windows-latest, checkout@v4, setup-dotnet@v4 requests 8.0.x, restore solution, Release --no-restore, execute hardcoded net8.0-windows smoke DLL. | Install SDK 10 explicitly. While targeting 8, also supply Desktop 8 for smoke execution. Verify selected SDK. Make DLL path track TFM. Add explicit tool build and advisory reporting separately. |
| `.github/workflows/release.yml:3–30` | Manual dispatch, same runner and setup, pwsh runs build-release.ps1. upload-artifact@v4 uploads publish directory, MSI glob and release folder as SPINgen_release_artifacts. | Align SDK with build job. Check downloaded tree, hashes and missing output handling. No automated installation or GitHub release publication. |
| `run-current-commit.ps1:17,44–55` | Restores, builds and runs Generator from a configuration-specific net8.0-windows path. | Change the launch path with the target. Check on disposable profile only. |
| `scripts/ReleaseCommon.ps1:10–49,128–185,203–279` | Reads raw Generator csproj properties, Git metadata, guards cleanup paths, checks executable product/file/version prefix and computes SHA-256. | Moving version properties to shared props would bypass this XML reader. Keep source metadata in place. |
| `scripts/build-release.ps1:22–128,134–224` | Dirty/running-app guards, cleanup, clean, win-x64 restore, build, optional smoke, Generator-only self-contained publish, required files and executable checks, manifest, ZIP, optional MSI, hashes and final manifest. | Line 29 always selects **Release** even with Debug requested. A stale Release test could run or the DLL could be absent. Handle configuration independently. KeepArtifacts controls failure cleanup, not initial cleanup. |
| `scripts/publish-release.ps1:1–19` | Delegates to build-release with SkipInstaller and forwards configuration, SkipTests, KeepArtifacts and AllowDirty. | Verify portable parity. Do not use bypass flags for acceptance. |
| `scripts/build-installer.ps1:17–75,157–205` | Validates publish manifest, EXE, DLL, template and icon. Generates ignored GeneratedFiles.wxs recursively and invokes dotnet build on wixproj with metadata. Checks MSI existence and freshness. | Commit string must exist but is not compared to HEAD here. Verify provenance before standalone packaging. |

**Tool alternatives [10].** Latest stable releases observed were actions/checkout **v7.0.1**, actions/setup-dotnet **v6.1.0** and actions/upload-artifact **v7.0.2**. The v4 tags are moving references. Their resolved SHAs and hosted execution status were not measured. Review major changes and runner requirements one action at a time, pin reviewed full SHAs, minimize permissions and verify checkout metadata, SDK paths and artifact layout. The current runner table maps windows-latest to Windows Server 2025 x64 with VS 2026. Consider an explicit image label during cutover. Hosted pwsh is unpinned. PowerShell **7.7.1** was the latest stable release observed. Record the actual runner version before relying on it.

## 7. Installer and deployment assessment

- **Deployment modes.** Local Release runtimeconfig files request Microsoft.NETCore.App and Microsoft.WindowsDesktop.App 8.0.0 for framework-dependent execution. `src/CEI.ReportGenerator.App/Properties/PublishProfiles/win-x64.pubxml:3–10` sets Release, net8.0-windows, win-x64, self-contained, multi-file, ReadyToRun off and portable symbols. The script independently specifies RID, output and self-contained mode. No Importer publish or MSI path found. Keep existing distribution scope. Republish self-contained builds for runtime patches [11].
- **Names and contents.** `artifacts/publish/win-x64/` includes the Generator, runtime, `Templates/CEI_Base_Template_Refined.docx` and release-manifest.json. Expected outputs are `artifacts/installer/SPINgen_0.4.0-alpha_x64.msi` and `artifacts/release/SPINgen_0.4.0-alpha_win-x64.zip` plus SHA-256 sidecars and release manifest. Product and informational version control names. MSI uses numeric Version. Check published symbols and payload contents before distribution.
- **WiX.** `installer/CEI.ReportGenerator.Installer/CEI.ReportGenerator.Installer.wixproj:1–14` sets x64, en-US, Package and suppresses ICE61. `Product.wxs:1–55` uses the v4 XML namespace with SDK 5, per-machine scope, InstallerVersion 500, embedded cabinet, selectable ProgramFiles64Folder/SPINgen and Start Menu shortcut. Keep UpgradeCode `8B29C486-81BF-49A5-94D0-D58A9D81186C` stable. Generated file components use automatic GUIDs. Compare component identities and removed runtime files between versions.
- **Upgrade risk.** MajorUpgrade schedules removal after InstallInitialize and blocks numerically older packages but permits same-version upgrades. MSI compares the first three numeric fields [8]. Alpha labels and a fourth component cannot reliably order releases. Require increasing numeric versions for production upgrades and review ICE61 separately. Exercise equal-version reinstall, lower-version rejection, repair and forced failure rollback in a VM.
- **Uninstall and preservation.** The shortcut component uses an HKCU marker despite per-machine installation and wildcard cleanup inside its Start Menu folder. Test across admin and standard accounts. No authored removal of user data found. Preserve `%LOCALAPPDATA%\SPINgen\settings.json`, legacy `CEI Report Generator` settings fallback, Documents/SPINgen/Projects, custom roots, signatures, reports, originals, photos, logs and archives. See `AppIdentity.cs:7–27` and `ApplicationSettingsStore.cs:18–55` in G.App. Compare hashes and settings before and after upgrade and uninstall. Prove this under controlled conditions before release.
- **Windows support.** TargetPlatformVersion 7.0 is an SDK API baseline. Check actual fleet editions against Microsoft's support table [11]. The generic Windows 10/11 guidance in `docs/Deployment.md` needs qualification for serviced editions, especially Windows 10. Require supported x64 machines and test without a preinstalled .NET runtime.

## 8. Security assessment

**Confirmed high-severity graph finding.** Both [CVE-2024-43483](https://github.com/advisories/GHSA-qj66-m88j-hmgj) and [CVE-2024-43484](https://github.com/advisories/GHSA-f32c-w444-8ppv) cover System.IO.Packaging 8.0.0. NuGet reported these same two advisories in every project. DOCX generation and historical import process packaged documents. Treat third-party archives as a priority for review. No exploitability test or incident evidence.

Ran these read-only queries against A0 restore assets with SDK access and NuGet.org plus the configured local Microsoft SDK feed. No implicit restore.

```powershell
dotnet package list --project CEI_Report_Gen.sln --no-restore --include-transitive --vulnerable
dotnet package list --project CEI_Report_Gen.sln --no-restore --include-transitive --outdated
dotnet package list --project CEI_Report_Gen.sln --no-restore --include-transitive --deprecated
```

The vulnerability query returned findings even with successful command completion. Inspect results explicitly in CI. The deprecated query returned none. Neither proves lifecycle support. No dedicated audit gate, dependency-update configuration or package locks were found in tracked files. Repository-hosted security settings were not verified.

**Runtime distinction.** The A0 Generator Release deps file lists Drawing 8.0.8 and no standalone Packaging runtime entry. A pre-existing ignored `artifacts/publish/win-x64/release-manifest.json` identifies **c1b9182**, a different commit. Its Packaging and Drawing DLL product versions both read 8.0.34. Neither sample establishes which library customer machines load. Verify actual module versions in both apps, the utility and the new ZIP/MSI. Do not treat an older artifact as current release evidence.

**Additional findings.** Unsupported .NET 8 and expired WiX 5 consumer servicing remain separate from known CVEs. No direct BinaryFormatter, WebClient or HttpWebRequest usage found in application sources. Review build diagnostics for newly obsolete APIs. `docs/Deployment.md` describes signing as future work. Hashes detect content changes but do not authenticate the publisher. Consider separate signing and provenance work. No review of external signing infrastructure or enterprise support agreements.

## 9. Regression protection

Existing automation is `src/CEI.ReportGenerator.SmokeTests/Program.cs`. Existing manual procedures are `docs/ReleaseGuide.md:41–53` and the clean-machine checklist in `docs/Deployment.md`. Manual instructions are coverage plans, not evidence of completed VM tests.

| Workflow | Current evidence | Gap to close using isolated copies |
| --- | --- | --- |
| Startup and settings | Lines 41–174, 549 onward cover defaults, round trips, legacy fallback and readiness. Manual Start Menu launch and reopen. | Launch both apps with clean, migrated and malformed settings. Check last-project reopen and cancelled dialogs. |
| Existing project loading and creation | 959–1299 cover nested roots, signatures, rename, numbering and relative paths. Manual create/open. | Use sanitized previous-release projects, moved folders, Unicode paths and unavailable signatures. Compare JSON meaning and unknown-field behavior. |
| Report creation and editing | Draft factory before 751, preview 1390 onward, draft/final workflow 1474 onward. Manual create. | Edit, copy, cancel, save, reopen and confirm finalized records remain protected. Check temperature settings and offline errors. |
| Photos and Word output | 1301–1473 and 2782–3050 cover 0–4 photos, captions, geometry, signatures, logos, placeholders and validation. Manual portrait/landscape reports. | Verify EXIF 1–8, corrupt images, drag/reorder, large photos, Word pagination and absence of repair prompts. Compare normalized parts and error identities, not ZIP bytes alone. |
| Finalization and compatibility | 1474–1813 cover collisions, ownership, rollback and file naming. Manual zero-photo finalization. | Reopen old drafts and finals, compare media hashes and simulate locked output. Preserve old readers where required. |
| Search | 751–958 and 1814 onward cover queries, match snippets and historical index. | Exercise Reports/Search switching, sorting, navigation, dates and locale-sensitive text against a fixed corpus. |
| Historical import | 1814–2183 onward and 2309–2577 cover scan, parsing, review, collisions, staging and archive protection. | Run actual picker, review corrections and batch import on sanitized legacy DOCX. Verify source hashes and search results afterwards. |
| Installer | Release script validates files, versions and hashes. Manual clean install, launch, generate, uninstall and project retention. | No automated upgrade proof. Run prior MSI → candidate, repair, reinstall, downgrade, rollback, multi-user and portable launch with no SDK or Desktop runtime preinstalled. |

## 10. Identified risks and blockers

1. **High, confirmed:** vulnerable package resolution and unsupported runtime. Prioritize remediation and migration. Installed module exposure remains unknown.
2. **High, structural:** a net8 consumer cannot reference a net10-only library. Omitting the utility, hardcoded smoke paths or release profile could leave a green solution with a broken workflow.
3. **High, behavioral:** validation compares normalized XPath and descriptions. Library changes can alter those strings. Rotation fallback can mask image regressions. Preserve fixtures and review all differences.
4. **High, release gate:** no verified .NET 10 MSI, upgrade matrix, customer OS inventory or WiX 7 terms decision. These require evidence before rollout. No blocker to the limited M1 proposal.
5. **Medium:** drifting hosted images, unlocked restores and the Debug/Release path mismatch weaken reproducibility. No evidence of a necessary schema change or a need for a UI rewrite.

## 11. Proposed modernization roadmap

Each row is a separate review. **B** means clean restore, Debug and Release solution builds, both smoke DLLs from the correct configuration, independent utility build and transitive advisory scan. **R** adds clean win-x64 release pipeline, manifest and hash checks, installed/portable module inventory and the §7 VM matrix. Use disposable data throughout. Preserve prior signed-off artifacts and VM snapshots. Rollback refers to reverting the affected slice on its parent baseline and rerunning its checks. Do not downgrade a live project or redistribute known-vulnerable builds.

| Slice and objective | Expected files and prerequisites | Exclusions and risk | Verification and acceptance | Rollback |
| --- | --- | --- | --- | --- |
| **M1** Resolve Packaging advisories | G.Core csproj, M0 review | No TFM, parent upgrades or other code. Medium | B plus §12. Neither advisory remains. | Remove only the new reference in an isolated branch and hold release. |
| **M2** Align SDK selection | global.json, both workflows, README prerequisites. After M1 | No TFM or action major changes. Low | B on local and hosted Windows. Both select serviced 10.0.4xx and can run net8 Desktop tests. | Restore prior workflow inputs and remove pin together. |
| **M3** Protect compatibility | SmokeTests/Program.cs, sanitized fixtures and manual checklist. After M2 | No new framework or product edits. Low | B and §9 reference cases pass on unchanged net8 behavior. Record semantic outputs and pre-existing validator identities. | Revert fixture and test additions together. |
| **M4** Fix configuration-specific smoke invocation | scripts/build-release.ps1. After M2 | No packaging policy or SDK change. Low | Clean Debug and Release runs each use their own DLL without stale outputs. | Restore script and restrict verification to Release. |
| **M5** Retarget Windows graph atomically | Five src csproj, utility csproj, win-x64.pubxml, build.yml smoke path, build-release.ps1, run-current-commit.ps1, README. After M2–M4 | No package upgrades, WiX edits, syntax cleanup or UI. High | B, R and §9. All consumers build, runtime is serviced 10.x, no unexplained warnings or data changes. Record any package pruning. | Revert the entire target/path set. Retain M1. |
| **M6** Align Drawing | G.Core csproj. After M5 | No image algorithm or Open XML changes. High | B and published EXIF matrix. Confirm expected dimensions, bytes for untouched files, orientation and handle release. | Restore prior Drawing declaration and validate outputs. |
| **M7** Upgrade Open XML together | G.Core and I.Core csproj. After M5, separate from M6 | No template changes, validator suppression or importer rule changes. High | B, DOCX comparisons, Word review and importer corpus. No unexplained validation or parse differences. | Restore both parent versions and prior secure Packaging constraint. |
| **M8** Remove redundant temporary constraint if proven safe | G.Core csproj. After M7 | No other version changes. Low | B and inspect RID assets. Accept only if every graph remains patched and published modules pass review. | Reinstate the constraint if needed. |
| **M9** Refresh Actions and audit reporting | Workflow YAML. After M2, one action or gate per review | No SDK/TFM changes. Medium | Run PR and dispatch jobs. Verify exact SHA, selected SDK, alert handling, contents and hashes. | Revert individual workflow change. |
| **M10** Refresh installer tooling | wixproj and only required Product.wxs/build-installer.ps1 compatibility edits. After M5 and WiX terms review | No new product identity, data paths or upgrade policy. High | R. Preserve UpgradeCode, shortcuts and user data. Require clean component and ICE review. | Restore paired tool versions and VM snapshot. Block unverified MSI. |
| **M11** Ratchet standards selectively | Scoped .editorconfig or Directory.Build.props, then lock files and CI in separate reviews. After stable M5–M10 results | No mass fixes, blanket warnings-as-errors or automatic centralization. Low per review | B plus plain/RID locked restores. Accept only reviewed diagnostics and reproducible graphs. | Remove the specific rule or lock policy and matching CI option. |

**Atomic boundaries.** Pair SDK selection with provisioning. Move the six TFMs and all live TFM-dependent paths together. Both workflows must already supply SDK 10 before M5. Retire transitional .NET 8 setup after successful cutover. Keep SDK and UI extension majors aligned in WiX. If WiX 5 cannot package on SDK 10, validate M10 independently against unchanged application payloads before approving M5 for release. Keep numeric release versioning and installer policy changes in their own reviews.

## 12. Recommended M1 scope

**One dependency, one expected file.** Add a direct `System.IO.Packaging` 8.0.1 minimum to `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`. Every other solution project and the utility reference this library directly or transitively. This is the smallest proposed change to move the shared graph above both affected ranges. It is a short-term constraint pending the 10.x migration. Verify the current advisory feed again at implementation time.

1. Capture the before graph for solution, standalone tool and win-x64 restore. Add the reference only in a future approved slice. Do not use PrivateAssets to hide it from consumers.
2. Run B. Inspect every assets file and repeat the §8 vulnerability query after fresh restores. Require no affected resolution, no downgrade, no new security finding and no unrelated direct changes. If the single reference fails to propagate, stop and review the competing path before widening scope.
3. Compare zero- and multi-photo generation, validation identities, historical parse/import and archive hashes. Inspect the self-contained publish separately. Require no report, project, settings or UI behavior change.
4. Keep existing Core parent package versions, app metadata, CI, installer, template and targets unchanged. Do not release solely on a clean dependency report. If verification fails, withdraw the patch candidate and retain the security issue as open.

## 13. Sources and verification dates

All source checks below were performed **12 December 2026**. Version numbers capture the stable listings observed on that date. Recheck servicing and advisories before each implementation. Repository evidence uses the commit in §2. Generated files are local observations only.

1. Microsoft [support lifecycle](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) and [.NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
2. Microsoft [SDK and Visual Studio compatibility](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs), [global.json](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json) and [C# defaults](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning).
3. Microsoft [.NET 9 changes](https://learn.microsoft.com/en-us/dotnet/core/compatibility/9.0) and [.NET 10 changes](https://learn.microsoft.com/en-us/dotnet/core/compatibility/10), including Windows desktop and serialization sections.
4. Microsoft [NU1510 and package pruning](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/10.0/nu1510-pruned-references).
5. NuGet [Open XML 3.0.2](https://www.nuget.org/packages/DocumentFormat.OpenXml/3.0.2), [stable listing](https://www.nuget.org/packages/DocumentFormat.OpenXml), [Framework dependencies](https://www.nuget.org/packages/DocumentFormat.OpenXml.Framework/3.5.1) and [upstream release history](https://github.com/dotnet/Open-XML-SDK/releases).
6. NuGet [Drawing 8.0.8](https://www.nuget.org/packages/System.Drawing.Common/8.0.8), [stable listing](https://www.nuget.org/packages/System.Drawing.Common), [10.0.16 dependencies](https://www.nuget.org/packages/System.Drawing.Common/10.0.16) and Microsoft [Windows restriction](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/6.0/system-drawing-common-windows-only).
7. NuGet [Packaging 8.0.0 advisories](https://www.nuget.org/packages/System.IO.Packaging/8.0.0), [8.0.1](https://www.nuget.org/packages/System.IO.Packaging/8.0.1) and the two linked Microsoft advisories in §8.
8. WiX [SDK](https://www.nuget.org/packages/WixToolset.Sdk), [UI extension](https://www.nuget.org/packages/WixToolset.UI.wixext), pinned [SDK](https://www.nuget.org/packages/WixToolset.Sdk/5.0.2) and [UI](https://www.nuget.org/packages/WixToolset.UI.wixext/5.0.2), [lifecycle](https://docs.firegiant.com/wix/), [release terms](https://github.com/wixtoolset/wix/releases) and [MajorUpgrade](https://docs.firegiant.com/wix/schema/wxs/majorupgrade/).
9. Microsoft [NuGet audit](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages), [restore and locking](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files) and [central management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management).
10. Official releases for [checkout](https://github.com/actions/checkout/releases/tag/v7.0.1), [setup-dotnet](https://github.com/actions/setup-dotnet/releases/tag/v6.1.0), [upload-artifact](https://github.com/actions/upload-artifact/releases/tag/v7.0.2), [PowerShell](https://github.com/PowerShell/PowerShell/releases/tag/v7.7.1) and [hosted images](https://github.com/actions/runner-images).
11. Microsoft [Windows support](https://learn.microsoft.com/en-us/dotnet/core/install/windows) and [deployment models](https://learn.microsoft.com/en-us/dotnet/core/deploying/).

## 14. Acceptance results

**PASS for discovery and documentation.** All five projects, standalone tool, package graph, compiler defaults, two workflows, five PowerShell entry/helper files, publish profile, WiX configuration and regression coverage were assessed. Stable versions and verification limits are recorded. M1 remains a proposal.

Only `docs/Technical-Modernization-M0-Audit.md` was added. No source, dependencies, SDKs, build files, workflows, installer, existing documentation, templates or production data changed. No commit or push. A .NET 10 build, deployed assembly inventory, hosted CI, interactive tests and installer upgrade validation remain future implementation gates.
