# M11.5.3 — Build Reproducibility Assessment

## Result

**PARTIAL / execution-environment limited.**

- Branch: `modernization/net10`
- Starting commit: `8c274e6e8064111dd00cb33e90b44a97057f99ee`
- Prior ordinary hosted Build: run 110, completed `success`
- Suspended M11.5.2b.4a synthetic advisory fixture was not modified, executed, or dispatched.

## Effective configuration assessment

The repository pins SDK `10.0.405` with `latestPatch` and stable releases. The six application/utility projects target `net10.0-windows`; the two application projects explicitly enable WPF and Windows Forms. Shared `src/Directory.Build.props` explicitly enables nullable reference types and implicit usings only. No repository property explicitly sets `ContinuousIntegrationBuild`, `PathMap`, `DebugType`, `DebugSymbols`, `Optimize`, `LangVersion`, publish trimming/ReadyToRun/single-file, or source-revision inclusion; those remain SDK/project defaults unless supplied by a command or workflow. Generator and importer version metadata is explicitly set in their project files. Effective MSBuild property extraction was attempted and failed before evaluation with the host's `MSB4184` Windows SDK lookup permission error.

## Controlled experiments

Experiments A and B (same-path repeated Release builds and cross-absolute-path builds) could not proceed to compilation because locked restore/MSBuild evaluation fails with:

`MSB4184: ToolLocationHelper.GetPlatformSDKDisplayName(Windows, 7.0) ... access to the per-user Microsoft SDK lookup directory is denied.`

The same limitation blocked current native locked restore and production dependency audit. No SDK targeting, permissions, project files, or production workarounds were changed. Consequently, current assembly/PDB/resource hash, metadata, path-map, and cross-checkout conclusions are **unverified**, not inferred.

The accepted historical M11.5.2b.1 evidence remains reference-only: Generator publishes contained 405 files; Importer publishes contained 11 files. That record observed generated binary/metadata hash differences but no inventory or size differences. It is not a replacement for current native execution.

Generator and Importer publish experiments were not repeated, and no installer or release pipeline was executed. Candidate `ContinuousIntegrationBuild`/`PathMap` settings were not applied because there is no current path-difference evidence and the environment prevents the baseline build.

## Preservation and dependency checks

The current release artifact comparison was executed against the committed manifest: **476 expected, 476 actual, 0 missing, 0 unexpected, 0 size/hash mismatches**. Twelve committed lock files remain present and unchanged by this assessment. Current legitimate audit and normal locked restore attempts were blocked by the same MSB4184 environment error. No synthetic advisory fixture operation was repeated.

## Regression and recommendation

Current Debug/Release compilation, smoke execution, and utility build could not be rerun because the Windows SDK evaluation failed before compilation. The accepted baseline remains 57 regression sections and 2,609 assertions from prior hosted verification; this slice adds no new native regression evidence.

Recommendation: **D — assessment is blocked by the execution environment.** Do not introduce permanent reproducibility configuration based on source inspection alone. Re-run Experiments A–C and both publish comparisons on a permitted Windows runner, then classify each differing file using assembly metadata, PDB, generated-resource and path evidence. No production configuration change is justified by the evidence currently available.

