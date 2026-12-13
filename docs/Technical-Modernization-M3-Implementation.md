# SPINgen M3 — Compatibility regression coverage

13 December 2026 · `modernization/net10` · Clean starting commit `933d062b560d10f4c6a720114e8c86dae152d8d9`

## Changes and existing coverage

The existing console smoke suite already reopened generated Word documents, checked header logos, dimensions, borders and signature counts, exercised portable paths, search and report numbering, and tested collisions, rollback, parsing, review and batch commit. It derived allowed validation errors from the input template during each run. Two pairs of template images shared identical bytes, which made some image swaps invisible. Checking only that archive files existed could also miss changes to their contents.

- `src/CEI.ReportGenerator.SmokeTests/Program.cs` extends the existing scenarios and replaces a profile-dependent recent-project check. It retains the console entry point, failure exit code and temporary workspace cleanup.
- `src/CEI.ReportGenerator.SmokeTests/CompatibilityChecks.cs` contains the reviewed validation identities, structured report field checks, signature verification, literal JSON fixtures, SHA-256 snapshots and shared assertion counter.
- `docs/Technical-Modernization-M3-Implementation.md` records the coverage and evidence. No changes to product code, template, project files, dependencies, installer, SDK selection or CI.

## Fixture design and isolation

Each run creates a GUID-named temporary workspace. The default approved template is opened read-only or copied into that workspace. Existing media extraction supplies four byte-distinct photographs and two different signature stand-ins. The report cases use fixed dates, report numbers and explicit narrative text. Reason, Observations and Results are three lines of the existing Observations value. The application has no separate Reason or Results properties. No schema changes are implied.

Two synthetic roots, NorthWing and SouthWing, contain literal camel-case JSON independent of the current serializer, identical report numbers, an omitted draft status, a numeric final status, fixed UTC timestamps, a relative signature and a stored photo without its original source. Snapshots compare relative file names and SHA-256 before and after reads and across edits. The historical checks cover direct parser input, the five-file recursive scan corpus, duplicate and conflicting imports, batch commit and imported record deletion. Separate SHA-256 checks apply to accepted previews and immutable final documents. Report content and layout checks use Open XML structure.

**Test harness isolation finding.** The inherited recent-project test temporarily replaced the current profile's recent list and attempted restoration in a finally block. The initial diagnostic and preliminary verification runs used that path. No restoration error was logged. The final harness instead round-trips RecentProjectEntry through JsonStore under the workspace and verifies the nested project folder. Direct RecentProjectStore operations remain outside isolated coverage because the store hardcodes its profile location. Existing settings tests check default path conventions and use temporary files for persisted state. No installed app or production project directory is needed.

## Reviewed Open XML debt

`VerifyValidation` checks the main Word document using the existing SDK validator. The six distinct findings share ID `Sch_UndeclaredAttribute`, part `/word/document.xml` and normalized XPath `/w:document[N]/w:body[N]/w:tbl[N]/w:tblPr[N]/w:tblLook[N]`. Each description below is exact.

| Attribute | Description |
| --- | --- |
| firstRow | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:firstRow' attribute is not declared.` |
| lastRow | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:lastRow' attribute is not declared.` |
| firstColumn | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:firstColumn' attribute is not declared.` |
| lastColumn | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:lastColumn' attribute is not declared.` |
| noHBand | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:noHBand' attribute is not declared.` |
| noVBand | `The 'http://schemas.openxmlformats.org/wordprocessingml/2006/main:noVBand' attribute is not declared.` |

The template has two affected tables, giving 12 raw occurrences. The five generated reports contain one metadata table plus one table per pair of photos, rounded up. Zero through four photos therefore produce **6, 12, 12, 18 and 18** occurrences respectively. The test requires every identity exactly once at each expected table index. An added, missing, relocated or changed finding fails even when the distinct count is unchanged. Review changes before editing expectations. No suppression or template repair was introduced.

## Compatibility coverage matrix

Locations refer to Program.cs unless a helper is named. Each row covers a scenario or group of related assertions.

| Requirement | Scenario and evidence | Result |
| --- | --- | --- |
| Zero, one and multiple photos, reopening | 0–4 photo loop and VerifyGeneratedDocument reopen each preview with WordprocessingDocument.Open and inspect the body. | Pass |
| Reason, Observations, Results and multiline text | VerifyReportFields reconstructs Text and Break nodes after the observations label and compares all three lines in order. | Pass |
| Project and inspection metadata | VerifyReportFields checks the report heading, project, owner, contract, contractor, date, location, weather, temperature, inspector, personnel, work, drawings and discrepancy values by label. | Pass |
| Ordered photos, captions, relationships, embedding | AssertPhotoSizing resolves embedded image parts in document order, checks bytes against distinct sources and pairs each with the following caption row. Empty-caption scenario checks alignment. | Pass |
| Layout and logos | AssertPhotoSizing, AssertPhotoTablesBorderless and AssertLogosUnchanged check height, aspect, table count, borders and header media. Zero-photo case checks removal. | Pass |
| Signatures, controls and placeholders | VerifySignatureRoles maps both aliases to expected bytes. Existing typed and legacy signature scenarios check replacement, names and persistence. VerifyGeneratedDocument checks drawings and unresolved project tokens. | Pass |
| Validation identities and multiplicity | VerifyValidation on the approved template and each photo-count preview. | Pass |
| Existing project and draft JSON | Relative-folder round trip and VerifyLegacyJson check load, edits, save, reload, defaults, multiline text, dates, relative signatures, stored photos and omitted fields. | Pass |
| Final metadata and read-only fixture integrity | VerifyLegacyJson verifies final status, output name, timestamp and empty photos. Snapshots protect read-only loads and the unrelated final JSON. | Pass |
| Isolation and search | VerifyLegacyJson searches two projects with reports 7 and 8 and checks neighbor hashes. Existing search service and snippet scenarios cover matching and filtering. | Pass |
| Creation, preview and numbering | Draft factory, repeated preview, next-number synchronization and manual override scenarios exercise the existing transitions. | Pass |
| Finalization and preservation | Three-photo finalization compares accepted preview bytes with final output. Existing metadata-only edit, duplicate file, foreign ownership, second finalization and rollback checks remain. | Pass |
| Historical names and field extraction | Historical scanner and deterministic parser exercise dates, report numbers, extracted content, warnings, invalid documents and source SHA-256. | Pass |
| Review, commit and duplicate handling | Review transitions, commit engine, conflicting numbers, folder collisions, staging failure and indexed search exercise successful and rejected imports. | Pass |
| Historical archive preservation | Snapshot and AssertUnchanged compare complete scan, batch, collision and delete fixtures. Original imported file hash is checked before deliberate removal by the offline-search test. | Pass |

