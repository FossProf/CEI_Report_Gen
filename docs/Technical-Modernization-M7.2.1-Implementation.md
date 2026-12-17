# M7.2.1 — OpenXML nullable-reference compatibility correction

## Starting point and scope

The clean local checkout, its tracking branch and `git ls-remote` all identified `e2bc659d3234c61692a5222b28230ce3a312545f` on `modernization/net10`, matching technical review. That commit contains both OpenXML 3.5.1 edits and the original M7.2 record. Its pending-publication paragraph predates the actual push. This record reconciles the status without editing M7.2.

Implementation `2ac8a3462e764d50a56392023a63c27bff7e2c4a` changes only Generator.Core's `Services/TemplateFiller.cs` and Generator.SmokeTests' `CompatibilityChecks.cs` and `Program.cs`. This file is the only documentation change. No package, target, SDK, compiler, schema, workflow, template, installer or UI edits were made.

## Reproduced diagnostics and corrections

A fresh Debug build reproduced all 14 warnings and zero errors. Lines below refer to the starting commit. CS8602 covers possible null dereferences and CS8604 covers possibly null validator arguments.

| File | Line | Warning | Correction |
| --- | ---: | --- | --- |
| TemplateFiller.cs | 84 | CS8602 | Check the template root after the existing main-part check. Keep the body check and save the validated root. |
| TemplateFiller.cs | 150 | CS8602 | Reject a missing generated root before checking the body and scanning for unresolved content. |
| TemplateFiller.cs | 840 | CS8602 | Pass the already validated body into signature replacement. Keep the part for image relationships. |
| TemplateFiller.cs | 1001 | CS8604 | Check both part and root on each reopened validation input. Identify the affected file in the diagnostic. |
| CompatibilityChecks.cs | 53 | CS8604 | Require the document root before calling the OpenXML validator. |
| CompatibilityChecks.cs | 122 | CS8602 | Check the signature fixture's main part and root before enumerating controls. |
| Program.cs | 583 | CS8602 | Validate the readiness fixture before removing an alias. Save its checked root. |
| Program.cs | 1328 | CS8602 | Check the legacy signature document and body, then save that root. |
| Program.cs | 1380 | CS8602 | Require the caption fixture's part, root and body. |
| Program.cs | 1408 | CS8602 | Check the body before adding the unknown placeholder. Save the checked root. |
| Program.cs | 1425 | CS8602 | Check the broken-template fixture before removing a tag. Save the checked root. |
| Program.cs | 2783 | CS8602 | Validate generated document structure before inspecting fields and layout. |
| Program.cs | 2926 | CS8602 | Require the template and output main parts and each header root before hashing logo images. |
| Program.cs | 2956 | CS8602 | Require part, root and body before reading text. |

`ReportGenerator.GenerateDraft` runs template preflight before calling `TemplateFiller.Generate`. The filler now rejects absent template roots with `GenerationException` at `CopyTemplate`, matching its existing part and body handling. Output reopening and validation use `ValidateOutput`. Exceptions follow existing temporary-file cleanup before the move to the destination. No missing nodes are synthesized. Required test structures throw `InvalidDataException`. Unexpected fixture exceptions reach the smoke runner's existing failure handler and exit code 1. No warnings or assertions were suppressed.

## Negative coverage

The new section `Required OpenXML roots and output safety` adds eight assertions. It runs after the original 52 sections.

- Two synthetic templates contain an empty main part and a document root without a body, respectively. Direct filler calls exercise the guards that normal preflight can intercept. Each template is tried against a fresh destination and a copy of the finalized three-photo report with overwrite enabled. Four checks verify the precise stage and diagnostic. Two more verify no new output, no temporary DOCX and unchanged SHA-256 of the existing copy.
- Two checks require specific fixture failures when passing an empty main root to validation and when reading a header part without a root. Both diagnostics identify the part URI. Other exception types escape the negative-test helper.

An independent temporary harness confirmed that OpenXML 3.5.1 exposes null for zero-length main and header parts and allows a root with no body. Direct reflection calls on the compiled private methods exercised otherwise difficult-to-reach paths. `ValidateOutput` rejected an absent main part, absent root and absent body. `CollectValidationErrors` rejected an absent part and absent root. All five produced the expected `ValidateOutput` stage and distinct messages. These calls did not simulate corruption during a live save.

Malformed XML was a separate control. OpenXML threw `InvalidDataException` while loading the root. Generation reported invalid data at `PopulateText` and left no output. This control did not reach the explicit null guard. No case produced a null-reference failure. Tests addressed generation and output preservation, without changing the separate finalization contract.

## Build and dependency verification

