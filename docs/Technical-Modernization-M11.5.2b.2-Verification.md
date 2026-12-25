# SPINgen — M11.5.2b.2 Verification

## Result

**Status: PARTIAL.** Native NuGet enforcement, current audit/build evidence, historical MSI/ZIP evidence recovery, ZIP reference comparison and durable artifact preservation all passed. The required synthetic advisory-severity matrix could not be rerun because the original M9.3 disposable loopback fixture was not present and was not safely reconstructed in this environment; this remains an explicit blocker rather than an assumed pass.

## Baseline and hosted evidence

- Branch: `modernization/net10`
- Starting commit: `04192ef0898292983ca9cd321f237b57972e46b6`
- Prior hosted Build: [run 51691617867](https://github.com/FossProf/CEI_Report_Gen/actions/runs/51691617867), success
- Hosted steps all succeeded: SDK/runtime verification, dependency audit, locked restore, Debug build/smoke, Release build/smoke and standalone utility build.
- Accepted baseline: six `net10.0-windows` projects, SDK 10.0.405, CPM, CA2213 enforcement, twelve committed locks, 57 regression sections and 2,609 assertions.

## Native enforcement discrepancy diagnosis

Environment evidence:

- SDK: .NET 10.0.405
- MSBuild: 18.9.25+13555f31
- Runtime: 10.0.16; RID `win-x64`
- Effective project target: `net10.0-windows`
- Effective ordinary properties are empty unless explicitly supplied; the tested commands supplied `RestorePackagesWithLockFile=true`, `RestoreLockedMode=true`, `RestoreNoCache=true`, and an explicit `NuGetLockFilePath`. No `RestoreForceEvaluate` was used.
- Isolated caches were used for the disposable controls.

The earlier inconclusive SPINgen attempts were diagnosed as test-fixture/path-context problems, not successful validation. A minimal SDK-style reproduction was then established first and succeeded:

- Changing a package requirement without regenerating the lock: NU1004, exit 1.
- Changing one character of a valid Base64 content hash at the original length: NU1403, exit 1; the lock was unchanged.

The same direct native controls were then run in an isolated SPINgen clone:

| Control | Native result | Lock rewritten |
|---|---|---|
| `src/Directory.Packages.props` OpenXML 3.5.1 → 3.5.0 | NU1004, exit 1 | No |
| Valid Base64 content-hash mutation | NU1403, exit 1 | No |
| Normal lock with `-r win-x64` | NU1004, exit 1 | No |
| RID lock without RID | NU1004, exit 1 | No |

## Integrated audit and security matrix

The actual current `scripts/Test-DependencySecurity.ps1` passed all eight normal/RID operations with coverage 4/4, 3/3 and 2/2, zero skipped projects and no lock mutations. Final normal locked restore (`Restore-LockedDependencies.ps1 -Mode normal -Target all`) also passed.

The accepted M9.3 methodology was reviewed. Its original disposable loopback advisory service, test sources and fixture records were not present in the repository or known verification locations. No permanent NuGet configuration or package was changed, and no synthetic advisory strings were substituted. Consequently, low, moderate, high, critical, retrieval-failure and incomplete-source cases were **not** claimed as newly executed through the current integrated script. The remaining required environment is the M9.3-style disposable NuGet V3 service exposing VulnerabilityInfo for an existing resolved package, with isolated cache and temporary configuration.

## Current regression evidence

The hosted Build for the unchanged implementation commit provides current successful evidence for:

- Strict Debug and Release solution builds with zero warnings/errors.
- Debug and Release smoke execution with the accepted 2,609-assertion baseline.
- Standalone UpdateTemplateTags Release build with zero warnings/errors.
- Locked dependency audit and restore.

The local current audit and final normal restore were rerun in this slice; no package or lock changes occurred.

## Historical artifact recovery

Recorded historical artifacts were present and matched exactly:

| Artifact | Expected length | Actual length | Expected SHA-256 | Result |
|---|---:|---:|---|---|
| `artifacts/installer/SPINgen_0.4.0-alpha_x64.msi` | 60,875,308 | 60,875,308 | `88b75ae6e071dbc4f494996b52b6b8908df1c5ac6560304e3ba90efa83800e83` | PASS |
| `artifacts/release/SPINgen_0.4.0-alpha_win-x64.zip` | 71,986,963 | 71,986,963 | `cd10edc122ba3b727ce78bae3d94be483fa34485c3d5b1b2aaa28e8ae1b01146` | PASS |

The ZIP was inspected without extraction or execution. Its 470 file entries matched the current 470-file publish directory by case-sensitive relative path, uncompressed length and SHA-256. It does not cover the installer, symbols and release metadata files, so it is not evidence for all 476 files. The original complete historical 476-file manifest was not recovered.

## Durable prospective artifact baseline

Created [Release-Artifact-Preservation-Baseline.json](verification/Release-Artifact-Preservation-Baseline.json).

- Scope: `artifacts/installer/**`, `artifacts/release/**`, `artifacts/publish/win-x64/**`
- Snapshot: 476 files, 308,668,092 total bytes
- Paths are repository-relative and sorted deterministically.
- Snapshot commit: `04192ef0898292983ca9cd321f237b57972e46b6`
- The file is prospective evidence, not a recovered historical manifest.

Postflight after all verification operations: expected 476, actual 476, missing 0, unexpected 0, size/hash mismatches 0. All twelve committed package locks remained byte-identical to the starting commit.

## Exact tracked files

- `docs/Technical-Modernization-M11.5.2b.2-Verification.md`
- `docs/verification/Release-Artifact-Preservation-Baseline.json`

No production scripts, source, projects, package versions, locks, workflows, publish profiles, installer files or templates were modified.

## Limitations and next action

Historical importer UAT remains outstanding. Full release packaging and installer generation were not executed, and the running SPINgen application was not terminated. The only material acceptance gap is the missing reproducible synthetic advisory fixture/matrix. Technical review should decide whether to provide an isolated Windows/NuGet fixture environment for that matrix; M11.5.3 must not begin until then.
