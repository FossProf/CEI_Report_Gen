# M9.2 Workflow security hardening

## Baseline and scope

Started on clean `modernization/net10` at `70d2c8e4361a05740c9da6635c37d8201ff19a48`. Reviewed M1 through M9.1 history, project declarations, regression results and both workflows. Both M9.1 hosted runs succeeded ([implementation](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50081757012), [documentation](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50082060743)). Each passed 53 sections and 868 assertions with no compiler warnings or errors. Both reported Contents, Metadata and Packages read access. Neither workflow needed package access, and both inherited checkout's default credential persistence.

In `.github/workflows/build.yml` and `.github/workflows/release.yml`, added only workflow-level `permissions` with `contents: read` and checkout input `persist-credentials: false`. No job overrides or settings changes. Compared both files against the starting commit using PyYAML 6.0.4 BaseLoader and an independent line-ending-normalized text comparison. Both matched exactly after inserting the two controls. All five pins and comments match [M9.1](Technical-Modernization-M9.1-Implementation.md), including checkout v7.0.1 and setup-dotnet v6.1.0 in both jobs and upload-artifact v7.0.2 in Release Build. Names, triggers, runners, jobs, step order, commands, SDK settings, artifact name and paths are unchanged.

## Permission assessment

[GitHub workflow syntax](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions) sets other configurable token permissions to `none` when explicit permissions are supplied. Basic metadata read access remains implicit. Neither job requires writable repository scopes, package access, release publication, OIDC, API writes through the repository token, or extra secrets.

- **Checkout and cleanup.** [Pinned checkout documentation](https://github.com/actions/checkout/blob/v7.0.1/README.md#recommended-permissions) recommends contents read. Checkout uses the job token for the initial fetch. Disabling persistence removes Git authentication after checkout instead of retaining it for later commands via the runner temporary file. No later fetch, push, tag, submodule update or replacement credential is needed. Cleanup operates locally. This control does not prevent actions from accessing their own job token.
- **Build and restore.** [Setup .NET](https://github.com/actions/setup-dotnet/blob/v6.1.0/README.md) uses `global.json` without authenticated feed or cache settings. Public NuGet dependencies, local compilation and smoke execution need no private feed credentials. The standalone utility references Generator.Core and is outside the hosted jobs. No explicit secret logging, shell interpolation of event expressions, mutable action refs or direct executable download commands were found. SDK and package acquisition still rely on upstream distribution and runner integrity. Action pins alone do not verify every downloaded payload.
- **Release metadata.** `scripts/build-release.ps1` sources `ReleaseCommon.ps1`. Its only Git calls are local `rev-parse HEAD`, `rev-parse --short HEAD` and `status --porcelain`. With Git transports limited to file and prompts disabled, the helpers returned clean status, `45902b2` and its full SHA, and project version `0.4.0-alpha`. The local Release assembly generated during baseline testing carried `0.4.0-alpha+70d2c8e4361a05740c9da6635c37d8201ff19a48`. Both manifest writers consume local commit and version fields.
- **Packaging.** The win-x64 restore, build, smoke DLL, self-contained publish, version checks, ZIP, hashes and JSON writes require only workspace access and public package retrieval. `build-installer.ps1` validates the published files, stages inputs, generates WiX source and builds the installer project using WiX SDK and UI extension 5.0.2. Cleanup and generated files affect the runner workspace. The workflow never invokes `publish-release.ps1` or publishes a GitHub Release.
- **Artifact upload.** Reviewed the [pinned upload implementation](https://github.com/actions/upload-artifact/blob/cf430e030ddbb5b0abf93d22962f4752f3646cd9/dist/upload/index.js) and [toolkit client](https://github.com/actions/toolkit/blob/main/packages/artifact/src/internal/shared/artifact-twirp-client.ts). The current-run artifact client authenticates creation and finalization at the results service with `ACTIONS_RUNTIME_TOKEN` and uses a signed upload URL. The bundle's `GITHUB_TOKEN` references describe generic Octokit helpers. This upload needs neither `actions: write` nor `contents: write`. Keep the existing upload paths free of secrets.

Push and ordinary `pull_request` builds use the same restricted job. PR code can still execute during build and tests. No privileged `pull_request_target` or `workflow_run` trigger is present. Manual `workflow_dispatch` uses the same minimum permissions for checkout followed by local packaging and run-scoped upload. Only push was exercised.

## Local verification

Ran normal `dotnet restore <target> --force --no-cache` and `dotnet package list --project <target> --no-restore --include-transitive --vulnerable` for `CEI_Report_Gen.sln` and `tools/UpdateTemplateTags/UpdateTemplateTags.csproj`. Both restores succeeded. All six scans reported no known vulnerable packages. Used `dotnet build` with `--no-restore --no-incremental` and the indicated configuration. Ran the matching `net10.0-windows` smoke DLL with `dotnet`.

| Target | Warnings / errors | Sections | Assertions |
| --- | --- | --- | --- |
| Debug solution | 0 / 0 | 53/53 | 868/868 |
| Release solution | 0 / 0 | 53/53 | 868/868 |
| Release UpdateTemplateTags | 0 / 0 | Build only | Utility never executed |

Local verification ran while the workflow review was underway. SDK 10.0.405 and `latestPatch` are unchanged. All six projects retain `net10.0-windows`. Each restored `project.assets.json` target tree matched its M9.1 snapshot. OpenXML and Framework remain 3.5.1, with Packaging, Drawing.Common and SystemEvents 10.0.16 in the four graphs that resolve them. Generator.Core retains its explicit Packaging reference.

The initial inventory matched M9.1. Rechecked all 476 files under `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` after local checks. Every case-sensitive relative path, byte length and SHA-256 matched. No production projects were accessed and neither application was installed or deployed.

## Hosted verification

Commit `45902b25f64a9563ad25508d58bbc55e33181eac` triggered [Build 50090080880](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50090080880). [Job build-and-test 154433601051](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50090080880/job/154433601051) concluded **success**.

The `GITHUB_TOKEN Permissions` group listed only `Contents: read` and `Metadata: read`. Packages read disappeared. The runner reported cache mode separately outside that group. No caching step was added. Checkout logged `persist-credentials: false`, succeeded and removed authentication and the temporary credentials configuration before SDK setup. Setup reused the installed SDK and runtime. Verification selected 10.0.405 and found Windows Desktop 10.0.16. Restore succeeded. Release compiled with zero warnings and errors and passed all 53 smoke sections and 868 assertions. Both action post-steps and job completion succeeded.

PR behavior and manual release compatibility are based on documentation and inspection. Release Build was not dispatched. End-to-end packaging and artifact upload remain deferred to release acceptance.

## Rollback

On clean `modernization/net10`, revert only the workflow commit with `git revert 45902b25f64a9563ad25508d58bbc55e33181eac`. Compare both files with `70d2c8e`, push the revert to the same branch and verify Build. This restores inherited token permissions and default checkout credential persistence. Leave main and the baseline tag unchanged.
