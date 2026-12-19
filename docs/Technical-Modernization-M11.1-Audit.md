# M11.1 Compiler, analyzer and dependency standards audit

19 December 2026 · `modernization/net10` · clean starting commit `a44a4c867c1a5612fad875e1a685ce388d66a7d1`

## Decisions for review

Keep inferred C# 14, nullable analysis, SDK default diagnostics and strict compilation on the three CI build commands. Share only proven common settings below the application directories. Address selected correctness risks before increasing diagnostic severity. Central package management is useful for aligning the two OpenXML consumers, with modest benefit at this size. Pilot separate normal and win-x64 lock files before enforcing locks. **A single shared restore shape failed in both directions with NU1004.** The isolated two-file-per-project trial preserved the existing dependency targets.

No standard was adopted in this audit. The only repository change is this document. Installer work remains on hold. The WiX SDK and UI extension stay at 5.0.2. Generator 0.5.0-alpha is a future decision, not a current build value. No license acceptance, installer build, packaging, deployment or production project access occurred.

### Evidence and prior decisions

Reviewed the M0 technical and recovery records, M1–M9 implementation history and the accepted M10 assessments. M0’s .NET 8 measurements are historical. M1 and M7.1 established the Packaging floor, M2 selected the SDK, M3–M4 established compatibility and configuration-specific smoke coverage, M5 changed all six targets, M6 changed Drawing, M7.2 and M7.2.1 established OpenXML 3.5.1 and malformed-document guards, and [M8](Technical-Modernization-M8-Implementation.md) showed why removing Packaging changes four graphs. M9.1–M9.4 pinned actions, restricted credentials, enforced audits and added strict sequential builds. The only changes after M9.4 through the starting commit were [M10.1](Technical-Modernization-M10.1-Audit.md) and [M10.1.1](Technical-Modernization-M10.1.1-Licensing.md) documentation. Installer licensing, recovery preparation and lifecycle verification remain separate gates.

The [accepted hosted Build](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50220326781/job/154886042949) selected SDK 10.0.405 and Desktop 10.0.16. Both audit passes covered all six projects. Three compilations had zero warnings and errors. Each smoke DLL passed 53 sections and 868 assertions. The job reported read-only Contents and Metadata and disabled credential persistence.

## 1. Effective compiler inventory

Queried `dotnet msbuild <project> -p:Configuration=<Debug or Release> -getProperty:<names> -getItem:Analyzer` on all six projects. Compared the 12 evaluations, two additional Release evaluations with win-x64 and explicit self-containment, generated AssemblyInfo, the checked-in publish profile and strict Release compiler invocations in an isolated export. Empty means unset at evaluation. Build targets can subsequently populate values. Hosted evidence consists of workflow commands and logs, not a complete remote property dump.

| Key and project (under src except UT) | Explicit role and references | Version / generated assembly / file / base informational |
| --- | --- | --- |
| GA · CEI.ReportGenerator.App | WinExe, WPF, GC | 0.4.0 / 0.4.0.0 / 0.4.0.0 / 0.4.0-alpha |
| GC · CEI.ReportGenerator.Core | SDK default library | 1.0.0 / 1.0.0.0 / 1.0.0.0 / 1.0.0 |
| IA · CEI.ReportImporter.App | WinExe, WPF and Windows Forms, GC + IC | 0.1.0 / 0.1.0.0 / 0.1.0.0 / 0.1.0-alpha |
| IC · CEI.ReportImporter.Core | SDK default library, GC | 1.0.0 / 1.0.0.0 / 1.0.0.0 / 1.0.0 |
| ST · CEI.ReportGenerator.SmokeTests | Exe, GA + GC + IC | 1.0.0 / 1.0.0.0 / 1.0.0.0 / 1.0.0 |
| UT · tools/UpdateTemplateTags | Exe, GC, outside solution | 1.0.0 / 1.0.0.0 / 1.0.0.0 / 1.0.0 |

GA and IA explicitly set Version, FileVersion and InformationalVersion, plus distinct product metadata. Others default to Version 1.0.0 with initially empty file and informational properties. AssemblyVersion starts empty for all six and is derived during the build. `GenerateAssemblyInfo=true` and `IncludeSourceRevisionInInformationalVersion=true` are SDK defaults. A Git-aware build can append `+<commit>` to the base informational value. Keep product versions independent.

