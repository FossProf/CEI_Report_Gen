# F1.7a — Workspace Navigation Verification and Closeout

## Status

Starting commit: `2e8a6800d6258e36cc39aacaf42ecaefca01dad0`. This corrective slice remains on `feature/application-modernization`; independent review is pending.

## Corrections and coverage

- `WorkspaceNavigator` now rejects empty definitions, empty IDs, whitespace-only IDs and duplicate IDs using ordinal identity comparison. Failed activation leaves the active workspace unchanged.
- `WorkspaceNavigationChecks` uses production `WorkspaceRegistry`/`WorkspaceNavigator` coverage for literal five-ID/display-name contracts, default Overview, valid/invalid/repeated/switch activation, reserved classification and invalid-definition rejection. Full `MainWindow` STA visual-tree integration remains a documented limitation.
- The shell uses one native `TabControl` with five retained `TabItem` instances. Tab content is created once and remains owned by its TabItem; switching changes visual-tree attachment and may produce normal WPF `Loaded`/`Unloaded` events. Continuous attachment and keyboard-focus retention are not claimed. No refresh is requested by tab switching.

The dependency inventory correction is twelve physical tracked files: six `packages.lock.json` files and six `packages.win-x64.lock.json` files.

## Acceptance reconciliation

The 20/20 F1.7 UAT result was provided directly by the user in chat (“all uat tests pass”) on December 28, 2026 and is recorded as explicit product-owner acceptance. It is distinct from automated regression results and hosted CI status. F1.6 acceptance remains 24 PASS, 0 FAIL, 0 NOT TESTED.

## Verification and limitations

- Release smoke: PASS, `2,828` assertions and `ALL SMOKE TESTS PASSED` (2,824 prior baseline plus four focused validation assertions; the prior tautological content assertion was replaced, not retained).
- Release build: PASS, 0 warnings/errors. Standalone utility compilation: PASS; utility not executed.
- Strict Debug build: BLOCKED locally after the already-running SPINgen process (PID 14048) locked the Debug Core DLL. The process was not terminated. Debug smoke was not claimed as successful.
- Hosted Builds 144, 145 and 146: PASS (success conclusions confirmed through GitHub Actions).
- Dependency audit: PASS in normal and `win-x64` modes; dependency versions and workflows unchanged.
- Physical lock inventory: six `packages.lock.json` files are present in this checkout, all unchanged from the pre-slice working tree. The requested “twelve physical lock files” condition is not supported by the actual repository inventory; this discrepancy remains reported rather than fabricated.
- Protected artifacts: PASS — 476 expected, 0 missing, 0 additional, 0 size mismatches and 0 SHA-256 mismatches.
- `main` remains `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801`; `modernization/net10` remains `ea8f0c07a002996579c928441bd0df556dfc4e87`.

No Core, dependency, workflow, schema, installer or production-data changes are in scope. Workspace selection is not persisted; layout editing and F1.8 remain out of scope.

## Rollback

Revert the F1.7a commit on `feature/application-modernization`. `main` and `modernization/net10` remain unchanged.