## Local verification

Windows x64, SDK 10.0.405 as selected by M2. The pre-change probe used the existing harness and a temporary diagnostic copy to inspect the approved template's raw validation records and generated report structure. The following commands verify the final harness from the repository root.

```powershell
dotnet --version
$solution = 'CEI_Report_Gen.sln'
$tool = 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj'
foreach ($target in $solution, $tool) {
    dotnet restore $target --force --no-cache
}
foreach ($target in $solution, $tool) {
    dotnet package list --project $target --no-restore --include-transitive --vulnerable
}
dotnet build $solution -c Debug --no-restore
dotnet src/CEI.ReportGenerator.SmokeTests/bin/Debug/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll
dotnet build $solution -c Release --no-restore
dotnet src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll
dotnet src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll
dotnet build $tool -c Release --no-restore
```

- Fresh restores, both solution builds and the standalone utility build passed. Zero build warnings and errors. The utility was never executed.
- Both transitive scans reported no known vulnerabilities. Package IDs and versions in all six normal restore graphs matched preflight. Packaging remains 8.0.1. XML inspection confirmed all six projects still target `net8.0-windows`.
- Debug, Release and repeated Release each exited 0. Each ran **52 named sections** with **860 successful calls to Assert**. Each emitted 883 `ok:` lines in the same order. The sections group related scenarios, including five separate report generations. The counter measures executed assertions, including loop iterations. It excludes independent throw-based guards and manual progress messages.
- SHA-256, relative path and size comparisons matched all 476 existing installer, release and publish files. No release workflow or packaging script was invoked.

## Negative controls

A disposable build of the smoke sources referenced the same projects. A separate invocation selected each deliberate mismatch. Each run exited **1** at the intended diagnostic and removed its test workspace. The controls were confined to temporary copies and removed before committing.

| Temporary mismatch | Observed failure |
| --- | --- |
| Append a space to synthetic project.json after taking its snapshot | The read-only comparison named project.json even though JSON parsing succeeded. |
| Replace firstRow in the expected identity set | The validator rejected the actual firstRow identity with its ID, part, normalized path and description. |
| Change the Results sentence in the first synthetic report | The narrative comparison identified report #1 and the General observations/remarks field. |
| Swap the first two expected image sources after generating the two-photo report | Photo 1 failed its embedded-image comparison. |
| Append bytes to synthetic batch source #300 after import | The batch archive comparison named the changed DOCX. |

## Limitations and review findings

The earlier cleanup silently ignored a failed recursive delete. During preliminary verification a malformed synthetic DOCX remained in the scan directory after each run. This is consistent with a file handle awaiting finalization after a failed open. The underlying cause was not independently proven. The observed residues were removed after checking their paths and test-only contents. The harness now retries an I/O failure once after pending finalizers run and reports a nonzero result for persistent cleanup failures. The existing explicit `CEI_KEEP_WORKSPACE` option remains available. All three final workspaces were checked for removal.

No failing production compatibility assertion was found. The strict baseline covers the approved main document and the five photo scenarios. It does not certify other templates, Word rendering, UI, installers or production archives. Tests use the default repository template. An explicit `CEI_TEMPLATE_PATH` override must meet the same expectations. No global validation suppressions were added.

## Hosted CI and acceptance

**PASS.** Pushing [8eaa309](https://github.com/FossProf/CEI_Report_Gen/commit/8eaa309f0406f0cdcb43ab1261f426bfbb968245) to `modernization/net10` triggered [GitHub Actions Build 49163335109](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49163335109). The Windows Release build logged zero warnings and zero errors. The smoke process reported 860 assertions passed and completed successfully. No workflow change was required.

## Rollback

On `modernization/net10`, revert the documentation commit and then run `git revert 8eaa309` to restore the previous smoke sources. This would also bring back the profile-dependent recent list test and silent cleanup behavior. Use an isolated Windows test profile before rerunning that earlier harness. Repeat the restore, build, smoke and dependency checks above and confirm the branch Build job. No product, user data, main branch or tag rollback is required.