| Property | All six unless otherwise stated | Origin and consequence |
| --- | --- | --- |
| TargetFramework, Nullable, ImplicitUsings | `net10.0-windows`, `enable`, `enable` | Explicit in all six. Windows platform version/minimum evaluate to 7.0. This is API targeting metadata, not an OS support promise. |
| LangVersion, WarningLevel | 14.0, 10 | SDK-derived. Confirmed compiler switches. |
| AnalysisLevel, AnalysisMode | `latest` resolves to EffectiveAnalysisLevel 10.0. Mode unset → Default | SDK analyzer level is independent of the language version. Compiler received `analysislevel_10_default.globalconfig`. |
| EnableNETAnalyzers, RunAnalyzers, RunAnalyzersDuringBuild | true, empty, empty | SDK analyzers active at build. No explicit skip. |
| EnforceCodeStyleInBuild, CodeAnalysisRuleSet | false, empty | No project style gate or custom ruleset. |
| TreatWarningsAsErrors | false in ordinary evaluations | CI separately supplies `-p:TreatWarningsAsErrors=true` on the Debug and Release solution and Release UT `--no-restore` commands. Verified compiler `warnaserror+`. Release packaging does not inherit these CI-only arguments. |
| WarningsAsErrors, WarningsNotAsErrors, NoWarn | `;NU1605;SYSLIB0011`, empty, `1701;1702` | SDK/import defaults. Keep downgrade and obsolete API protection. Do not clear inherited lists or broaden suppression. |
| Deterministic, ContinuousIntegrationBuild, DeterministicSourcePaths | true, empty, empty | Local evaluation. No explicit CI property or path map in repository commands. |
| DebugType, Optimize | portable in both, false Debug / true Release | SDK configuration defaults. No measured analyzer-policy difference between configurations. |
| Platform, PlatformTarget | AnyCPU, empty normally | No explicit platform argument in ordinary compiler calls. Both RID evaluations resolved x64. |
| RuntimeIdentifier, SelfContained | RID empty. SelfContained false for GA, IA, ST, UT and empty for libraries | Ordinary builds. Supplying a RID is distinct from requesting self-contained deployment. |
| Publish-specific | GA win-x64 true, IA win-x64 false | Evaluated explicit command properties. GA’s `Properties/PublishProfiles/win-x64.pubxml` requests Release, self-contained, portable symbols, no single-file or ReadyToRun. `scripts/build-release.ps1` supplies its own Generator options. IA’s framework-dependent case is the prior verification scenario, not a second release pipeline. No publish during this audit. |

### Shared settings and language

Tracked inventory found `global.json` only among shared policy files. No Directory.Build.props, Directory.Build.targets, Directory.Packages.props, NuGet.Config, .editorconfig, .globalconfig, ruleset, packages.lock.json or separate analyzer package. Evaluated DirectoryBuildPropsPath, DirectoryBuildTargetsPath and DirectoryPackagesPropsPath were empty. No tracked C# warning pragmas, nullable directives or SuppressMessage hits were found. SDK-generated editor configuration in obj is intermediate output.

Prefer a narrow `src/Directory.Build.props` and a `tools/UpdateTemplateTags/Directory.Build.props` shim importing the same policy, scoped to the intended C# projects. Avoid a root import that reaches the native wixproj. [MSBuild searches upward and stops at the nearest file](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory). Check import order and WPF temporary projects. Share Nullable and ImplicitUsings first. Keep TFM visible in project files initially. Leave output types, WPF/Forms flags, product metadata, resources, references, runtime and publish choices local. Avoid copying SDK defaults into props without a reason.

