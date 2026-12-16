# M7.1 — System.IO.Packaging modernization

## Decision and scope

Started on clean `modernization/net10` at `d52b7f22ae514b431d34042ce3b3b474c62db24e`. Commit `1e28e0f51453b5d5d3896d4bcffc4ba6b08da98a` changes the explicit `System.IO.Packaging` reference in `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj` from 8.0.1 to 10.0.16. This implementation record is the only other changed file.

M1 introduced the direct reference. The M2 SDK policy selected 10.0.405. Local Core, Desktop and ASP.NET Core runtimes were 10.0.16. M3 assertions, M4 configuration-specific smoke invocation, all six M5 `net10.0-windows` targets and M6 Drawing 10.0.16 were intact. Neither Core project's OpenXML 3.0.2 declaration changed.

## Original M7 conflict and compatibility

M7 stopped at NU1605. On .NET 10, DocumentFormat.OpenXml 3.5.1 requires DocumentFormat.OpenXml.Framework 3.5.1 or later. [Framework 3.5.1](https://www.nuget.org/packages/DocumentFormat.OpenXml.Framework/3.5.1#dependencies-body-tab) requires Packaging 10.0.2 or later. The direct 8.0.1 selection produced a downgrade. Packaging 10.0.16 meets that minimum, aligns with the installed runtime patch and retains the explicit constraint.

Two separate temporary `net10.0-windows` projects used exact versions, fresh restores with `NuGetAuditMode=all` and transitive vulnerability scans.

| OpenXML and Framework | Packaging minimum | Resolved | Result |
| --- | --- | --- | --- |
| 3.0.2 | 8.0.0 | 10.0.16 | Clean restore and audit |
| 3.5.1 | 10.0.2 | 10.0.16 | Clean restore and audit |

The second probe establishes dependency compatibility only. All application builds, report generation and parser comparisons used OpenXML 3.0.2.

The [8.0.1 ZIP package implementation](https://github.com/dotnet/runtime/blob/v8.0.1/src/libraries/System.IO.Packaging/src/System/IO/Packaging/ZipPackage.cs) and [10.0.16 implementation](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.IO.Packaging/src/System/IO/Packaging/ZipPackage.cs) differ in how they handle parts split across ZIP entries. The [ZIP compression flag change](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/9.0/compressionlevel-bits) predates this slice's .NET 10 runtime. A [reported package disposal issue](https://github.com/dotnet/runtime/issues/126465) also motivated explicit save, close and reopen checks. No disposal failures occurred in the tested workflows. The synthetic DOCX fixtures cover standard Word packages. Arbitrary interleaved or malformed archives are outside this evidence.

## Resolved dependency graphs

Used retained normal and win-x64 snapshots from the unchanged starting commit. Ran `dotnet restore <target> --force --no-cache` with and without `--runtime win-x64` for `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. Compared all six normal and twelve RID-restore target graphs in `project.assets.json`. Both modes produced the same version changes.

| Project | Packaging before | Packaging after |
| --- | --- | --- |
| Generator.Core | Direct 8.0.1 | Direct 10.0.16 |
| Importer.Core | Transitive 8.0.1 | Transitive 10.0.16 |
| Generator.SmokeTests | Transitive 8.0.1 | Transitive 10.0.16 |
| UpdateTemplateTags | Transitive 8.0.1 | Transitive 10.0.16 |
| Generator.App | Desktop, pruned | Desktop, pruned |
| Importer.App | Desktop, pruned | Desktop, pruned |

Packaging is consumed through OpenXML for template reading, generation, validation and historical extraction. There are no direct Packaging API calls in tracked C# files. Its selected NuGet library moved from `lib/net8.0` to `lib/net10.0` and the empty buildTransitive marker from net6.0 to net8.0. No other package was added, removed or upgraded. OpenXML and Framework remained 3.0.2 throughout. Drawing.Common and SystemEvents stayed at 10.0.16 in the four non-app graphs and remained framework-provided in the two apps.

Each restore mode passed `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` for both targets. No known vulnerable packages, downgrades or restore warnings were reported. No diagnostics were suppressed.

## Regression and document comparison

Verified the retained M7 baseline at the starting SHA. Ran `dotnet build <target> -c <configuration> --no-restore --no-incremental`. Solution Debug and Release and standalone utility Release succeeded with zero warnings and zero errors. The utility was never executed.

With `CEI_KEEP_WORKSPACE=1`, ran the `net10.0-windows` smoke DLL in Debug once and Release twice. Each run matched the baseline's 52 sections, 860 assertion calls and ordered diagnostic lines. M3 covered template controls, placeholder replacement, narratives, signatures, photos, preview and finalization, legacy data, historical review, commit, collisions and archive hashes.

Compared six retained synthetic outputs with each of the three runs. ZIP integrity checks passed. All 18 comparisons matched by part name, SHA-256 and uncompressed bytes, including content types, relationships, media, drawing dimensions, headers, footers, metadata, narratives and signatures. ZIP envelope metadata including timestamps was excluded. Workspace GUIDs differed outside the documents. No internal normalization was required.

| Fixture | Parts | Media | Relationships |
| --- | ---: | ---: | ---: |
| Zero photos | 37 | 4 | 28 |
| One photo | 38 | 5 | 29 |
| Two photos | 39 | 6 | 30 |
| Three photos, finalized | 40 | 7 | 31 |
| Four photos | 41 | 8 | 32 |
| Typed signatures | 38 | 5 | 29 |

The approved template retained 12 findings across two tables. The same six `tblLook` identities occurred per table, yielding 6, 12, 12, 18 and 18 findings for zero through four photos. No template or assertion changes were needed.

## Loaded assemblies and historical extraction

The Desktop runtime can supply Packaging even when the restore graph includes the NuGet package. A separate temporary harness therefore ran the compiled Core libraries in three processes. After parsing and generating reports, it recorded the actual loaded assembly location, identity and product version.

| Execution | Loaded location | Assembly | Product |
| --- | --- | --- | --- |
| Baseline package 8.0.1 | Local NuGet output | 8.0.0.0 | 8.0.10 |
| Updated package 10.0.16 | Local NuGet output | 10.0.0.0 | 10.0.16 |
| Updated Desktop | Shared Windows Desktop 10.0.16 | 10.0.0.0 | 10.0.16 |

All three generated and reopened five additional reports, including finalization of the three-photo report. All uncompressed part hashes and serialized validation IDs, part URIs, element paths and descriptions matched. Each process parsed the same five retained synthetic files. Full serialized extraction results matched, including numbers, dates, project name, narrative, discrepancies, confidence, warnings and failure messages. One parsed cleanly, two parsed with warnings and the invalid document and non-report produced their expected failures. Source hashes were unchanged. Interactive historical scanning remains deferred to release acceptance.

## Isolated publishes and preservation

Ran `dotnet publish <app> -c Release --no-restore -o <temporary-directory>` in separate temporary destinations with `-r win-x64 --self-contained true` for Generator only. Inspected runtimeconfig, deps manifests and executable metadata.

- Generator contained 405 files and included Core and Desktop 10.0.16. Executable versions were 0.4.0.0 and 0.4.0-alpha. The bundled template and embedded logo matched the original bytes.
- Importer contained 11 files and requested shared Core and Desktop 10.0.0, with 10.0.16 available locally. Executable versions were 0.1.0.0 and 0.1.0-alpha. Both informational versions included the starting SHA because publishing preceded commit.
- Both shipped OpenXML and Framework assembly 3.0.2.0, file 3.0.2. Generator's Packaging assembly 10.0.0.0, file 10.0.1626.57010, matched installed Desktop by SHA-256. The x64 runtime copy has a ReadyToRun header. The NuGet DLL lacks that native header and has a different file hash. Importer carries no private Packaging DLL. The load observations above came from isolated processes. Neither published application was installed or launched.

All 476 existing release files matched their original case-sensitive relative paths, lengths and SHA-256 hashes. Application logic, tests, templates, schemas, workflows, SDK, compiler settings and installer were unchanged. No production project data was accessed and no release was dispatched.

## Hosted CI and rollback

[Push build 49716128685](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49716128685) passed for `1e28e0f` on Windows. The runner selected SDK 10.0.405 and listed Desktop 10.0.16. Release compiled with zero warnings and errors and passed 52 smoke sections with 860 assertions.

On a clean `modernization/net10` checkout, run `git revert 1e28e0f51453b5d5d3896d4bcffc4ba6b08da98a` to return to the explicit Packaging 8.0.1 reference with OpenXML 3.0.2. Repeat both restores, audits, builds, smoke and document comparisons and verify release file hashes before publishing the reviewed revert. This restores the original M7 incompatibility with OpenXML 3.5.1. Leave main and the baseline tag unchanged.
