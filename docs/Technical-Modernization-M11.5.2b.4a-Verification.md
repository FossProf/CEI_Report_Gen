# M11.5.2b.4a — Verification Harness Correction

## Result

**PARTIAL.** Harness correctness is verified locally; the integrated native matrix remains pending separate authorization and a permitted Windows environment.

- Branch: `modernization/net10`
- Starting commit: `d7a133c5ff3afe7b520fd881fe3581b447b57625`
- M11.5.2b.4 ordinary Build: run 109, completed `success`

## Corrections

The fixture now reuses `DependencyLockCommon.ps1` for the complete twelve-file filesystem inventory and SHA-256 hashes, parses operation/graph/coverage records deterministically, excludes the policy announcement from native diagnostic extraction, separates native request evidence from readiness/protocol probes, bounds integrated execution, validates clone revisions, preserves structured timeout/environment failures, and provides function-level self-tests. The workflow remains `workflow_dispatch` only and was not dispatched in this slice.

## Function-level acceptance

`-FunctionSelfTest` passed all five actual function-level checks: valid twelve-lock inventory, missing-lock rejection, complete operation parser, policy-announcement exclusion, and native HTTP evidence parsing. Existing `-EvaluatorSelfTest` passed all twelve evaluator controls. These are harness tests, not substitutes for native NuGet advisory evaluation.

## Current local evidence

The legitimate production audit and normal locked restore were attempted. Both are blocked by the managed host's existing `MSB4184` Windows SDK lookup permission error before restore evaluation. No production workaround was introduced. The current artifact comparison was independently executed: expected 476, actual 476, missing 0, unexpected 0, mismatches 0.

## Workflow limitation

The dedicated workflow is present only on `modernization/net10`; the available GitHub connector exposes no workflow-dispatch operation. It was therefore not dispatched, consistent with the slice restriction. Manual dispatch remains the required next step after technical review.

No production scripts, source, project files, dependencies, locks, release artifacts, or existing workflows were modified. The four authorized tracked files are the fixture script, README, dedicated workflow, and this record.

