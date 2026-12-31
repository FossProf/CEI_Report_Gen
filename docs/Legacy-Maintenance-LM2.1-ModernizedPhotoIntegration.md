# LM2.1 - Modernized Photograph Formatting Integration

## Scope and references

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `feature/application-modernization`
- Modernization baseline: `d51b3fab6ffed43454fc9ee13878b80e5d899a52`
- Accepted legacy generator reference: `8afe7d1017ac2eaa301e31fec25a352995aadb0a`
- Accepted standalone converter reference: `c1e7666f78014ddd9459bd0ba719360481581da1`
- Primary LM1.1 formatting reference: `601ee1b876279ca3b9267127cc037c60aca7f02e`
- LM1.2c heading-removal reference: `3baf6bd`
- LM2.1 implementation commit: `3a46e51`
- LM2.1a corrective implementation commits: `0c1bc24`, `0ac1387`

Only the modernized production generation path was changed. Legacy maintenance branches, `main`, `modernization/net10`, installer configuration, dependencies, package locks and application schemas were not modified.

## LM2.1 behavior

The accepted photograph-formatting behavior was ported selectively into `src/CEI.ReportGenerator.Core/Services/TemplateFiller.cs`. The standalone historical conversion utility was not imported, and neither maintenance branch was merged wholesale.

Generated reports now:

- remove the recognized photograph placeholder table and repeat-page instruction;
- remove the recognized `Photo Documentation` heading only on a normalized exact structural match;
- insert ordinary body-level inline drawings rather than tables, floating objects or text boxes;
- center photographs and captions;
- set photograph trailing and caption preceding spacing to zero;
- set caption trailing spacing to 480 twips;
- keep each photograph with its caption;
- apply a Word `NoChangeAspect` lock by default;
- preserve source proportions and avoid enlargement;
- calculate bounds from the actual section page size and margins with caption and pagination allowances; and
- start photographs 3, 5, 7 and later odd-numbered pairs on new pages.

## LM2.1a pagination correction

The bundled refined template contains a separate empty paragraph with an inline page break immediately before the photograph placeholder table. LM2.1a identifies that paragraph only when it is the direct table predecessor, has no text, and contains a page break. The paragraph is removed with the recognized photo section for zero-photo reports. For non-empty reports it is retained as the single dedicated photo-page break; a heading `pageBreakBefore` is used only when that separate break is absent. Unrelated narrative page breaks and section properties are not removed.

Photo heading detection now normalizes whitespace and requires a case-insensitive exact `Photo Documentation` match for the preceding paragraph, preventing unrelated narrative text from being removed. The repeat instruction remains structurally adjacent matching and is removed as before.

## Verification

The production-path smoke suite verifies:

- zero through five photographs and a larger odd count (seven);
- mixed source media, multiline captions and retained image bytes;
- one dedicated initial page break for non-empty reports and no dedicated photo break for zero-photo reports;
- page breaks before photographs 3, 5 and 7, with no page breaks inside photo-caption pairs;
- body-level photo/caption adjacency, centered paragraphs, KeepNext, accepted spacing and aspect-ratio locks;
- positive bounded dimensions and preserved source proportions;
- heading/instruction removal, signature/logo preservation, unrelated report tables and OpenXML validation identities.

Results:

- Debug build: PASS, 0 warnings and 0 errors.
- Release build: PASS, 0 warnings and 0 errors.
- Debug smoke suite: PASS, 3,288 assertions, `ALL SMOKE TESTS PASSED`.
- Release smoke suite: PASS, 3,288 assertions, `ALL SMOKE TESTS PASSED`.
- Release smoke workspace was preserved temporarily to package representative documents; it is outside the repository and contains synthetic test data only.

Microsoft Word's final pagination engine was not independently automated or visually inspected. The suite verifies OpenXML page-break, grouping and preservation properties; product-owner Word UAT remains required for rendered pagination.

## UAT package

The isolated self-contained Windows x64 Release build is under `tmp/lm21a-modernized-photo-uat/`:

`tmp/lm21a-modernized-photo-uat/CEI.ReportGenerator.App.exe`

- Configuration: Release, `win-x64`, self-contained, single-file.
- SHA-256: `0E220178187C1B42CA7876685C484B2030579D68E2A01237CA9A4A722DCAEDD1`.
- File length: 148,676,785 bytes.
- Build timestamp: `2026-12-31T01:44:58.2405140Z`.
- Source implementation commit: `0ac1387` (plus the core correction in `0c1bc24`).
- Representative generated documents: `tmp/lm21a-modernized-photo-uat/representative-documents/photos-0.docx`, `photos-1.docx`, `photos-2.docx`, `photos-3.docx`, `photos-5.docx` and `photos-7.docx`.

Use the executable and documents only with synthetic or separately authorized project data. It does not replace the operational legacy installation and no production release was created.

## Known limitations and rollback

Product-owner UAT should review the representative Word files for visual pagination, caption appearance and manual Word editing behavior. The automated suite cannot substitute for Word's layout renderer.

To roll back LM2.1a before review, revert the LM2.1a commit on `feature/application-modernization`; the accepted LM2.1 state is `a83d1178f1d0de3b2fe01a9dcdbfaf90d914afa5`. No protected branch or legacy maintenance branch was changed.
