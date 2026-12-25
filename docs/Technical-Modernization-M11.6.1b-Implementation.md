# M11.6.1b — EXIF Regression Completion

## Status

**PASS for authorized implementation and hosted regression verification.**

- Branch: `modernization/net10`
- Starting commit: `60032aded12fdbadb662ac9799feaae915fe6329`
- M11.6.1a hosted Build 114: **success**
- M11.6.1a observed smoke total: 2,712 assertions
- Current hosted Build 118: **success**
- Current observed smoke total: **2,741 assertions** (the prior 2,609 baseline plus 132 new assertions)

## Corrections and additions

Transformed-output metadata now uses the decoded image's `PropertyIdList` rather than a general raw-byte EXIF parser. Identity coverage now includes JPEG without orientation metadata, PNG, unsupported orientation, malformed orientation beginning from valid orientation 6, and a deterministic SOI+EXIF-APP1+EOI undecodable JPEG fallback. The standalone eight-orientation literal oracle, dimension-derived samples, source-byte preservation and repeated-normalization checks remain intact.

The smoke suite now exercises actual `ReportStore.SaveReport`/reload photo persistence and actual `ReportGenerator.GenerateDraft`/TemplateFiller DOCX generation with orientations 2, 6 and 7. It verifies stored association, readability, neutral orientation, dimensions, source preservation, drawing relationship image parts and generated document structure. All fixtures remain temporary and are cleaned by the existing smoke workspace lifecycle.

## Verification boundary

The local environment still produces the established `MSB4184` Windows SDK access error, so native execution was not repeated locally. Hosted Build 118 completed dependency audit, locked restore, strict Debug/Release builds, Debug/Release smoke execution, and standalone utility build with zero warnings/errors. No production implementation, project configuration, dependency, lock, workflow, template, or artifact was changed.

## Preservation

Six normal and six RID lock files remain present. A fresh release artifact comparison reports 476 expected, 476 actual, zero missing, unexpected, size, or SHA-256 mismatches. Negative mutation controls remain unexecuted because they require a permitted native execution environment.

