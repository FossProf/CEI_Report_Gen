# M11.5.2b.4 — Fixture Acceptance and Hosted Security Verification

## Status

**PARTIAL pending hosted matrix completion.** Starting commit: `15dc4d35303032cc537390181500dd6ab15b177b` on `modernization/net10`.

## Harness corrections

The fixture now has explicit `PASS`, `FAIL`, and `BLOCKED` classifications, aggregate nonzero failure behavior, separate fixture/integrated/native exit fields, clone revision checks, per-case twelve-lock SHA-256 inventories, coverage and fail-fast assertions, bounded integrated execution, retained diagnostics, and owned-process cleanup. HTTP evidence is phase-separated by request-log offsets in the per-case disposable directory. `-EvaluatorSelfTest` exercises twelve controls: invalid high/low exits, missing diagnostics, environment block, missing/changed/unexpected locks, incomplete coverage, continued operations, timeout, and valid nonblocking/blocking results. All twelve evaluator controls passed locally.

## Workflow

Added `.github/workflows/dependency-audit-verification.yml`. It is `workflow_dispatch` only, uses the accepted pinned checkout/setup actions, `windows-latest`, `contents: read`, disabled checkout credentials, a 45-minute timeout, isolated fixture execution, and an always-uploaded sanitized evidence artifact. It does not alter the existing Build or Release Build workflows and does not publish or create release artifacts.

## Native and hosted verification

The previous slice established direct native low/high controls and the loopback protocol. This slice adds the assertions needed to distinguish a real advisory result from an SDK, network, or process failure. The six-case integrated matrix must be dispatched manually after publication; a blocked Windows SDK lookup is classified `BLOCKED`, never accepted as a security-policy pass. The ordinary production audit, normal locked restore, twelve-lock immutability, and 476-file artifact preservation remain unchanged from M11.5.2b.3.

## Manual dispatch

1. Open GitHub Actions for `FossProf/CEI_Report_Gen`.
2. Select **Dependency Audit Verification**.
3. Choose **Run workflow**, branch `modernization/net10`, and dispatch.
4. Wait for completion; download the retained `dependency-audit-verification-*` artifact and review per-case JSON.

Remaining blocker: the dedicated hosted run and its six-case native matrix have not yet completed in this record.