With SDK 10.0.405, ran `dotnet restore <target> --force --no-cache` and repeated with `--runtime win-x64` for `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. Both sets of package graphs matched M7.2. For both modes, `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` reported no known vulnerabilities. There were no restore warnings or downgrades.

Both Core projects retain OpenXML 3.5.1 and Generator.Core retains explicit Packaging and Drawing.Common 10.0.16. Both OpenXML libraries resolve to 3.5.1 across all six `net10.0-windows` projects. Packaging, Drawing and SystemEvents remain 10.0.16 in the non-app graphs and framework-provided in the desktop apps.

Ran `dotnet build <target> -c <configuration> --no-restore --no-incremental`. Solution Debug, solution Release and standalone utility Release each finished with zero warnings and zero errors. The utility was never executed.

With `CEI_KEEP_WORKSPACE=1`, ran `dotnet src/CEI.ReportGenerator.SmokeTests/bin/<configuration>/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll` once in Debug and twice in Release. All three runs exited 0. Each passed the original 52 sections and 860 assertions plus one section and eight assertions, totaling 53 sections and 868 assertions. The original 52 headings and 883 diagnostic lines matched both retained logs in order.

## Document and importer comparisons

Compared six DOCX outputs from each run against both M7.1 and M7.2 Release fixtures. All 36 pairwise comparisons passed ZIP integrity checks. Part inventories, SHA-256 of every uncompressed part, media hashes, relationship identifiers and targets, and drawing extents matched. Exact XML bytes preserved metadata, narratives, signature content, headers and footers. No internal fields required normalization. ZIP envelope timestamps were excluded.

| Fixture | Parts | Media | Relationships | Drawing extents | Validation findings |
| --- | ---: | ---: | ---: | ---: | ---: |
| Approved template | — | — | — | — | 12 |
| Zero photos | 37 | 4 | 28 | 16 | 6 |
| One photo | 38 | 5 | 29 | 18 | 12 |
| Two photos | 39 | 6 | 30 | 20 | 12 |
| Three photos, finalized | 40 | 7 | 31 | 22 | 18 |
| Four photos | 41 | 8 | 32 | 24 | 18 |
| Typed signatures | 38 | 5 | 29 | 18 | 12 |

The template and six new Release validation records matched M7.2 by hash. The original six `tblLook` identities, identifiers, part and element paths, descriptions and once-per-table placements remain intact.

The isolated Desktop harness extracted the same five synthetic historical inputs. Full serialized results matched M7.1 and M7.2 with SHA-256 `C543884CEC49CEC6CE0B11FAD4142529D64971634C718F615E811A30B5286997`. One clean report, two warning cases and the expected invalid-file and non-report failures were unchanged. Input hashes were preserved. The harness also regenerated and reopened five reports with identical part hashes and validation results. No production archive was accessed.

## Publishing and preservation

Used `dotnet publish <app> -c Release --no-restore -o <temporary-directory>` for separate temporary destinations, adding `-r win-x64 --self-contained true` for Generator only. Inspected runtime configurations, dependency manifests, executable metadata, required libraries and compiled main-window resources.

- Generator contained 405 files, Core and Desktop 10.0.16, host and runtime files, version 0.4.0.0 / 0.4.0-alpha, the unchanged embedded logo and the byte-identical refined template.
- Historical Importer contained 11 files including both Core libraries, version 0.1.0.0 / 0.1.0-alpha. It requests shared Core and Desktop 10.0.0 with compatible 10.0.16 installed.
- Both shipped OpenXML and Framework assembly 3.5.1.0, file 3.5.1. Generator Packaging and Drawing matched Desktop 10.0.16 by hash, assembly 10.0.0.0 and file 10.0.1626.57010. Importer shipped no private copies. The Desktop harness loaded shared Packaging and explicitly loaded shared Drawing for identification. Informational version suffixes reflected the starting commit because publishing preceded commit.

All 476 original release files matched by case-sensitive relative path, size and SHA-256 before and after local verification. No application was installed or deployed. No production release workflow was dispatched. Interactive historical scanning remains deferred to release acceptance.

## Hosted verification and rollback

[Push build 49943322394](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49943322394) succeeded for `2ac8a34`. The Windows runner selected SDK 10.0.405, listed Desktop 10.0.16 and built Release with zero warnings and errors. The hosted smoke run passed all 53 sections and 868 assertions.

To undo the correction after review, run `git revert 2ac8a3462e764d50a56392023a63c27bff7e2c4a` on a clean `modernization/net10` checkout. This preserves OpenXML 3.5.1 and this record, restores the 14 known warnings and removes the extra negative tests. Repeat both restore modes, builds, original 52-section suite, document comparisons and release hashes before publishing any reviewed rollback. Keep main and the baseline tag unchanged.
