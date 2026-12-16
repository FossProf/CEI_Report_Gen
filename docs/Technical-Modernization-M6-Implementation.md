# M6 — System.Drawing.Common modernization

## Scope and version selection

Started on clean `modernization/net10` at `2daf8e0dbbd69ae2a2c1f7507af874d61985fac4`. The only implementation edit changes `System.Drawing.Common` from 8.0.8 to 10.0.16 in `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`. This record is the only other file.

[NuGet](https://www.nuget.org/packages/System.Drawing.Common/10.0.16) lists .NET 10 assets and the SystemEvents dependency. [Microsoft's support table](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) listed 10.0.16 as the active .NET 10 LTS patch on December 14, 2026. The Windows platform restriction fits all six `net10.0-windows` projects. A temporary exact-version restore with NuGet audit enabled for all dependencies succeeded before the edit. No known vulnerable packages were reported.

M1 Packaging 8.0.1, M2 SDK 10.0.405, M3 assertions, M4 configuration-specific invocation and M5 Windows targets were intact. Local Core, Desktop and ASP.NET Core runtimes were 10.0.16.

## Production use

`CEI.ReportGenerator.Core/Services/ImageNormalizer.cs` is the sole direct Drawing API consumer. It reads EXIF orientation, returns original bytes for normal orientation, rotates or flips a Bitmap for orientations 2–8, removes tag 0x0112 when present and encodes JPEG. Its existing error fallback returns the source bytes. `ReportStore.cs` calls it for photo storage and `TemplateFiller.cs` for Word embedding. No production code, test, template, schema, app version, UI, SDK, installer or workflow changed.

## Dependency evidence

Before and after the change, ran `dotnet restore <target> --force --no-cache` and repeated with `--runtime win-x64` for `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. Compared saved `project.assets.json` targets across six normal and twelve RID-restore graphs. All graphs retain DocumentFormat.OpenXml and DocumentFormat.OpenXml.Framework 3.0.2. The table covers all remaining packages in both modes.

| Project | Drawing.Common | Microsoft.Win32.SystemEvents | System.IO.Packaging |
| --- | --- | --- | --- |
| Generator.Core | direct 8.0.8 → 10.0.16 | 8.0.0 → 10.0.16 | direct 8.0.1 |
| Importer.Core | transitive 8.0.8 → 10.0.16 | 8.0.0 → 10.0.16 | 8.0.1 |
| Generator.SmokeTests | transitive 8.0.8 → 10.0.16 | 8.0.0 → 10.0.16 | 8.0.1 |
| UpdateTemplateTags | transitive 8.0.8 → 10.0.16 | 8.0.0 → 10.0.16 | 8.0.1 |
| Generator.App | Desktop, pruned | Desktop, pruned | Desktop, pruned |
| Importer.App | Desktop, pruned | Desktop, pruned | Desktop, pruned |

SystemEvents was the only transitive version change. Both packages moved from `lib/net8.0` to `lib/net10.0` and their empty buildTransitive markers moved from net6.0 to net8.0. SystemEvents selects `runtimes/win/lib/net10.0` on Windows. Drawing also supplies System.Private.Windows.Core and System.Private.Windows.GdiPlus as DLLs within the package. Desktop pruning remained unchanged. No downgrades or restore warnings occurred. After each restore mode, `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` found no known vulnerabilities for any project against the configured sources.

## Builds and compatibility

Used `dotnet build <target> -c <configuration> --no-restore --no-incremental`. The baseline Release solution, updated Debug and Release solution and standalone Release utility built with zero warnings and errors. The utility was never executed.

With `CEI_KEEP_WORKSPACE=1`, ran `dotnet src/CEI.ReportGenerator.SmokeTests/bin/<configuration>/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll`. Baseline Release, updated Debug and two updated Release runs each passed 52 sections and 860 assertion calls. All 936 section, diagnostic and assertion-count lines matched in order. Tests covered aspect ratios, ordering, captions, signatures, header logos, borderless tables, historical import and archive preservation. The six reviewed OpenXML validation identities retained the template and report multiplicities for 2 template tables and 1, 2, 2, 3 and 3 report tables respectively.

A temporary harness passed the same asymmetric synthetic JPEG through the compiled normalizer for EXIF 1–8 with the old and new packages and with Desktop 10.0.16. Loaded assembly paths confirmed package versus shared runtime selection. Output hashes matched for every orientation. Dimensions were 48×24 for 1–4 and 24×48 for 5–8. Only orientation 1 returned the original bytes.

## DOCX comparison

Used separate retained synthetic workspaces with identical fixed report values, dates and ordered fixture media. Compared each updated run against baseline using ZIP integrity checks, exact part names and uncompressed bytes, media SHA-256, XML image relationship IDs and targets, and drawing extents. Included the finalized three-photo file and the typed-signature fixture.

| Photos or fixture | Parts | Media | Image relationships | Drawing extents |
| --- | ---: | ---: | ---: | ---: |
| 0 | 37 | 4 | 4 | 16 |
| 1 | 38 | 5 | 5 | 18 |
| 2 | 39 | 6 | 6 | 20 |
| 3 | 40 | 7 | 7 | 22 |
| 4 | 41 | 8 | 8 | 24 |
| Typed signatures | 38 | 5 | 5 | 18 |

All 18 comparisons were identical, including narrative, document properties, signature content and headers. ZIP container metadata including entry timestamps was excluded. Temporary workspace GUIDs differed outside the documents. No internal fields required normalization.

## Isolated publishing and preservation

Used separate temporary outputs with `dotnet publish <app> -c Release --no-restore -o <temporary-directory>` and added `-r win-x64 --self-contained true` only for Generator. Inspected executable metadata, runtimeconfig, deps manifests and output files.

- Generator produced 405 files, version 0.4.0.0 / 0.4.0-alpha, with Core and Desktop 10.0.16 included. The template and embedded logo matched repository bytes.
- Historical Importer produced 11 files, version 0.1.0.0 / 0.1.0-alpha. It requests Core and Desktop 10.0.0 and uses the installed compatible patch. Neither application manifest adds private NuGet dependencies for Drawing, SystemEvents or Packaging.
- Generator's runtime-pack copies of all three DLLs and the two private Windows helper DLLs matched installed Desktop 10.0.16 by SHA-256. Each had assembly version 10.0.0.0 and file version 10.0.1626.57010. Importer ships no local copies. The direct package probe independently loaded Packaging 8.0.1 from its application output. Both app informational versions carried the starting SHA because testing preceded commit.

All 476 existing release files matched the preflight inventory by case-sensitive relative path, length and SHA-256 across installer (2), publish/win-x64 (470) and release (4). No production data, deployment, installation or release dispatch was involved.

## Hosted verification and limitations

[GitHub Actions Build 49713377733](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49713377733) passed on the push of `712a893df476ef29dd8c8da16be0e26f697c58e3` to `modernization/net10`. The Windows runner selected SDK 10.0.405 and listed Desktop 10.0.16. Release built with zero warnings and errors. The `net10.0-windows` smoke DLL passed all 52 sections and 860 assertions.

M5 owner acceptance recorded 11 successful checks and zero failures. Interactive historical scanning remains deferred to final release acceptance. M6 used automated tests and isolated publishes.

## Rollback

On a clean `modernization/net10` checkout, run `git revert 712a893df476ef29dd8c8da16be0e26f697c58e3` to undo the dependency change while retaining this record. Repeat both restore modes, audits, builds, regression and document checks. Confirm Drawing 8.0.8, SystemEvents 8.0.0, unchanged Desktop pruning and preserved release hashes. Leave main and the baseline tag untouched.