[Microsoft’s language mapping](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning) selects [stable C# 14](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14) for .NET 10. An explicit 14.0 would duplicate the current choice. Reconsider only for a defined multi-SDK compatibility boundary. Avoid [latest, preview and machine-dependent overrides](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/configure-language-version). Keep [nullable annotations and flow analysis](https://learn.microsoft.com/en-us/dotnet/csharp/nullable-references) enabled, validate external inputs at boundaries and avoid blanket null-forgiving fixes. Keep implicit imports and review generated global usings where desktop namespaces conflict. No syntax-only rewrite.

## 2. Analyzer evidence

The SDK supplies Microsoft.CodeAnalysis.NetAnalyzers and its CSharp counterpart. Actual compiler inputs also included Microsoft.Interop ComInterfaceGenerator, JavaScript.JSImportGenerator, LibraryImportGenerator and SourceGeneration, System.Text.Json.SourceGeneration and System.Text.RegularExpressions.Generator. IA additionally loaded System.Windows.Forms.Analyzers, Analyzers.CSharp and CodeFixes.CSharp. These are SDK/reference-pack assets. No new analyzer dependency is needed. See [SDK properties](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#analysismode) and [rule configuration](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/configuration-options). Prefer individual reviewed severities over bulk mode escalation. Compound levels and bulk settings can override category choices. Inspect the resulting compiler configuration.

Exported tracked application inputs at the starting SHA to a temporary directory. Restored solution and UT and built each with `-c Release --no-restore --no-incremental -p:AnalysisMode=Minimum` and then `Recommended`. Used warning severity to measure the backlog without CI promotion. No diagnostic was suppressed. All four builds exited 0. A fresh strict default Release rebuild in that export also passed. Counts deduplicate repeated log lines and the second GC compilation via UT by project, source position, diagnostic and message. All 30 Minimum findings recur in the 67 Recommended findings. Raw solution/utility warning lines were 60/34 and 134/58 respectively.

| Warning | Minimum | Recommended by project | Representative source and disposition |
| --- | ---: | --- | --- |
| CA1001 | 0 | 2 · GA 1, IA 1 | GA Views/ReportEditorWindow.xaml.cs:17 and IA MainWindow.xaml.cs:14. Check disposal ownership, medium investigation. |
| CA1305 | 0 | 33 · GA 15, GC 11, IA 3, IC 4 | GC ProjectLayout.cs:73,75,84,87 and IA MainWindow.xaml.cs:417. Separate persisted names from localized display, medium to high compatibility risk. |
| CA1716 | 0 | 1 · GC | Services/IProjectTemperatureService.cs:13, parameter date conflicts with a keyword in another language. Low priority. Renaming can break named callers. |
| CA1822 | 2 | 2 · GA 1, IC 1 | ApplicationSettingsStore.cs:98 and HistoricalReviewValidator.cs:7. Static candidate, low value if it changes the API or model. |
| CA1859 | 8 | 8 · GA 4, GC 4 | ProjectReadinessEvaluator.cs:52 and ReportStore.cs:631. More concrete types may improve dispatch. Measure before sacrificing abstractions. Medium. |
| CA1861 | 17 | 17 · GC 11, GA 4, IC 1, ST 1 | TemplateFiller.cs:83–87, HistoricalFilenameParser.cs:68, ST Program.cs:3082. Repeated literal arrays. Low effort only after checking mutation and sharing. |
| CA1862 | 1 | 1 · ST | Program.cs:1890. Keep the lowercase provenance hash assertion precise. A case-insensitive rewrite could weaken the test. |
| CA1865 | 2 | 2 · GC | ReportStore.cs:227,626. Consider equivalent character checks for dot prefixes after checking comparison semantics. Low. |
| CA2201 | 0 | 1 · ST | Program.cs:1205. Generic exception wrapper loses the original cause. Preserve inner exception when improving diagnostics. Low. |

**Priorities.** Recommended totals are GC 29, GA 25, IC 6, IA 4, ST 3, UT 0. No generated source locations were reported. The 64 non-test warnings are review candidates, not 64 established defects. First test date and numeric formatting under different calendars and cultures. A changed final filename or storage key can affect lookup, while localized UI and report text may be intentional. Keep compatibility with existing paths. For CA1001, GA already disposes the session on Closed at line 87 and IA disposes and clears the cancellation source in finally at lines 359–360. Check cancellation, failed initialization, repeat open/close and outstanding callbacks before changing WPF lifetimes. No leak is proven.

No new security, Windows platform compatibility or nullable diagnostic appeared in those two modes. This does not certify the absence of unsafe parsing, file traversal, image resource exhaustion, missed exception handling or Windows-only API assumptions. Review untrusted DOCX and image input limits, archive paths, cancellation and disposal separately. Keep Windows targeting and platform checks. Treat naming, style, allocation and API shape as lower priority than data integrity. Do not turn either experimental mode on globally with M9.4 strict compilation.

## 3. Dependency inventory and central management

There are four direct PackageReference declarations for three IDs. All use unbracketed minimum versions. [NuGet resolution](https://learn.microsoft.com/en-us/nuget/concepts/dependency-resolution) can select a higher version when required. No floating expression or exact bracket pin was found. The same package versions were observed for normal and win-x64 restores. All target net10.0-windows.

| NuGet ID | Direct request | Resolved version and reach |
| --- | --- | --- |
| DocumentFormat.OpenXml | GC and IC 3.5.1 | 3.5.1 in six, transitive in GA, IA, ST and UT |
| DocumentFormat.OpenXml.Framework | Via OpenXml ≥3.5.1 | 3.5.1 transitive in six |
| System.IO.Packaging | GC 10.0.16, Framework requests ≥10.0.2 | 10.0.16 GC, transitive IC/ST/UT. Pruned in GA/IA. |
| System.Drawing.Common | GC 10.0.16 | 10.0.16 GC, transitive IC/ST/UT. Pruned in GA/IA. |
| Microsoft.Win32.SystemEvents | Via Drawing.Common ≥10.0.16 | 10.0.16 transitive GC/IC/ST/UT. Pruned in GA/IA. |

Normal restore yields one target per project. RID restore adds a win-x64 target per project. Framework references include Microsoft.NETCore.App in all, WindowsDesktop.App.WPF for GA and WindowsDesktop.App for IA. The desktop graphs contain only the two OpenXML packages after [framework pruning](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#prunepackagereference). Desktop supplies the pruned functionality. Do not infer loaded assembly paths solely from a transitive listing. Runtime-specific files, such as SystemEvents on Windows, and shared Desktop assemblies can differ from compile references. Keep the GC Packaging floor because without it M8 observed 10.0.2 in GC, IC, ST and UT. There is no current version disagreement. The duplicated OpenXML number is the drift risk.

Package cache metadata for all five versions identifies [nuget.org](https://api.nuget.org/v3/index.json). Local enabled feeds include that endpoint and Visual Studio Offline Packages. No repository feed restriction. Hosted or developer source settings can differ. Review source mapping and clear inherited feeds only after inventorying development, clean-runner, offline and separate installer requirements. Avoid credentials in tracked config. Recheck NU1507 with multiple sources before enabling central management.

**Recommended design for review.** [NuGet central management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management) discovers the nearest Directory.Packages.props. Use one under src and an explicit import from the corresponding UT directory file. Keep the shared content independent of compiler props. Enable `ManagePackageVersionsCentrally` for the six intended consumers, define three `PackageVersion` entries at the exact existing declaration values and remove only the four inline Version attributes. Both Core projects retain direct OpenXML. GC retains direct Drawing and Packaging. No new direct references in apps or tools. Leave `CentralPackageTransitivePinningEnabled` off. Do not centralize Framework or SystemEvents as new dependencies. Avoid `VersionOverride` and consider disabling it with `CentralPackageVersionOverrideEnabled=false` after checking tooling. Conditional versions are unnecessary with one TFM. If multi-targeting arrives, condition explicitly and compare each graph.

A broad root policy could put WiX’s versioned UI PackageReference under central rules while still leaving the SDK version separately resolved. Use subtree discovery instead. Verify an unchanged installer import boundary without running WiX. Each later slice must compare normal and RID assets, package edges, pruning, application and utility execution assumptions, and M9 audit counts. Defer centralization if source mapping cannot be safely isolated.

## 4. Locking and reproducibility

### Disposable restore experiment

`RestorePackagesWithLockFile`, `RestoreLockedMode` and central management were unset. In a second isolated copy, used `dotnet restore` with `--force` and `-p:RestorePackagesWithLockFile=true` on the solution and UT. Saved the normal locks, attempted `--locked-mode`, then varied `--runtime win-x64`. No live checkout lock was written. [NuGet lock guidance](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#locking-dependencies) and [restore options](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-restore) explain automatic discovery, `NuGetLockFilePath` and locked mode.

| Trial on both entry points | Measured result |
| --- | --- |
| Create normal locks then locked normal | Exit 0, six locks keyed by net10.0-windows7.0 |
| Locked win-x64 against those normal locks | Exit 1, NU1004, missing runtime identifier |
| Regenerate for win-x64 in disposable copy | Exit 0, six locks with additional /win-x64 section, even when section empty |
| Locked normal against those RID locks | Exit 1, NU1004, extra runtime identifier |
| Keep normal `packages.lock.json` and separate `packages.win-x64.lock.json` per project. Pass `-p:NuGetLockFilePath=packages.win-x64.lock.json` only with the RID and use locked mode in both passes | Both entry points exited 0 for RID then normal. All 12 lock files remained byte-identical. Both full six-project target trees matched accepted snapshots. |

A normal lock alone is unsafe for the existing M9.3 alternation. An unlocked restore can rewrite it, while locked mismatch correctly stops the pipeline. Do not use forced reevaluation to bypass drift. Reserve `--force-evaluate` for deliberate reviewed refreshes. `--force` for audit coverage is separate.

**Ownership recommendation.** GA, IA, ST and UT are executable roots. Their resolved closures are authoritative. NuGet generally advises against committing common library locks because consumers resolve independently. For this repository, favor the tested six-project pairs if enforcing locked mode on the whole solution and all overlapping audit restores. GC and IC would own internal build checks only. They cannot constrain downstream consumers. A four-root design is a lower-churn alternative only after showing that unlocked Core restores and project-reference traversal cannot defeat enforcement or generate untracked locks. Do not commit transient WPF project locks. Resolve that choice in M11.5.

**Integration conditions.** Apply after any CPM change. Generate and review both sets together, including transitive version and content hash changes. Use `RestoreLockedMode=true` for MSBuild audit restores and `--locked-mode` for CLI restores with consistent graph-specific selection. Preserve the M9.3 order of RID then normal, all covering roots and the subsequent normal solution restore. Debug and Release currently share dependencies. UT must retain normal assets. Check Generator win-x64 self-contained restore against the same properties used before its no-restore publish. Separately verify framework-dependent Importer with its intended RID or normal defaults. If publish-specific dependencies differ, use an explicitly tested shape or defer. Do not silently force a RID on normal builds. The existing release script would need aligned RID selection before lock enforcement. It was not run or changed. Changing the audit invocation or release commands requires later authorization.

Only isolated restore and target comparisons were tested with locks. No locked production audit, publish or CPM combination was executed. Require negative controls for a missing lock, version and hash drift, unexpected RID, changed project reference, audit outage and a newly disclosed advisory on an unchanged package. Ensure build intermediates, no-op checks or stale locks cannot skip the audit. Runtime pack downloads appeared separately in RID assets, including .NETCore, WindowsDesktop and ASP.NET Core 10.0.16. A download entry alone does not establish payload inclusion. Lock hashes do not cover every SDK, runtime, native or installer input.

### Reproducibility boundaries

- **SDK and resolution.** [global.json](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json) requests stable 10.0.405 with latestPatch in its feature band. Runtime servicing and installed patches may change across hosts. Microsoft flags exact SDK selection for lock consistency. Preserve the accepted policy now. Before lock rollout compare two permitted patches or propose a separately approved exact SDK refresh process. Never freeze security servicing indefinitely. Restore assets contain package hashes but no reviewed committed baseline yet. Locking checks content identity, not trusted origin or the absence of vulnerabilities.
- **Compilation.** [Deterministic compilation](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/code-generation#deterministic) requires identical compiler inputs. The measured Release compiler had deterministic output enabled and no explicit PathMap. Source paths, resources, generated WPF code, PDB documents, Source Link, SDK and Git revision still matter. Generated local Release informational versions included `+a44a4c867c1a5612fad875e1a685ce388d66a7d1`. [ContinuousIntegrationBuild](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#continuousintegrationbuild) is a candidate for controlled CI path normalization. Check debugging and source mapping at two different checkout paths before enabling it.
- **Binaries and publication.** Compare same-commit clean builds in separate paths with recorded SDK, OS, runner image, architecture, runtime packs and source provenance. Compare DLLs, EXEs and PDBs separately. Immutable checkout, setup-dotnet and upload-artifact SHAs pin actions, while windows-latest, available tooling and servicing remain variable. Self-contained Generator carries runtime bits, whereas framework-dependent Importer depends on host servicing. Compare file inventories and hashes, distinguishing payload changes from ZIP metadata and generated manifests. The release script captures Git identity, build times and checksums. Timestamps, signatures, archive ordering and package identities can vary. No claim of byte-identical binaries, publish directories, ZIPs or MSI packages. Installer reproducibility remains deferred to M10.

### Security policy invariants

Keep `NuGetAudit=true`, mode `all`, level `low`, force and no-cache behavior and selective NU1900/1903/1904/1905 promotion plus coverage checks in [M9.3](Technical-Modernization-M9.3-Implementation.md). Fallback sources may omit NU1905. Verify counts for ST 4/4, IA 3/3 and UT 2/2, none skipped, in both graphs. Keep NU1901/1902 visible and nonblocking. Never move `TreatWarningsAsErrors=true` into global restore scope or replace inherited WarningsAsErrors, WarningsNotAsErrors or NoWarn. Do not enable static graph restore without accounting for [audit count limitations](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages). Retain three strict `--no-restore` compilations, one audit, read-only token scope, credential persistence off, immutable SHA pins and default failure propagation. No new feed credentials or elevated access are needed for the proposed compiler work.

## 5. Regression coverage to restore

**Image normalization.** [M6](Technical-Modernization-M6-Implementation.md) exercised all eight EXIF values temporarily. Add a permanent ST fixture builder and assertions against GC Services/ImageInfo.cs and ImageNormalizer.cs without changing normalization. Use a synthetic 48×24 JPEG with large contrasting quadrants A/B above C/D and an off-center marker. Inject EXIF tag 0x0112 independently of the production mapping. Check parser value, transformed corner order (row-major) and dimensions against a literal oracle.

| EXIF | Expected top / bottom | Size |
| --- | --- | --- |
| 1 identity | AB / CD | 48×24 |
| 2 horizontal mirror | BA / DC | 48×24 |
| 3 half turn | DC / BA | 48×24 |
| 4 vertical mirror | CD / AB | 48×24 |
| 5 transpose | AC / BD | 24×48 |
| 6 clockwise | CA / DB | 24×48 |
| 7 transverse | DB / CA | 24×48 |
| 8 counterclockwise | BD / AC | 24×48 |

Decode every valid result independently. Sample patch interiors with JPEG tolerance and check marker placement. Require identity and absent-orientation inputs to return original bytes. For 2–8 verify valid re-encoded JPEG, removed orientation and stable second normalization. Compare source bytes before and after every case. Include unreadable metadata and a truncated fixture whose orientation remains readable but whose pixel decode fails. Assert original-byte fallback for readable data, not success for a missing file. Dispose streams and bitmaps and assert temporary cleanup. Add a report-embedding check. Avoid fixed encoder hashes across servicing releases. No production images.

**Recent projects.** [M3](Technical-Modernization-M3-Implementation.md) removed a test that touched the live profile. In a later isolated change, keep the public static RecentProjectStore API and default path. Route all Record, Load and Remove operations, including nested reads and pruning writes, through one internal instance or overload taking an explicit absolute JSON file. Resolve the production default only on the production entry path. Prefer an internal test seam with narrow assembly access over mutable global state, environment redirects or backup-and-restore of the actual roaming list. Tests must never call the production default.

Give each run an independent directory and synthetic project.json roots. Test missing and malformed JSON, valid ordering using fixed UTC data, deduplication and removal ignoring case, most-recent replacement, 1–25 bounds, missing directories, invalid project pruning and the persisted rewrite. Verify another fixture’s sentinel is unchanged and cleanup succeeds even after failure. Validate failure behavior against JsonStore first. No user AppData, real recent paths, settings or project access.

**Other limits.** Preserve M3’s OpenXML validation identity checks and workspace cleanup, M7.2.1’s malformed-root/output safeguards and the existing historical import cases. Automated report tests do not establish Word rendering, arbitrary custom-template behavior, multi-user desktop flows or real archive compatibility. M5 owner checks and later automation do not close the deferred interactive historical scan. Keep synthetic desktop and import acceptance separate. Production backup, recovery rehearsal, installer signing and lifecycle tests remain outside M11.

## 6. Proposed sequence for separate authorization

The scopes below are proposals only. For each change, begin from a clean baseline, inspect the exact diff, compare all six normal and RID target trees, rerun M9.3 audit, normal restore, both strict solution builds and smoke runs and strict UT Release compilation. Confirm hosted Build and preserve all release files. Use the existing 53 sections and 868 assertions per run as the pre-change baseline. Only intentional new coverage should change counts. Roll back by reverting the scoped commit and restoring the prior graph, never by disabling a failing check.

| Slice | Objective and proposed file boundary | Behavior, dependencies and risk | Additional proof, rollback and UAT |
| --- | --- | --- | --- |
| M11.2 | Share Nullable and ImplicitUsings via the two application-scoped props files and six csproj files only. | No intended runtime or package change. Import order, new tools and WPF temporary compilation can change effective settings. | Repeat 12 property evaluations and compare compiler inputs, WPF build and WiX exclusion by scope. Revert props and inline edits together. No user acceptance testing for equivalent settings. |
| M11.3 | Separate diagnostic triage from rule activation. Limit a first change to a reviewed application-scoped rule configuration. Use individual follow-ups for named source files and their tests only. | No analyzer package. Preserve default gate. First characterize formatting and disposal. Avoid broad cleanup and review API, locale and UI lifetime changes independently. | Compare rule counts, test cultures and failed/cancelled operations, require zero accepted warnings before promotion. Revert each rule or remediation independently. UAT for changed report, search or desktop behavior. |
| M11.4 | Adopt scoped central versions only if justified. Two Directory.Packages.props files and two Core csproj files. | Same four direct edges and three floors. No transitive pinning. Risks include nearest-file discovery, UT omission, source warnings and accidental WiX reach. | Compare direct requests, transitive assets and compile/runtime paths. Test clean local and hosted sources. Revert versions and central files together. No UAT for identical assets. |
| M11.5 | Pilot lock ownership, then implement reviewed lock files, scoped lock selection, audit and restore commands in Test-DependencySecurity.ps1, Build and build-release.ps1 only as needed and authorized. Separate SDK or deterministic path changes. | No version upgrade. Enforce drift failure without defeating advisory checks. Risks include RID mismatch, servicing drift, stale hashes and release preflight dirtiness. Exclude WiX. | Run negative controls above, two clean paths, both isolated application publish shapes and unchanged source status. Verify nonblocking and blocking diagnostic cases. Revert lock policy, files and consumers atomically. No UI UAT for identical payloads. Require deployment acceptance for changed outputs. |
| M11.6 | Separate ST image fixtures from GC RecentProjectStore seam and ST storage tests. Narrow internal visibility only if needed. | No new package, template or schema. Risk of JPEG flakiness or unintended profile writes. Default production behavior must remain equivalent. | Check all eight orientations and independent path sentinels, repeat in both configurations, record new counts. Revert each fixture with its seam. Synthetic desktop UAT for recent-list behavior, visual sample review if image behavior changes. |

Open decisions are the value of centralization for only three package IDs, lock ownership and SDK refresh cadence, the boundary between local display and stable storage formats, and how to expose the narrow storage seam. No shared policy, dependency or regression source change is necessary to accept this assessment.

## 7. Accepted configuration after experiments

Executed the unchanged audit script against the working checkout. Both direct and transitive passes returned 4/4, 3/3 and 2/2 across overlapping roots for win-x64 and normal, with no reported known vulnerabilities or missing data. Normal solution restore succeeded. Used `dotnet build <target> --configuration <configuration> --no-restore -p:TreatWarningsAsErrors=true` and ran the corresponding smoke DLL in each configuration.

| Local result | Warnings | Errors | Sections | Assertions |
| --- | ---: | ---: | ---: | ---: |
| Debug solution and smoke | 0 | 0 | 53/53 | 868/868 |
| Release solution and smoke | 0 | 0 | 53/53 | 868/868 |
| UpdateTemplateTags Release | 0 | 0 | Build only | Never executed |

Normal assets immediately after audit and after verification matched all six accepted target trees. UT reused its normal assets. The RID comparison used isolated restored assets against the retained accepted reference. No audit or analyzer settings were written to tracked files. Temporary exports, fixtures, generated locks and logs were removed after verification. All 476 preserved files under artifacts/installer, artifacts/release and artifacts/publish/win-x64 matched by case-sensitive relative path, byte length and SHA-256. No Release Build dispatch. The M11.1 publication run is reported separately after push.
