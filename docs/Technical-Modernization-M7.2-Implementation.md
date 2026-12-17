# M7.2 — OpenXML modernization

## Status and scope

Local verification passed with 14 new nullable-reference warnings in each solution build. Publication is pending technical review of those warnings. The clean starting commit on `modernization/net10` was `1685680bad5e53638329fbbef542f50dad9c5734`. All comparisons use the accepted M7.1 outputs from that revision.

The two changes below were applied together. Each changes only the `DocumentFormat.OpenXml` reference from 3.0.2 to 3.5.1.

- `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`
- `src/CEI.ReportImporter.Core/CEI.ReportImporter.Core.csproj`

The M1 explicit Packaging reference remains at the M7.1 version 10.0.16. The M2 SDK policy selected 10.0.405. Core, Desktop and ASP.NET Core runtimes were 10.0.16. M3 tests and validation expectations, M4 configuration selection, all six M5 Windows targets and M6 Drawing 10.0.16 remain intact.

## Version and API review

The requested [OpenXML 3.5.1](https://www.nuget.org/packages/DocumentFormat.OpenXml/3.5.1) provides native net10.0 assets. [Framework 3.5.1](https://www.nuget.org/packages/DocumentFormat.OpenXml.Framework/3.5.1) requires Packaging 10.0.2 or later on that target. An isolated exact-version restore with Packaging 10.0.16 and NuGet audit enabled for all dependencies succeeded. No downgrade or advisory was reported.

The [upstream changelog](https://github.com/dotnet/Open-XML-SDK/blob/v3.5.1/CHANGELOG.md) covers the intervening fixes to saves, corrupt-file handles and relationship handling, schema updates, XML writer changes and improved diagnostics for encrypted or incomplete packages. The [3.5.1 release notes](https://github.com/dotnet/Open-XML-SDK/releases/tag/v3.5.1) describe chart additions outside the tested Word workflows. [Upstream change 1922](https://github.com/dotnet/Open-XML-SDK/pull/1922) marks generated part roots nullable. This is relevant to every new compiler diagnostic below.

Generator.Core uses `TemplateValidator` for template checks, `TemplateFiller` for content controls, text, photos, signatures and validation, `PhotoTable` for layout, and `ProjectStore` and `ReportGenerator` to reopen staged templates and final files. Importer.Core uses `HistoricalDocumentParser` to read tables and paragraphs. UpdateTemplateTags consumes the library through Generator.Core. SmokeTests uses it for fixture construction and compatibility checks.

## Graph comparison

Ran `dotnet restore <target> --force --no-cache` with and without `--runtime win-x64` for `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. Compared saved M7.1 and M7.2 `project.assets.json` data across six normal and twelve RID-restore targets. Ran `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` for both targets in each mode. No known vulnerable packages, restore warnings or downgrades were found.

| Project | OpenXML | Framework | Packaging, Drawing.Common and SystemEvents |
| --- | --- | --- | --- |
| Generator.Core | Direct 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | All 10.0.16 |
| Importer.Core | Direct 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | All 10.0.16 |
| Generator.SmokeTests | Transitive 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | All 10.0.16 |
| UpdateTemplateTags | Transitive 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | All 10.0.16 |
| Generator.App | Transitive 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | Desktop, pruned |
| Importer.App | Transitive 3.0.2 → 3.5.1 | 3.0.2 → 3.5.1 | Desktop, pruned |

Both OpenXML libraries moved their compile and runtime assets from `lib/net8.0` to `lib/net10.0`. Both Core dependency edges changed to 3.5.1, as did OpenXML's Framework requirement. Framework's Packaging minimum moved from 8.0.0 to 10.0.2 where that edge is present. The desktop app graphs still prune that edge. No other package versions, assets or project dependencies changed.

## Compiler diagnostics and regression results

Ran `dotnet build <target> -c <configuration> --no-restore --no-incremental`. Debug and Release solution builds each succeeded with zero errors, 12 CS8602 warnings and two CS8604 warnings. The Release utility build succeeded with zero errors and repeated the four Generator.Core warnings. The utility was never run. M7.1 had zero warnings.

| File | CS8602 possible null dereference | CS8604 possible null validation argument |
| --- | --- | --- |
| Generator.Core/Services/TemplateFiller.cs | 84, 150, 840 | 1001 |
| Generator.SmokeTests/CompatibilityChecks.cs | 122 | 53 |
| Generator.SmokeTests/Program.cs | 583, 1328, 1380, 1408, 1425, 2783, 2926, 2956 | None |

These sites assume `MainDocumentPart.Document` exists, except Program.cs line 2926 which assumes `HeaderPart.Header` exists. Empty parts may lack a root. A missing document root could cause an exception before the body guard or during validation. The tested inputs revealed no call-site compilation failure or behavioral regression. Coverage does not prove safety for every malformed package. No source edits, null suppressions, compiler policy changes or assertion changes were made.

With `CEI_KEEP_WORKSPACE=1`, ran the Debug and Release `net10.0-windows` smoke DLLs and repeated Release. Each run passed 52 sections and 860 assertions. All 936 section, diagnostic and assertion-count lines matched the accepted M7.1 Release log in order. Coverage included content controls, required fields, multiline text, media order and captions, borderless tables, signatures, logos, draft and final handling, legacy data, historical review and commit, duplicates, collisions and archive integrity.

## Validation and deterministic DOCX comparison

Isolated validators ran 3.0.2 and 3.5.1 on the same approved template and M7.1 outputs, then 3.5.1 on the new Release outputs. Sorted full records matched by SHA-256, including error IDs, part URIs, indexed element paths and descriptions. All six `Sch_UndeclaredAttribute` identities in `/word/document.xml` occurred once per expected table at `tblPr/tblLook` for firstRow, lastRow, firstColumn, lastColumn, noHBand and noVBand. The existing template findings remain unchanged.

| Fixture | Findings before and after | Parts | Media | Relationships | Drawing extents |
| --- | ---: | ---: | ---: | ---: | ---: |
| Approved template | 12 | — | — | — | — |
| Zero photos | 6 | 37 | 4 | 28 | 16 |
| One photo | 12 | 38 | 5 | 29 | 18 |
| Two photos | 12 | 39 | 6 | 30 | 20 |
| Three photos, finalized | 18 | 40 | 7 | 31 | 22 |
| Four photos | 18 | 41 | 8 | 32 | 24 |
| Typed signatures | 12 | 38 | 5 | 29 | 18 |

All 18 comparisons against retained M7.1 reports passed ZIP integrity and unique part-name checks. Inventories and all uncompressed SHA-256 hashes matched, including XML structure, content types, headers, footers, signature content, metadata, narrative and placeholder replacements. Parsed relationship IDs and targets, drawing extents and embedded media hashes also matched. ZIP envelope timestamps and other container metadata were excluded. Workspace GUIDs were external to the documents. No XML normalization or serialization exceptions were required.

## Historical extraction and loaded assemblies

Two temporary diagnostic processes used the compiled Core libraries, one with NuGet dependencies and one with Windows Desktop. Both generated, saved, closed and reopened zero-to-four-photo documents including a finalized three-photo file. All five sets of part hashes and validation results matched M7.1 in both modes.

The same five retained synthetic sources were hashed before and after parsing. Full serialized results matched M7.1 byte for byte, including project, report number, dates, narratives, discrepancies, confidence, warnings and failures. The clean report parsed, two reports parsed with two warnings each, and the invalid file and non-report produced the expected failures. Serialized SHA-256 was `C543884CEC49CEC6CE0B11FAD4142529D64971634C718F615E811A30B5286997`. No production archives were read.

| Loaded DLL | Assembly version | Product version | NuGet harness / Desktop harness |
| --- | --- | --- | --- |
| DocumentFormat.OpenXml | 3.5.1.0 | 3.5.1 | Local / local |
| DocumentFormat.OpenXml.Framework | 3.5.1.0 | 3.5.1 | Local / local |
| System.IO.Packaging | 10.0.0.0 | 10.0.16 | Local / shared Desktop |
| System.Drawing.Common | 10.0.0.0 | 10.0.16 | Local / shared Desktop |

Locations came from loaded assemblies. The fixtures did not trigger Drawing's rotation path, so each process explicitly loaded Drawing for identification. The OpenXML product metadata referenced upstream commit `3139fdfd`. Packaging and Drawing referenced `70751fcf`.

## Publishing and preservation

After reproducing the verified win-x64 graph, ran `dotnet publish <app> -c Release --no-restore -o <separate-temporary-folder>` with `-r win-x64 --self-contained true` for Generator only. Inspected runtimeconfig and deps manifests, apphosts, Core libraries and app assemblies.

- Generator contained 405 files, including Core and Desktop 10.0.16, hostfxr, hostpolicy, CoreCLR, CoreLib and PresentationFramework. Executable versions were 0.4.0.0 and 0.4.0-alpha. Template and embedded logo bytes matched their sources.
- Importer contained 11 files, including both Core libraries. It requested shared Core and Desktop 10.0.0 with 10.0.16 installed. Executable versions were 0.1.0.0 and 0.1.0-alpha.
- Both outputs contained main window resources and both OpenXML assemblies at file version 3.5.1. Generator's runtime copies of Packaging, Drawing and SystemEvents matched Desktop 10.0.16 by SHA-256. Importer contained no private copies. Informational versions included the starting SHA because publishing preceded commit.

All 476 existing release files matched their preflight relative paths, byte lengths and SHA-256 hashes. No application logic, tests, templates, schemas, targets, SDK, workflows or installer files changed. No installation, deployment or release dispatch occurred. Interactive historical scanning remains deferred to final release acceptance.

## Hosted CI and rollback

Automatic approval review blocked the combined commit and push because of the new nullable warnings. The two project edits and this record remain local pending explicit review. No M7.2 push-triggered Build run exists yet.

Before publication, undo only the two version edits together by restoring both OpenXML references to 3.0.2. After publication, revert the atomic dependency commit on `modernization/net10`. Retain Packaging and Drawing 10.0.16. Repeat both restores, audits, builds, regression and document comparisons against M7.1. Leave main and the baseline tag unchanged.
