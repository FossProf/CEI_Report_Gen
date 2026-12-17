# M9.1 GitHub Actions version modernization

## Scope and starting point

Started on clean `modernization/net10` at `489267ac1bdbcb70cc86eafc5df82a399f1a2248`. The [M8 documentation push](https://github.com/FossProf/CEI_Report_Gen/actions/runs/49974748022) succeeded. Job `build-and-test` (154041321837) selected SDK 10.0.405 with Windows Desktop 10.0.16, compiled Release with zero warnings and errors, and passed 53 sections and 868 assertions. Runner 2.338.2 warned that checkout and setup-dotnet v4 used [deprecated Node 20](https://github.blog/changelog/2025-09-19-deprecation-of-node-20-on-github-actions-runners/) and forced them onto Node 24.

## Official release pins

Checked the official latest releases on 2026-12-17. All three were published stable releases. Dates are UTC. For each repository, compared the GitHub Git references API response for `tags/<version>` with `git ls-remote` for both `refs/tags/<version>` and its `^{}` form. All three tags pointed directly to commits. No annotated tag needed peeling. Reviewed `action.yml` at each selected commit.

| Action | Previous | Release | Published | Commit |
| --- | --- | --- | --- | --- |
| actions/checkout | v4 | [v7.0.1](https://github.com/actions/checkout/releases/tag/v7.0.1) | 2026-07-20 | [`3d3c42e5aac5ba805825da76410c181273ba90b1`](https://github.com/actions/checkout/blob/3d3c42e5aac5ba805825da76410c181273ba90b1/action.yml) |
| actions/setup-dotnet | v4 | [v6.1.0](https://github.com/actions/setup-dotnet/releases/tag/v6.1.0) | 2026-11-03 | [`0f4a354dd5547a28c70b7853dbd95d5b67886e73`](https://github.com/actions/setup-dotnet/blob/0f4a354dd5547a28c70b7853dbd95d5b67886e73/action.yml) |
| actions/upload-artifact | v4 | [v7.0.2](https://github.com/actions/upload-artifact/releases/tag/v7.0.2) | 2026-10-07 | [`cf430e030ddbb5b0abf93d22962f4752f3646cd9`](https://github.com/actions/upload-artifact/blob/cf430e030ddbb5b0abf93d22962f4752f3646cd9/action.yml) |

The repository security advisory lists and GitHub global advisory queries for each action in the Actions ecosystem returned no published matches at review time. These checks cover known disclosures only. Pins do not follow security fixes automatically. Review releases and advisories again for updates, verify the tag target, update the SHA and version comment together in every occurrence, and rerun compatibility checks.

## Workflow compatibility

All three actions now declare `node24` and use ES modules. The Node 24 runner minimum is [2.327.1](https://github.com/actions/runner/releases/tag/v2.327.1). The hosted `windows-latest` runner exceeds this requirement. JavaScript action execution is independent of the application SDK. No workflow consumes action outputs. Comparing v4 and pinned metadata showed no removed outputs or changes to defaults on existing inputs.

- [Checkout](https://github.com/actions/checkout/blob/v7.0.1/README.md) still uses default token authentication, shallow checkout and post-job cleanup. Since v6 persisted credentials live in a separate runner temporary file. Docker container actions using those credentials need runner 2.329.0 or newer. Neither job uses containers. The v7 unsafe checkout protections for `pull_request_target` and `workflow_run` do not apply to these triggers.
- [Setup .NET](https://github.com/actions/setup-dotnet/blob/v6.1.0/README.md) accepts the existing `global-json-file: global.json`. The LTS runtime pre-pass remains enabled and the optional `check-latest` input retains the prior default of checking for updates absent an environment override. No channel, architecture, workload or cache override was added. The CLI selects a stable 10.0.4xx SDK under the unchanged 10.0.405 `latestPatch` policy. Both jobs still check SDK selection and Windows Desktop 10.0.x before proceeding.
- [Upload artifact](https://github.com/actions/upload-artifact/blob/v7.0.2/README.md) retains the [Node 24 requirement](https://github.com/actions/upload-artifact/releases/tag/v6.0.0) and supports GitHub.com Windows runners. The new `archive` input defaults to true. Single-file unarchived mode is unused. The named ZIP `SPINgen_release_artifacts` still combines `artifacts/publish/win-x64`, `artifacts/installer/*.msi` and `artifacts/release` under their common `artifacts` root. Repository retention applies. Compression level 6, hidden-file exclusion, warning on no matches and no overwrite remain the defaults. This job uses one immutable upload per run.

Parsed the starting and edited YAML with PyYAML 6.0.4 BaseLoader to retain `on` as a key. Confirmed all supplied inputs exist in the pinned metadata. Parsed trees matched after replacing just the expected `uses` values. A separate line-ending-normalized text comparison matched exactly after substituting each SHA and version comment.

- `.github/workflows/build.yml` changed checkout and setup-dotnet only. Build still runs `build-and-test` on push and pull request with the same verification, restore, Release compilation and smoke commands.
- `.github/workflows/release.yml` changed the same two references and upload-artifact. Release Build remains manual (`workflow_dispatch`) with `release-build` calling `./scripts/build-release.ps1` before upload. Step order and runner selection are unchanged. No jobs, permissions, gates, caching or concurrency settings were added.
- `docs/Technical-Modernization-M9.1-Implementation.md` records the checks.

## Local verification

Used SDK 10.0.405 and Windows Desktop 10.0.16. Ran the following commands with `$target` set to each of `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj` for restore and audit. Ran the solution commands for both Debug and Release.

```powershell
dotnet restore $target --force --no-cache
dotnet package list --project $target --no-restore --include-transitive --vulnerable
dotnet build CEI_Report_Gen.sln --configuration $config --no-restore --no-incremental
dotnet "src/CEI.ReportGenerator.SmokeTests/bin/$config/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll"
dotnet build tools/UpdateTemplateTags/UpdateTemplateTags.csproj --configuration Release --no-restore --no-incremental
```

| Build | Warnings | Errors | Smoke sections | Assertions |
| --- | ---: | ---: | ---: | ---: |
| Debug solution | 0 | 0 | 53/53 | 868/868 |
| Release solution | 0 | 0 | 53/53 | 868/868 |
| Release UpdateTemplateTags | 0 | 0 | Utility not executed | — |

Both fresh normal restores succeeded. Transitive scans reported no known vulnerable packages across the five solution projects and standalone utility. All six still target `net10.0-windows`. The restored package lists and all six `project.assets.json` target trees matched the retained normal-restore snapshots used for M8. OpenXML and its Framework remain at 3.5.1 throughout. The four non-WPF graphs still resolve Packaging, Drawing.Common and Win32.SystemEvents 10.0.16. Generator.Core retains its explicit System.IO.Packaging 10.0.16 reference.

Compared inventories before and after local verification under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` including hidden files. All 476 files matched by case-sensitive relative path, byte length and SHA-256. No additions, removals or content changes.

## Hosted verification and limits

Implementation `7eb0558518166d4c62109a3c2afa2ffdc3ab3310` triggered [Build 50081757012](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50081757012) on push. [Job build-and-test (154404118055)](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50081757012/job/154404118055) concluded **success**. All steps passed, including cleanup. Runner 2.338.2 on `windows-2025-vs2026` downloaded checkout and setup-dotnet at the exact SHAs above. Checkout succeeded. Setup reused the installed SDK 10.0.405 and runtime 10.0.16. Verification selected 10.0.405 and listed Microsoft.WindowsDesktop.App 10.0.16. Restore succeeded, Release compiled with zero warnings and errors, and the Release smoke DLL passed 53 sections and 868 assertions. The M8 Node 20 warning did not recur.

Release Build was not dispatched. Its checks were limited to the YAML and text comparisons, verified pins and upstream compatibility review. End-to-end release pipeline execution and upload-artifact execution remain unverified until release acceptance. No installation, deployment or production project access was performed.

## Rollback

On a clean `modernization/net10`, run `git revert 7eb0558518166d4c62109a3c2afa2ffdc3ab3310` to restore the previous workflow references while retaining this record. Check both workflow files against the starting commit, push the revert to the same branch and verify its Build run. This restores floating v4 references and their deprecated runtime declarations. Leave main and the baseline tag untouched.
