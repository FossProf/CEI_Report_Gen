# M10.1 Installer audit and migration assessment

17 December 2026 • `modernization/net10` • clean starting commit `0355aa5c64c1dee311497fe4f59b98595e340ac8`

## Decision

**Assessment complete. Hold migration pending owner authorization.** Prefer the matched WiX SDK and UI extension **7.0.1** after commercial clearance. WiX 5 consumer security servicing has expired. WiX 6.0.2 leaves less than two months of consumer servicing. The likely code change is small, but validating the installed product is substantial work. Three decisions precede release preparation.

1. Establish who uses the official binaries, whether maintenance fees apply, and who can authorize explicit EULA acceptance. No eligibility determination, acceptance, purchase or migration occurred.
2. Resolve the difference between authored and shipped UI. The historical MSI has no authored directory-selection dialogs. Decide whether preserving that behavior or enabling the intended dialog is the acceptance target.
3. Assign a higher three-field MSI version before distributing a new build. The preserved .NET 8 package and current .NET 10 source both say 0.4.0-alpha. With equal-version replacements enabled, either could displace the other.

### Evidence boundary

Reviewed M1–M9 history, M0 sections on dependencies, deployment and recovery, the current tracked files, ignored build residues and preserved release files. M0's WiX 5.0.2, UpgradeCode and candidate 7.0.1 were independently checked. Its .NET 8 assessment describes the earlier code. The [accepted M9.4 push](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50095792364/job/154454078533) verified both strict configurations, each with 53 sections and 868 assertions, and standalone utility compilation. The installer is outside that job.

| Evidence | Identity and limits |
| --- | --- |
| M0.1 source recovery | `main` and `baseline/pre-modernization` at `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`. This is newer than the preserved package source. |
| Preserved binaries | Both manifests identify Release win-x64 `c1b918267673658c92b4f71ebe41d4130a65b7ad`, 7 December 2026. M0.2 previously matched the installed Generator to this release. No fresh inspection of installed user state or claim about today's installed build. |
| Current checkout | Installer project, Product.wxs, build-installer and ReleaseCommon match that historical commit. The application framework, dependency set, smoke path and CI have changed. No MSI for the current checkout was built or inferred. |

## Build inventory and sequence

Repository-relative paths below identify the inputs. The installer is a separate SDK project, not one of the five solution projects or the standalone utility.

