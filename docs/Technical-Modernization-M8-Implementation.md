# M8 — Dependency constraint reconciliation

**Retain the explicit System.IO.Packaging 10.0.16 reference in Generator.Core.** Removing it lowered the resolved package to 10.0.2 in four of six projects, including the DLL copied to the standalone utility. The two desktop app graphs were unchanged. Only this assessment is committed.

## Starting configuration and history

Started on clean `modernization/net10` at `c417d45a30feb062dd5a901199dab10036310a5a`. All six projects target `net10.0-windows`. The M2 SDK policy selected 10.0.405. Installed x64 Core, Desktop and ASP.NET Core runtimes were 10.0.16. The M3 compatibility checks, M4 configuration-specific invocation, M5 targets, M6 Drawing reference and M7.2.1 root guards remain in place. Verified the accepted 53 sections and 868 assertions in the retained Release log.

- [M1](Technical-Modernization-M1-Packaging.md) raised the transitive 8.0.0 selection under OpenXML 3.0.2 to 8.0.1 to address [CVE-2024-43483](https://github.com/advisories/GHSA-qj66-m88j-hmgj) and [CVE-2024-43484](https://github.com/advisories/GHSA-f32c-w444-8ppv), both denial-of-service advisories.
- [M7.1](Technical-Modernization-M7.1-Implementation.md) raised the direct minimum to 10.0.16. The earlier 8.0.1 reference triggered NU1605 against the .NET 10 dependency chain proposed for M7. OpenXML 3.5.1 brings in [OpenXML.Framework 3.5.1](https://www.nuget.org/packages/DocumentFormat.OpenXml.Framework/3.5.1#dependencies-body-tab), whose net10.0 asset requires Packaging **at least 10.0.2**.
- Both Core projects now directly declare DocumentFormat.OpenXml 3.5.1. Generator.Core also directly declares System.Drawing.Common and System.IO.Packaging 10.0.16. The Packaging reference sets a servicing floor for consumers even though no tracked C# file directly names System.IO.Packaging.

## Method

Created a disposable local clone of the starting commit using `git clone --local --no-hardlinks --single-branch --branch modernization/net10 --no-tags` in a unique temporary directory. Checked its HEAD, clean initial state and SDK selection. Removed only the single Packaging PackageReference line in the clone. Git confirmed one deletion in `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`. The primary project file was never edited.

In each checkout, for both `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`, ran the following commands.

```powershell
dotnet restore $target --force --no-cache
dotnet package list --project $target --no-restore --include-transitive --vulnerable
dotnet restore $target --force --no-cache --runtime win-x64
dotnet package list --project $target --no-restore --include-transitive --vulnerable
```

Captured each project's `obj/project.assets.json` after each restore mode. Compared the six normal targets and the twelve targets in the RID restores (base plus win-x64), including package IDs, versions, dependency edges and asset files. Inspected Release `.deps.json`, `.runtimeconfig.json` and app-local DLLs from normal restores. The utility was built only.

## Results

Packaging resolution was identical across normal and win-x64 modes within each configuration.

| Project | Accepted | Removal experiment | Release output implication |
| --- | --- | --- | --- |
| Generator.Core | Direct 10.0.16 | Transitive 10.0.2 | Library manifest follows the selected package |
| Importer.Core | Transitive 10.0.16 | Transitive 10.0.2 | Library manifest follows the selected package |
| Generator.SmokeTests | Transitive 10.0.16 | Transitive 10.0.2 | Desktop supplies the runtime assembly |
| UpdateTemplateTags | Transitive 10.0.16 | Transitive 10.0.2 | Local DLL product version fell from 10.0.16 to 10.0.2 |
| Generator.App | Pruned | Pruned | Windows Desktop supplies Packaging |
| Importer.App | Pruned | Pruned | Windows Desktop supplies Packaging |

All six retained DocumentFormat.OpenXml and DocumentFormat.OpenXml.Framework 3.5.1. The four unpruned graphs retained Drawing.Common and Microsoft.Win32.SystemEvents 10.0.16. The two app graphs contained only the OpenXML pair as packages. The only package substitution was Packaging 10.0.16 → 10.0.2. The direct Generator.Core dependency disappeared, leaving Framework's 10.0.2 minimum. Both versions supply `lib/net10.0/System.IO.Packaging.dll` for compile and runtime and an empty `buildTransitive/net8.0/_._` marker. No other package or project reference changed.

### Why the results differ

[NuGet resolution rules](https://learn.microsoft.com/en-us/nuget/concepts/dependency-resolution) give the direct dependency precedence in its subgraph. The accepted declaration appears as `[10.0.16, )` in the assets file. It permits compatible higher versions. Without it, the lowest applicable version is 10.0.2. The installed Desktop patch does not raise that NuGet minimum. The lower selection satisfies every remaining edge, so no NU1605 diagnostic is expected.

[Framework package pruning](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#prunepackagereference) is enabled by default for these .NET 10 targets. Both WPF app graphs list Packaging for pruning through 10.0.32767 and omit the Framework-to-Packaging edge. The accepted self-contained Generator publish includes the Desktop runtime pack. The framework-dependent Importer uses installed Desktop. [M7.2.1 verification](Technical-Modernization-M7.2.1-Implementation.md) confirmed these deployment configurations.

SmokeTests references Generator.App. Its own restore graph includes Packaging, but its executable requests Core and Desktop, has no separate Packaging entry in the executable manifest and carries no private Packaging DLL. Desktop 10.0.16 is installed here. A passing smoke run alone would therefore miss the utility's dependency change. UpdateTemplateTags references Generator.Core and requests Core only. Both its manifest and local Packaging DLL reflect the selected NuGet version.

### Security and maintenance

No restore warnings, downgrade reports or known vulnerable packages appeared for either configuration in either mode. The original M1 advisories concern older releases. No evidence from these scans identifies 10.0.2 as vulnerable. The reason to retain 10.0.16 is the demonstrated loss of servicing alignment, especially for the standalone utility. Scans are point-in-time checks against configured sources. The direct minimum requires periodic review alongside OpenXML and runtime servicing. It does not patch the installed Desktop runtime or automatically refresh self-contained deployments.

Importer.Core could receive OpenXML through Generator.Core, but its HistoricalDocumentParser directly consumes the SDK. Keeping that declaration makes its API dependency explicit. Generator.Core directly uses OpenXML in report and template handling and Drawing in ImageNormalizer. No other direct reference is a clear removal candidate. None was changed.

## Verification and preservation

The accepted package inventories matched the retained M7.2.1 snapshots in both modes. Ran `dotnet build <target> -c <configuration> --no-restore --no-incremental` for the accepted configuration and executed the corresponding `net10.0-windows` smoke DLLs.

| Accepted check | Warnings | Errors | Regression result |
| --- | ---: | ---: | --- |
| Debug solution | 0 | 0 | 53 sections, 868 assertions passed |
| Release solution | 0 | 0 | 53 sections, 868 assertions passed |
| UpdateTemplateTags Release | 0 | 0 | Build only |

Experimental Release solution and utility builds also succeeded with zero warnings and errors. The removal graph differed, so the equivalent-graph condition for a separate experimental regression run was not met. The experiment establishes version selection and output differences. It does not establish a behavioral regression in 10.0.2. Runtime conclusions for the clone come from manifests and output files. Neither application was installed or deployed.

Before and after verification, all 476 existing release files matched the accepted inventory by case-sensitive relative path, byte length and SHA-256. Removed the entire disposable M8 workspace and confirmed the primary checkout was still clean before adding this assessment. No production data was accessed or production release dispatched.

**Keep the existing declaration.** Removing one line saves little maintenance while moving the standalone tool and library graphs back to an older servicing level. Reassess when the upstream minimum or deployment model changes.
