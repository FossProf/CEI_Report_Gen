# LM2.1 — Modernized Photograph Formatting Integration

## Scope and references

- Repository: `FossProf/CEI_Report_Gen`
- Branch: `feature/application-modernization`
- Modernization baseline: `d51b3fab6ffed43454fc9ee13878b80e5d899a52`
- Accepted legacy generator reference: `8afe7d1017ac2eaa301e31fec25a352995aadb0a`
- Accepted standalone converter reference: `c1e7666f78014ddd9459bd0ba719360481581da1`
- Primary LM1.1 formatting reference: `601ee1b876279ca3b9267127cc037c60aca7f02e`
- LM1.2c heading-removal reference: `3baf6bd`
- LM2.1 implementation commit: recorded after the correction is committed.

Only the modernized production generation path was changed. The legacy maintenance branches, `main`, `modernization/net10`, installer configuration, dependencies, package locks and application schemas were not modified.

## Selective integration

The accepted photograph-formatting behavior was ported selectively into `src/CEI.ReportGenerator.Core/Services/TemplateFiller.cs`. The standalone historical conversion utility was not imported, and neither maintenance branch was merged wholesale.

Generated reports now:

- remove the recognized photograph placeholder table and repeat-page instruction;
- remove the complete `Photo Documentation` heading paragraph;
- insert ordinary body-level inline drawings rather than tables, floating objects or text boxes;
- center photographs and captions;
- set photograph trailing and caption preceding spacing to zero;
- set caption trailing spacing to 480 twips;
- keep each photograph with its caption;
- apply a Word `NoChangeAspect` lock by default;
- preserve source proportions and avoid enlargement;
- calculate bounds from the actual section page size and margins with caption and pagination allowances;
- start photographs 3, 5, 7 and later odd-numbered pairs on new pages; and
- remove the entire photograph section for zero-photo reports without producing an empty page.

If the original heading carries `pageBreakBefore`, that property is transferred to the first generated photograph before the heading is removed. Signature content controls, signature images, header logos, unrelated images, narrative tables and other report content remain on their existing paths and are not used as photograph slots.

## Verification

The existing modernized regression suite was updated to assert the production path rather than the former table-based photo layout. It verifies body-level photo/caption adjacency, aspect-ratio locks, positive bounded dimensions, proportions, centered paragraphs, accepted spacing, page-break grouping, heading removal, zero-photo behavior, signature/logo preservation, unrelated-table preservation and OpenXML validation identities.

Results:

- Debug build: PASS, 0 warnings and 0 errors.
- Release build: PASS, 0 warnings and 0 errors.
- Debug smoke suite: PASS, 2,942 assertions, `ALL SMOKE TESTS PASSED`.
- Release smoke suite: PASS, 2,942 assertions, `ALL SMOKE TESTS PASSED`.
- Coverage includes 0–5 photos, larger counts, mixed source media, captions, signatures, logos, narrative tables, draft generation, finalization, persistence, failure safety and historical compatibility.
- The isolated Release executable launched with a visible window and closed normally.

Microsoft Word's final pagination engine was not independently automated; OpenXML page-break and grouping properties were verified structurally and remain subject to product-owner Word UAT.

## UAT package

The isolated self-contained Windows x64 Release build is under `tmp/lm21-modernized-photo-uat/`:

`tmp/lm21-modernized-photo-uat/CEI.ReportGenerator.App.exe`

- Configuration: Release, `win-x64`, self-contained, single-file.
- SHA-256: `527F039A2B6FB3C5B7FE4A4F3CF33B5A4445C71EC6CCE47725B24E65AD7569F9`.
- File length: 67,126,942 bytes.
- Build timestamp: `2026-12-31T00:21:09.3290376Z`.
- Source implementation commit: recorded after the LM2.1 correction is committed.

Use the executable only with synthetic or separately authorized project data. It does not replace the operational legacy installation and no production release was created.

## Known limitations and rollback

Product-owner UAT should review representative generated Word files for visual pagination, caption appearance and manual Word editing behavior. The automated suite verifies the document structure and preservation contracts but cannot substitute for Word's layout renderer.

To roll back LM2.1 before review, revert the LM2.1 commits on `feature/application-modernization`; the pre-integration modernization checkpoint remains `d51b3fab6ffed43454fc9ee13878b80e5d899a52`. No protected branch or legacy maintenance branch was changed.