1. **Tracked orchestration.** `.github/workflows/release.yml` is manual only. Its `release-build` job on `windows-latest` uses immutable checkout v7.0.1, setup-dotnet v6.1.0 and upload-artifact v7.0.2 pins. Token access is contents read, checkout persistence off. It reads `global.json`, verifies stable SDK 10.0.4xx and Desktop 10.0.x, then runs `scripts/Test-DependencySecurity.ps1` for the six application and utility projects. The job invokes `scripts/build-release.ps1` with defaults. `.github/workflows/build.yml` is regression CI only.
2. **Tracked metadata.** `scripts/ReleaseCommon.ps1` reads `src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj`. Product SPINgen, company Cornerstone Engineering / CEI, Version 0.4.0, FileVersion 0.4.0.0 and InformationalVersion 0.4.0-alpha determine checks, package version and filenames. Git status and full/short HEAD are local. Release preflight rejects dirty state and a running Generator. The script cleans publish, installer, installer-staging, release and generated WiX source. `KeepArtifacts` only changes failure cleanup. Never run this against preserved outputs.
3. **Build.** Clean `CEI_Report_Gen.sln`, restore win-x64, build selected configuration (Release default) without restore, run its net10.0-windows smoke DLL, publish only Generator.App self-contained win-x64 without restore. `Properties/PublishProfiles/win-x64.pubxml` under the app specifies multi-file .NET 10, portable symbols and no ReadyToRun. The script passes explicit options without selecting the profile. The app references Generator.Core, embeds `assets/CEI_Cornerstone_Logo_No_Tagline_Transparent.png`, uses `Assets/AppIcon.ico` and copies `templates/CEI_Base_Template_Refined.docx` into Templates. `templates/Base_Template.docx` is not the selected payload.
4. **Publish and archive.** Check EXE, App/Core DLLs, template and product/file/informational versions. Generate `artifacts/publish/win-x64/release-manifest.json` with commit, versions, configuration, runtime and time. ZIP that tree before installer generation. `scripts/publish-release.ps1` forwards to the same release script with SkipInstaller. It is not a safe dry run.
5. **Harvest.** `scripts/build-installer.ps1` removes prior expected MSI and wixpdb, checks inputs, requires a commit string and compares version/file version and EXE metadata. It does not bind the manifest commit to HEAD. Sorted recursive publish files become one component and key-path File each in ignored `installer/CEI.ReportGenerator.Installer/GeneratedFiles.wxs`. It constructs directories, sanitizes IDs, escapes XML and writes UTF-8 absolute build paths. Local residue has 470 components and 470 files. This machine-specific intermediate must be regenerated only in isolated future builds. Stale private files could be harvested. Require a clean publish root, path allowlist, duplicate ID check and exact commit check before distribution.
6. **Link.** Tracked `installer/CEI.ReportGenerator.Installer/CEI.ReportGenerator.Installer.wixproj` and `Product.wxs` combine generated fragments with the icon, UI extension and SDK. `dotnet build` receives configuration and properties PublishDir, AppIconPath, ReleaseProductName, ReleaseProductVersion, ReleaseInformationalVersion and OutputPath. OutputType Package, Platform and InstallerPlatform x64, en-US, ICE61 suppressed. Ignored obj contains NuGet assets, generated props/targets, bind tracking, caches and intermediate outputs. Installer-staging is a cleanup path. The script requires a refreshed MSI at the expected path. Existence and time do not establish upgrade safety.
7. **Deliverables.** Generated `artifacts/installer/SPINgen_0.4.0-alpha_x64.msi` and sibling `.wixpdb`, `artifacts/release/SPINgen_0.4.0-alpha_win-x64.zip`, two SHA-256 sidecars and a separate release manifest with package hashes and stage flags. Upload `SPINgen_release_artifacts` includes publish/win-x64, installer/*.msi and release under artifacts. The separate WiX symbols are excluded from that upload. Documentation includes `docs/Deployment.md`, `docs/ReleaseGuide.md` and `docs/releases/` notes for 0.2.0, 0.3.0, 0.3.1 and 0.4.0 alpha. External inputs are Windows, PowerShell, Git, .NET SDK/runtime packs, NuGet packages and runner services. No signing key, standalone Heat step, Burn bootstrapper or tracked custom action project was identified.

## Preserved MSI and identity

Used the Windows Installer COM database API in read-only mode 0, SELECT queries and summary properties. No install session, package execution, extraction, repair or installation test. Reconstructed long relative paths through File → Component → Directory. **470/470** case-sensitive names and sizes matched publish. This compares table metadata, not individual extracted cabinet hashes.

| Record | Observed evidence and consequence |
| --- | --- |
| Property and summary | SPINgen, Cornerstone Engineering / CEI, 0.4.0, ProductLanguage 1033, ALLUSERS=1. Summary Installation Database, SPINgen 0.4.0-alpha installer, same author, x64;1033, schema 500, word count 2, security 2, WiX Toolset 5.0.2.0. Media 1 ends at sequence 470 with embedded `#cab1.cab`. |
| Product and package | ProductCode `{0AA198CD-EF00-416F-A8CE-515D442B1448}`, Summary Revision/PackageCode `{EF96A709-FA95-485A-81C2-4D8E2D3F932C}`. Neither is pinned in source. Expect generated ProductCode per build and fresh package identity for changed media. Do not copy these values into new authoring. Reopening the identical MSI tests maintenance, not a new equal-version product. See [Package defaults](https://docs.firegiant.com/wix/schema/wxs/package/) and [PackageCode rules](https://learn.microsoft.com/en-us/windows/win32/msi/package-codes). |
| Upgrade | Both MSI rows and source use **`8B29C486-81BF-49A5-94D0-D58A9D81186C`**. Keep stable. Unbounded lower through 0.4.0 inclusive, attributes 513, migrate features and set `WIX_UPGRADE_DETECTED`. Greater than 0.4.0, attributes 2, detect only via `WIX_DOWNGRADE_DETECTED`. Both properties secure, language and feature filters blank. LaunchCondition rejects detection of a newer product. |
| Sequence | UI and execute run FindRelatedProducts 25, LaunchConditions 100 and MigrateFeatureStates 1200. Execute validates at 1400, initializes at 1500, removes existing products at 1501, processes components at 1600, removes registry/shortcuts/files/folders at 2600/3200/3500/3600, installs files at 4000, creates shortcuts at 4500, writes registry at 5000, publishes product at 6400 and finalizes at 6600. Early removal inside the transaction permits rollback, subject to actual failure testing. |
| Directory and features | Per-machine x64, Windows Installer 5.0 and machine installation privileges. `ProgramFiles64Folder/SPINgen` is INSTALLFOLDER. 13 localized subdirectories and Templates. `ProgramMenuFolder/SPINgen` holds the Start Menu link. MainFeature, level 1, title SPINgen, 471 links and 471 distinct component GUIDs. No additional prerequisite check beyond downgrade detection. Self-contained app needs no separate Desktop runtime install. |
| Components | 470 file components with attribute 256, generated `Guid="*"` and file key paths. The EXE component is `{023F8819-467B-5A20-A569-CC1704453FCC}`. WiX derives auto GUIDs from eligible target key paths. Ordinal cmp_NNNN and fil_NNNN identifiers can shift when .NET runtime files change. EXE File ID is fixed. Compare by destination and key path rather than ordinal. Preserve GUIDs for equivalent resources, investigate moves and removed components, avoid directory-ID collisions. Wrong identity can leave stale files, duplicate ownership or break repair. [Component guidance](https://docs.firegiant.com/wix/schema/wxs/component/) |
| Shortcut and registry | ApplicationShortcutComponent `{5AB7A9D2-292B-44C7-8B74-697517A4C6AA}`, attributes 260. Non-advertised SPINgen link targets `[INSTALLFOLDER]CEI.ReportGenerator.App.exe`, working directory INSTALLFOLDER, AppIcon.ico also used for ARP. HKCU Software\SPINgen Installed DWORD 1 is the key path. A user-scoped marker for machine-wide resources needs second-user and elevated repair testing. No file-association tables or registration found. |
| Removal | Two RemoveFile entries in ApplicationProgramsFolder, mode 2, delete `*` and remove the folder. This can remove unrelated links or files placed in that specific menu folder. No equivalent wildcard targets projects or the application root. Test a foreign sentinel and evaluate narrowing separately. [RemoveFile rules](https://learn.microsoft.com/en-us/windows/win32/msi/removefile-table) |

**UI discrepancy.** Product.wxs puts `ui:WixUI` with WixUI_InstallDir in a separate fragment with no apparent reference from Package. The preserved database has InstallUISequence and ExecuteAction but no Dialog, Control, ControlEvent, Binary or CustomAction table. No authored directory picker is established by that MSI. An unlinked fragment is a plausible cause. Inspect linker sections in an isolated build. If a picker is required, explicitly link it from Package as in the [WixUI documentation](https://docs.firegiant.com/wix/tools/wixext/wixui/) and review dialog license text, validation custom actions and new embedded resources separately. Do not accidentally add a sample EULA.

**Upgrade hazard.** [Windows Installer compares three version fields](https://learn.microsoft.com/en-us/windows/win32/msi/productversion). A fourth field or alpha label cannot protect a newer build. `AllowSameVersionUpgrades=yes` plus `afterInstallInitialize` lets a different ProductCode with equal numeric version replace installed files, including in reverse. The old MSI retains its own policy even if future authoring changes. Avoid equal release versions. Retain family, scope and architecture. Changing these may strand the old registration. Check custom INSTALLFOLDER continuity because no prior-location lookup is apparent. Review [MajorUpgrade scheduling](https://docs.firegiant.com/wix/schema/wxs/majorupgrade/), [Upgrade row flags](https://learn.microsoft.com/en-us/windows/win32/msi/upgrade-table) and [ICE61](https://learn.microsoft.com/en-us/windows/win32/msi/ice61) with suppression lifted in a diagnostic build before approving any exception.

## Payload and data ownership

The preserved publish inventory contains 462 DLLs, two EXEs (Generator.App and the runtime's createdump), two Generator PDBs, three JSON files (deps, runtimeconfig and publish manifest) and one DOCX. Generator.App and Generator.Core are present. Importer.App, Importer.Core, smoke tests, UpdateTemplateTags, SDK and build tools are outside the application payload. Localized resources and self-contained Microsoft.NETCore.App and Microsoft.WindowsDesktop.App **8.0.34** accompany this historical package. Its deps file records OpenXML 3.0.2, Drawing.Common 8.0.8 and Packaging 8.0.0. These are not the modern source dependencies. Keep both application PDBs and the WiX PDB under review for build path disclosure. The ARP icon is installer data, not an extra loose program file.

MSI manages the harvested files, shortcut, menu directory and registry marker. It does not classify arbitrary user files by content. Source boundaries checked in `AppIdentity.cs`, `ProjectLayout.cs`, `ProjectStore.cs`, `SignatureStore.cs`, `RecentProjectStore.cs` and `HistoricalImportCommitEngine.cs`:

| Resource | Expected behavior and risk |
| --- | --- |
| Projects and reports | Default Documents/SPINgen/Projects or chosen root. Preserve project.json, Reports/number/report.json, import-metadata.json, photos, attachments, working previews, drafts, finalized DOCX and historical archive/source documents including external references. No MSI component or removal path points at these default locations. Relocation, application writes and schema changes remain risks. |
| Templates and signatures | Preserve project Template.docx, project Signatures and external custom originals. Repair, upgrade and uninstall can service or remove the shipped Templates/CEI_Base_Template_Refined.docx. Do not store customization in the install tree or assume modified files survive servicing. |
| Settings and history | Preserve LocalAppData/SPINgen/settings.json, legacy LocalAppData/CEI Report Generator/settings.json and roaming AppData/CEIReportGenerator/recent-projects.json for every user. The HKCU Installed marker is distinct. First launch, legacy import and recent-list writes need separate before/after checks. |

No production data or settings were inspected. Unexpected overlap with an installation or shortcut folder must be resolved on a copy before servicing. Preserve external archives and linked resources even when absent from the default project layout.

## Tooling, support and compatibility

The local NuGet cache has WixToolset.Sdk and WixToolset.UI.wixext 5.0.2. SDK contents include wix.exe, wixnative.exe and Burn engines. PATH checks found no standalone wix, candle, light, heat or signtool. No global .NET tools or matching WiX Toolset/HeatWave uninstall registrations were found in the checked current-user and machine views. This is not a full disk inventory. No WiX command ran.

Rechecked [SDK versions](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/index.json), [UI extension versions](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/index.json), [official releases](https://github.com/wixtoolset/wix/releases/), [release notes](https://docs.firegiant.com/wix/whatsnew/releasenotes/) and [consumer lifecycle](https://docs.firegiant.com/wix/). The project generally services the current major and its predecessor for ten months after the next release. Routine fixes may wait for a major release. Contract support has its own dates and entitlements.

| Matched pair | Consumer security fixes through | Assessment |
| --- | --- | --- |
| 5.0.2 | 5 February 2026 | Existing build only. Expired consumer window. Retain as historical evidence. No evidence of extended contractual coverage. |
| [6.0.2](https://github.com/wixtoolset/wix/releases/tag/v6.0.2) | 5 February 2027 | Short contingency only if a demonstrated v7 blocker, commercial clearance, security review and a funded exit before expiry justify a second migration. No intermediate hop appears necessary. |
| [7.0.1](https://github.com/wixtoolset/wix/releases/tag/v7.0.1) | 5 February 2028 | Latest stable matching pair found. Published 26 October 2026. Addresses a security issue in a bundled .NET dependency. Prefer over 7.0.0. Recheck before adoption. No preview selected. |

**Hosts and targets.** [WiX supports SDK-style dotnet build](https://docs.firegiant.com/wix/using-wix/). The cached v5 CLI requests net6.0 with major roll-forward. [v6 CLI](https://github.com/wixtoolset/wix/blob/v6.0.2/src/wix/wix/wix.csproj) targets net6.0/net472. [v7 CLI](https://github.com/wixtoolset/wix/blob/v7.0.1/src/wix/wix/wix.csproj) targets net8.0/net472 with major roll-forward. [v7 SDK targets](https://github.com/wixtoolset/wix/blob/v7.0.1/src/wix/WixToolset.Sdk/tools/wix.targets) select net8.0 tasks for Core MSBuild. The Framework targets are alternatives, not end-user prerequisites. Expect .NET SDK 10.0.405 on Windows x64 to host these tasks. Verify actual runtime binding, native helper availability and Windows Installer validation on a clean Windows runner. An application-only green Build does not prove WiX compatibility. Do not give the native wixproj an application TFM.

InstallerVersion 500 describes Windows Installer 5.0, historically available from Windows 7. It does not make .NET 10 WPF supported on every such OS. Use supported x64 Windows 11 builds and only Windows 10 editions still covered by the [applicable Microsoft support matrix](https://learn.microsoft.com/en-us/dotnet/core/install/windows) and organizational policy. Reconcile the broad Windows 10/11 claim in Deployment.md. Do not claim ARM, x86, Server Core or unmapped OS compatibility. Record the actual `windows-latest` image each time.

**Migration mechanics.** Keep the v4 wxs and ui namespaces, native SDK project, extension reference, Package, Feature, existing UpgradeCode and explicit MajorUpgrade. WiX 6 introduced Package Id as an alternative for new identities. Do not switch this product to an inferred upgrade family. The [obsolete feature list](https://docs.firegiant.com/wix/whatsnew/obsolete/) and release notes describe Heat deprecation in v6 and removal in v7 and changes to relative Files harvesting. This generator emits explicit File elements with absolute sources, not Heat or Files globs. Keep that design for comparison. Recheck schema diagnostics, path escaping, icon binding, translated directories, deterministic key paths, extension loading, ICE results, en-US output layout, names and freshness checks. No known mandatory PowerShell, WXS or command-line change for the current harvest. An approved UI correction is separate. Version edits alone are insufficient for an unattended v7 build without approved EULA handling.

## Licensing decision required

This is a technical assessment, not a determination of organizational eligibility. Separate software rights, official binary maintenance terms, optional support and SPINgen end-user terms.

- **WiX 5.** Both cached 5.0.2 nuspecs declare [MS-RL](https://licenses.nuget.org/MS-RL), consistent with the [tagged license](https://github.com/wixtoolset/wix/blob/v5.0.2/LICENSE.TXT). Commercial use is permitted under its conditions. The official binary maintenance program began with v6. No v7 acceptance step applies retroactively.
- **WiX 6 and 7.** The [source license](https://github.com/wixtoolset/wix/blob/v7.0.1/LICENSE.TXT) remains MS-RL. The official NuGet manifests for [6 SDK](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/6.0.2/wixtoolset.sdk.nuspec), [6 UI](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/6.0.2/wixtoolset.ui.wixext.nuspec), [7 SDK](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/7.0.1/wixtoolset.sdk.nuspec) and [7 UI](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/7.0.1/wixtoolset.ui.wixext.nuspec) all identify OSMFEULA.txt and request license acceptance. [v6 terms v1.0](https://github.com/wixtoolset/wix/blob/v6.0.2/OSMFEULA.txt) cover revenue-generating use without the v7 dollar threshold. [v7 terms v1.1](https://github.com/wixtoolset/wix/blob/v7.0.1/OSMFEULA.txt) apply the fee to revenue-generating use by a user with at least US$10,000 annual gross revenue. The terms address separate support or maintenance payments to the maintainers. Do not assume internal use, free distribution, a particular support agreement or lack of direct app sales establishes exemption.
- **Commercial arrangements.** The [official FAQ](https://docs.firegiant.com/wix/osmf/faq/) lists FireGiant annual payment or GitHub Sponsors monthly payment. Under 20 employees, US$120/year or $10/month. From 20 to 100, $480/year or $40/month. Above 100, $720/year or $60/month. Recheck applicable terms and billing at approval. A separate support subscription is not automatically required. Self-compilation has distinct terms and would require its own supply-chain assessment. It is not proposed here.
- **Build authorization.** [WiX 7 acceptance](https://docs.firegiant.com/wix/osmf/) is explicit even if exempt or covered. Without it expect WIX7015. After authorization, use the approved CI/project mechanism for the AcceptEula property and wix7 identifier, or approved provisioning on every build host. A developer's machine state cannot be presumed on an ephemeral runner. The v6 terms also apply to use of official binaries despite lacking the v7 build check. No replacement binaries were acquired, no terms accepted and no payments made.
- **Redistribution.** Keep SDK, build tasks, extension tooling and validation utilities off the customer machine. Review any embedded WiX code, UI resources or custom actions separately. MS-RL requires corresponding source and license for distributed files containing covered code, preservation of notices and compatible distribution terms. Wholly independent SPINgen files can retain separate terms. Do not infer either blanket exemption or relicensing simply from use of a build tool. Review the actual cabinet, streams and bundled notices before release.
- **Microsoft and third parties.** The .NET SDK is [available for commercial development](https://dotnet.microsoft.com/en-us/platform/free). Windows runtime packs use [Windows product distribution terms](https://github.com/dotnet/core/blob/main/license-information.md). Review the [.NET Library License](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm) for app-only distribution, protective downstream terms, indemnification and branding limits. Inventory and deliver required runtime, WPF, OpenXML, other library and asset notices for MSI and ZIP. No separate notices file appeared in the 470-file inventory. Check embedded notices before drawing a compliance conclusion. Windows Installer is OS-provided. Keep Windows/SDK tools, SignTool and any optional Visual Studio tooling within their own licensed build environment.

**Owner inputs before M10.2:** identify the legal user and any contractors or distinct CI operators, how the software supports paid activities, applicable annual gross revenue threshold and headcount, and any existing maintainer agreement with scope and dates. Obtain procurement/legal confirmation of fee or exemption and coverage, an authorized acceptor and permitted acceptance mechanism, plus redistribution and notice approval. Resolve ambiguous revenue attribution with the maintainer. Record the decision outside version control without billing data. No migration while unresolved.

## Security coverage and signing

**Separate dependency graphs.** The six current application graphs resolve OpenXML and Framework 3.5.1. Generator.Core explicitly keeps System.IO.Packaging and System.Drawing.Common 10.0.16. The four non-WPF graphs also resolve Microsoft.Win32.SystemEvents 10.0.16. Only Generator.App's published closure, including runtime packs, belongs in this MSI. WiX is build-only. The installer assets list just WixToolset.UI.wixext 5.0.2. The SDK is resolved separately by MSBuild. An empty NuGet dependency list in the candidate manifests does not cover binaries packed inside those packages.

Checked [NuGet's advisory service](https://api.nuget.org/v3/index.json), [WiX security policy](https://github.com/wixtoolset/issues/security) and upstream notes. [CVE-2024-29187](https://github.com/advisories/GHSA-rf39-3f98-xr7r) affects the older SDK range below 4.0.5. No matching direct SDK/UI advisory for 5.0.2 or the proposed pair was evident in the feed. This is not clearance of the toolchain.

- The cached CLI dependency manifest names System.Formats.Asn1 6.0.0 in the high-severity [CVE-2024-38095](https://github.com/advisories/GHSA-447r-wph3-92pm) range. No standalone matching DLL was found in the cached SDK. Major runtime roll-forward and framework resolution can change what is loaded. Require actual assembly provenance and patched runtime evidence before closing this finding. Do not infer an exploitable installed app from a build manifest.
- The preserved app deps file names Packaging 8.0.0, a version in [CVE-2024-43483](https://github.com/advisories/GHSA-qj66-m88j-hmgj) and [CVE-2024-43484](https://github.com/advisories/GHSA-f32c-w444-8ppv) ranges. Its published DLL reports product version 8.0.34. Package metadata and serviced framework files differ. Treat the historical package as a controlled comparison input. Do not certify it for redeployment from these records.
- M9.3 audits the solution, SmokeTests, Importer.App and UpdateTemplateTags roots. It does not evaluate the wixproj, SDK resolver, bundled CLI, native executables, UI DLL, cabinet contents, signing tools or actual runtime pack files. After licensing approval, isolate a forced installer restore and prove [NuGet audit](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) participation with nonzero audited counts, no skips and negative controls. Report NU1901/2, block NU1900/3/4/5 and incomplete data. If the native project does not expose reliable counts, report that gap and seek authorization for an equivalent check. Separately inventory SDK/extension contents and loaded dependencies, verify package provenance/signatures, compare advisory ranges and vendor fixes, and inspect published runtime versions. Never equate a clean PackageReference scan with full tool coverage.

**Signature evidence.** Read-only Get-AuthenticodeSignature returned NotSigned for the preserved MSI, Generator EXE and both CEI DLLs, and for the local modern Release Generator and Importer EXEs. The historical runtime's createdump.exe returned Valid. ZIP returned UnknownError, which does not establish a valid ZIP signature. No detached signature, SignTool invocation, timestamping or certificate configuration was found in release automation. MSI Manufacturer and ARP branding do not authenticate a publisher. SHA-256 verifies integrity against a trusted reference only.

Plan an approved organization-validated code-signing identity with trusted chain and protected non-exportable key or managed signing service. Sign owned release binaries after publish and before ZIP/MSI creation. Sign the final MSI after linking, verify Authenticode chain and RFC 3161 timestamps using SHA-256, then generate final digests and authenticate the release manifest separately. Keep credentials out of PRs, scripts and logs. Gate any future signing permissions separately. A trusted signature supports publisher identification but [SmartScreen reputation](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation) can still trigger warnings. See [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool). No certificate acquisition or signing occurred.

## Proposed work and acceptance gates

### M10.2 — Toolchain migration after approval

1. Reconfirm release versions, advisories and ownership decisions. Use a disposable checkout with isolated empty outputs and approved feeds. Preserve the working release directory. Establish the expected UI behavior and numeric version strategy first.
2. Pin the two references in the wixproj together. Configure only the authorized acceptance mechanism. Keep identity, en-US, x64, existing version plumbing, payload generator and UI scope unchanged for the first comparison. No application retarget, extension expansion or permanent global WiX install.
3. Restore and build using the pinned .NET SDK on clean Windows and a non-production hosted equivalent. Capture loaded tools, version and output paths, warnings, validation and differences. Separate any UI linkage fix, validation policy or version bump for review. Stop on identity drift, license errors or unresolved high-risk dependencies.

### M10.3 — Compatibility and security verification

1. Use isolated baseline and candidate outputs with the same synthetic input tree to distinguish tool changes from the .NET 8 to 10 payload change. Check package provenance, audit coverage as above, native dependencies, notices and signing readiness. No substitution of an existing release artifact.
2. Diff summary, Property, Upgrade, media, sequence, registry, shortcuts, UI and removal records. Require unchanged UpgradeCode, intentional new ProductCode and PackageCode, expected product version, scope, component mapping and one feature. Examine ICE output including ICE61 and per-user key paths. Require reviewed rationale for any suppression.
3. Verify clean publish commit and hashes, exact cabinet paths and extracted hashes against the authorized publish tree, portable ZIP parity, removals and additions, template, runtime, resources, symbol policy and absence of private material. Test spaces, Unicode, sanitized ID collisions, stale output and mismatched manifest rejection. Confirm UI resources and license text. Produce reviewed baseline/candidate packages before any lifecycle tests.

### M10.4 — Isolated lifecycle matrix only after separate authorization

Use a disposable, checkpointed Windows x64 VM on a supported OS, isolated from production networks, host drives, cloud sync, clipboard and credentials. Transfer verified test media read-only, then disconnect it. Use local admin and standard accounts, no preinstalled .NET Desktop for the self-contained test. Retain snapshots before install, after baseline seeding and before each destructive case. A similarly isolated dedicated lab machine with verified reimaging is acceptable. [Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/) can check a short clean session but discards state on close. Use a persistent VM for upgrade chains, reboots and recovery.

Seed synthetic legacy and modern projects, imported archives, drafts, finals, images, signatures, attachments, custom templates, settings and recent entries. Include Unicode paths, a separate project root, a foreign menu link and external references. Hash every fixture and capture ACLs and timestamps before and after each transition, both before launch and after deliberate application writes. Collect sanitized verbose MSI logs, exit/reboot status, ARP inventory, component paths, versions and shortcuts. Avoid inventory methods that trigger repair.

| Scenario | Procedure and pass condition |
| --- | --- |
| Fresh install and launch | Test default, quiet and approved custom path. Exercise elevation, cancellation and a second user. Require one x64 registration, expected publisher/UI, working shortcut, correct template and launch without a shared runtime. Open a synthetic project, preview and finalize a copy. |
| Baseline upgrade | Install a verified copy of the preserved MSI inside the VM, create legacy fixtures, checkpoint and upgrade to a higher three-field version. Verify one product, correct path, removal of obsolete runtime files, settings and existing report compatibility. Inspect archives and imported metadata. |
| Equal version and downgrade | Separately rerun identical media for maintenance and a different ProductCode of equal version in both directions. Record current reverse-replacement risk. Require the approved policy before release. Attempt a genuinely lower three-field version and require rejection without file or registration changes. |
| Repair and locked files | Remove a managed file and shortcut in the guest. Test repair with and without original media, another user, running application and pending reboot. Check media prompts, HKCU marker, foreign link, restored payload and preservation of all external data. |
| Failure and recovery | Cancel before commit, then use controlled lab fault injection after old-product removal. Verify rollback restores a launchable prior product, one registration, correct versions and identical data. If rollback fails, stop, retain logs, revert snapshot and investigate. |
| Uninstall and reinstall | Uninstall under both account contexts on separate snapshots. Check ARP, shortcuts, registry, runtime residue and foreign sentinel. Reboot and reinstall, reopen prior projects and compare hashes. Unexpected data loss, duplicate installs, unexplained residue or silent data conversion blocks acceptance. |

### Recovery boundaries

[M0.1](Technical-Modernization-M0.1-Baseline-Protection.md) and [M0.2](Technical-Modernization-M0.2-Recovery-Checkpoint.md) identify three deferred protections. A local duplicate under obj or a synced folder is not independent protection.

- **Before lifecycle tests:** arrange an owner-approved independent release backup outside checkout and build trees, preserve the 476-file layout including both manifests, compare every size and SHA-256 and rehearse recovery of test media. Use copies and demonstrate VM rollback and synthetic data restore. Production backups remain deferred for a fully segregated synthetic lab. If isolation is uncertain, stop. No live data access is authorized.
- **Before deployment:** separately authorize and complete independent encrypted production backups of all users' projects, external assets, legacy/current settings and recent lists. Preserve permissions and multiple generations, verify counts and digests, rehearse isolated restoration and opening representative copies, establish recovery time and accountable sign-off. Retain trusted previous and candidate installers, logs and compatibility decisions.
- **Rollback:** Git recovers tracked source only. Revert future migration commits on the development branch. For a failed install first inspect transactional rollback. If a committed upgrade needs reversal, protect new work, use the tested removal/reinstall path with verified older media and verify one working installation. Downgrade prevention can block direct installation. Recover user data separately into a safe location, reconcile newer writes and validate old-reader compatibility before switching. Never overwrite the only copy. Reverting this assessment requires only a documentation revert.

## M10.1 application verification and preservation

Ran the unchanged `scripts/Test-DependencySecurity.ps1` once. Win-x64 and normal each reported 4/4, 3/3 and 2/2 audited across the overlapping project roots, with no known vulnerability findings. Normal `dotnet restore CEI_Report_Gen.sln` succeeded. Built the solution in Debug and Release and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj` in Release with `--no-restore -p:TreatWarningsAsErrors=true`. All three returned zero warnings and errors. Ran the corresponding Debug and Release `net10.0-windows` smoke DLLs separately. Each exited 0 with **53 sections and 868 assertions**. The utility was compiled only. All six projects retain net10.0-windows and both post-audit and final normal target trees matched the accepted snapshots. SDK selection remains 10.0.405 under latestPatch. No installer build, release script, installation, lifecycle exercise, signing, license acceptance or Release Build dispatch occurred.

All 476 files under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` matched by case-sensitive relative path, byte length and SHA-256 before and after assessment. Recomputed values agree with both sidecars and the release manifest.

| Package | SHA-256 |
| --- | --- |
| MSI | `88b75ae6e071dbc4f494996b52b6b8908df1c5ac6560304e3ba90efa83800e83` |
| ZIP | `cd10edc122ba3b727ce78bae3d94be483fa34485c3d5b1b2aaa28e8ae1b01146` |

The only tracked change is this assessment. The hosted Build for this documentation push is reported separately after publication. A successful application job does not remove the migration gates above.

## Appendix — cached WiX 5 build graph

The SDK's `wix.deps.json` (52 entries) and `WixToolset.BuildTasks.deps.json` (40 entries) describe logical dependencies, including project entries and runtime contracts. They do not assert that every listed file is present, selected at runtime or redistributed. CLI root references SourceLink.GitHub, Converters, Core, Core.Burn, Core.ExtensionCache, Core.WindowsInstaller and Data. BuildTasks directly references Microsoft.Build.Tasks.Core, SourceLink.GitHub, WixInternal.BaseBuildTasks.Sources and Dtf.WindowsInstaller. Remaining entries include transitive and framework dependencies. The UI extension DLL and targets are separate. Version labels below are verbatim manifest values, including internal 1.0.0 project labels.

**Both**

- 1.1.1 — Microsoft.Build.Tasks.Git, Microsoft.SourceLink.Common, Microsoft.SourceLink.GitHub
- 1.1.0 — Microsoft.NETCore.Targets
- 4.3.0 — runtime.native.System, System.Collections, System.Diagnostics.Debug, System.Globalization, System.IO, System.Reflection, System.Reflection.Primitives, System.Resources.ResourceManager, System.Runtime, System.Runtime.Extensions, System.Runtime.Handles, System.Runtime.InteropServices, System.Text.Encoding, System.Threading, System.Threading.Tasks

**CLI only**

- 5.0.2 — wix, WixToolset.Burn, WixToolset.Data, WixToolset.Dtf.Resources, WixToolset.Extensibility, WixToolset.Versioning
- 3.1.1 — Microsoft.NETCore.Platforms
- 13.0.3 — Newtonsoft.Json
- 6.10.1 — NuGet.Common, NuGet.Configuration, NuGet.Credentials, NuGet.Frameworks, NuGet.Packaging, NuGet.Protocol, NuGet.Versioning
- 4.3.0 — runtime.native.System.IO.Compression, System.Buffers, System.Diagnostics.Tracing, System.IO.Compression
- 6.0.0 — System.Formats.Asn1
- 4.7.0 — System.IO.FileSystem.AccessControl, System.Security.AccessControl, System.Security.Principal.Windows
- 1.8.1 — System.Reflection.Metadata
- 6.0.4 — System.Security.Cryptography.Pkcs
- 4.4.0 — System.Security.Cryptography.ProtectedData
- 4.7.1 — System.Text.Encoding.CodePages
- 1.0.0 — WixToolset.Converters, WixToolset.Core, WixToolset.Core.Burn, WixToolset.Core.ExtensionCache, WixToolset.Core.Native, WixToolset.Core.WindowsInstaller

**Build tasks only**

- 5.0.2 — WixToolset.BuildTasks, WixInternal.BaseBuildTasks.Sources, WixToolset.Dtf.WindowsInstaller
- 15.7.179 — Microsoft.Build.Framework, Microsoft.Build.Tasks.Core, Microsoft.Build.Utilities.Core
- 2.0.0 — Microsoft.NETCore.Platforms
- 4.0.12 — System.Collections.Concurrent
- 1.3.1 — System.Collections.Immutable
- 4.1.0 — System.Diagnostics.Tracing, System.Reflection.TypeExtensions
- 4.3.0 — System.Linq, System.Reflection.Extensions, System.Runtime.InteropServices.RuntimeInformation
- 4.0.1 — System.Linq.Parallel
- 1.3.0 — System.Reflection.Metadata
- 4.0.0 — System.Resources.Writer, System.Threading.Thread
- 4.1.1 — System.Runtime.Serialization.Primitives
- 4.4.0 — System.Text.Encoding.CodePages
- 4.0.11 — System.Text.Encoding.Extensions
