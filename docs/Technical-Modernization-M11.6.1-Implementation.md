# M11.6.1 — Permanent EXIF Regression Coverage

## Status

**PARTIAL.** Permanent smoke-test coverage was added, but native compilation and hosted acceptance remain pending because the managed environment reproduces the documented Windows SDK `MSB4184` access restriction.

M11.6.1a corrects the fixture defects identified by hosted Build 112: the EXIF orientation tag now writes both bytes of `0x0112`, portrait samples are row-major and dimension-derived, independent metadata checks verify the tag, and identity/fallback fixtures cover PNG, unsupported and malformed metadata, and undecodable oriented JPEG input.

- Branch: `modernization/net10`
- Starting commit: `4912e894739f77f73675f3f37b6cb022d6035a1b`
- Prior ordinary hosted Build: run 111 was the current M11.5.3 build (native result recorded separately).
- Suspended advisory fixture was not modified or executed.

## Implementation

Added `ImageNormalizationChecks.cs` and registered it in the existing smoke-test `Program.cs`. The checks generate temporary asymmetric 48x24 JPEGs, inject and verify valid EXIF orientation values 1–8, use a literal independent quadrant oracle, verify dimensions and pixel-region colors with JPEG tolerance, verify neutralized metadata, repeated-normalization stability, and unchanged source bytes. A deterministic non-image fallback check is included. All owned bitmap, graphics, brush, stream, and image resources are disposed through scoped ownership. No binary fixtures or new dependencies were added.

The expected mappings are literal and independent of `ImageNormalizer`'s switch: orientations 1–4 retain landscape dimensions and orientations 5–8 swap dimensions. ReportStore and TemplateFiller integration and mutation controls were not executed because the host could not compile the smoke project; no production defect was demonstrated and no production code was changed.

## Native verification

The permitted Release smoke-test build was attempted with `--no-restore -p:TreatWarningsAsErrors=true`. It failed before compilation with:

`MSB4184: ToolLocationHelper.GetPlatformSDKDisplayName(Windows, 7.0) ... access to the per-user Microsoft SDK lookup directory is denied.`

Per the slice restriction, no repeated workaround, targeting change, permission change, or production workaround was attempted. Debug/Release builds, smoke execution, repeated smoke execution, utility build, dependency audit, and locked restore therefore remain unverified locally and must be verified by the ordinary hosted Build.

## Preservation

The repository still contains six normal and six RID lock files. No lock, package, project, workflow, template, or production source file was changed. The current release artifact comparison remains 476 expected, 476 actual, zero missing, unexpected, size, or hash mismatches.

## Remaining limitations

The new assertions have not yet been observed in a native smoke run, and the hosted Build for this commit is required to establish the actual new section/assertion totals and zero-warning result. ReportStore/TemplateFiller DOCX image association and negative mutation controls are consequently unexecuted rather than claimed as passed.

