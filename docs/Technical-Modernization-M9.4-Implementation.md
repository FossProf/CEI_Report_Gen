# M9.4 CI regression coverage reconciliation

## Baseline and scope

Started on clean `modernization/net10` at `878be63c99e21057797da70ea2f751b15fa9780d`. Reviewed M1 through M9.3 history, both workflows, the audit script, the solution and all six project files. The [M9.3 implementation](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093300375) and [accepted documentation push](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093727286) passed. Hosted CI audited both graphs for all six projects but compiled and smoke-tested only the five-project Release solution. Release passed 53 sections and 868 assertions with zero warnings and errors. Local acceptance also required Debug compilation and smoke testing and a Release build of the standalone UpdateTemplateTags project. Hosted builds lacked explicit compiler warning enforcement.

## Build workflow

Only `.github/workflows/build.yml` and this record changed. The single `build-and-test` job on `windows-latest` retains checkout, setup-dotnet, SDK and Desktop verification, one dependency audit and the normal solution restore. It then builds Debug, runs Debug smoke, builds Release, runs Release smoke and builds `tools/UpdateTemplateTags/UpdateTemplateTags.csproj` in Release. The utility remains outside the solution and is never run.

- The audit forces win-x64 first and normal last, including the utility and its Generator.Core reference. `dotnet restore CEI_Report_Gen.sln` follows without an additional utility restore. All builds use `--no-restore`.
- Each smoke command passes the explicit, uninterrupted `src/CEI.ReportGenerator.SmokeTests/bin/<configuration>/net10.0-windows/CEI.ReportGenerator.SmokeTests.dll` path to dotnet. Debug and Release use distinct literal paths, with no search, fallback or configuration inference. The executable's exit code determines success. Counts below are verification evidence only.
- No step overrides default success conditions. Audit, compiler or smoke failures prevent subsequent verification. No additional job, runner, action, caching, schedule, concurrency or permissions change was introduced.
- Compared the parsed PyYAML BaseLoader tree and normalized text against the starting commit. Replacing only the last two steps with the five expected steps produced exact matches. Names of the workflow and job, push and pull_request triggers, action SHAs and comments, `contents: read`, `persist-credentials: false`, SDK policy, audit invocation and restore are preserved.

## Compiler and NuGet policy

Each build adds `-p:TreatWarningsAsErrors=true`. [Microsoft's C# compiler guidance](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/errors-warnings#treatwarningsaserrors) distinguishes this property from MSBuild's broader `-warnaserror` switch. The property applies to the compilation invocation, including diagnostics from already enabled analyzers. No analyzer, warning category, suppression or project setting changed. [Disabling implicit restore](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-build) keeps the property off NuGet restore. The separate [NuGet audit policy](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) still promotes only NU1900, NU1903, NU1904 and NU1905.

**Isolated compiler test.** An unused variable in a temporary net10.0-windows project produced warning CS0219 and exit 0 by default. An initial incremental rerun reused existing output. After cleaning before each trial, the identical source produced error CS0219 and exit 1 under the workflow property. Removing the unused variable produced zero warnings and errors and exit 0 under enforcement. A local incremental build may skip compilation. Hosted jobs start from a fresh checkout without a build cache.

**Separate NuGet test.** Used a temporary project with OpenXML 3.5.1 and synthetic loopback advisories on its transitive Framework dependency. Native restore with the M9.3 audit flags, normal restore and both strict no-restore builds all reported NU1901 and NU1902 with exit 0. Native audit probes returned exit 1 for high (NU1903), critical (NU1904), failed data retrieval (NU1900 and NU1905) and unsupported source (NU1905). These simulated advisories test NuGet behavior separately from the compiler fixture. No repository sources or packages changed.

## Local verification and preservation

Ran SDK and desktop checks, the actual `scripts/Test-DependencySecurity.ps1` once, normal solution restore and all five verification commands in workflow order using the same `--no-restore -p:TreatWarningsAsErrors=true` arguments. SDK 10.0.405 and Windows Desktop 10.0.16 were present. Both win-x64 and normal direct and transitive audits reported 4/4, 3/3 and 2/2 across the overlapping project roots. No known vulnerabilities or audit errors were reported.

| Local command group | Warnings / errors | Smoke sections | Assertions |
| --- | --- | --- | --- |
| Debug solution and Debug DLL | 0 / 0 | 53/53 | 868/868 |
| Release solution and Release DLL | 0 / 0 | 53/53 | 868/868 |
| Release UpdateTemplateTags | 0 / 0 | Build only | No execution |

All six normal `project.assets.json` target trees matched the accepted snapshots before verification, immediately after audit and after compilation. The utility asset file's modification time remained unchanged from the audit through the final build. All six projects retain `net10.0-windows`. SDK 10.0.405 with `latestPatch`, OpenXML and Framework 3.5.1 and the existing Packaging, Drawing.Common and SystemEvents 10.0.16 resolutions are unchanged. The explicit Generator.Core Packaging reference remains.

Compared raw SHA-256 before and after verification. Both protected files were byte-identical.

| File | SHA-256 |
| --- | --- |
| `.github/workflows/release.yml` | `2FB98CCD152F5F8F178DEE942396B9B636A229AE94D993C0851E7BE3BCA6CB29` |
| `scripts/Test-DependencySecurity.ps1` | `EF8286893DA3BBC822296DEE5160DD7FF53589B3E50C32B2C862CF2CD01618DE` |

All 476 files in `artifacts/installer`, `artifacts/release` and `artifacts/publish/win-x64` matched by case-sensitive relative path, byte length and SHA-256. Removed temporary fixtures, snapshots and verification logs. No production project access, installation, deployment or Release Build dispatch occurred.

## Hosted implementation result

Push `ff02d37fa05fd3dc959eb9c4058847823d483f5c` triggered [Build 50095394474](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50095394474). [Job build-and-test 154452622812](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50095394474/job/154452622812) concluded **success**. GitHub reported only Contents and Metadata read permissions. Checkout used `persist-credentials: false`. The job selected 10.0.405 and listed Windows Desktop 10.0.16. Audit counts were 4/4, 3/3 and 2/2 for each graph. Logs confirmed all three strict commands with zero warnings and errors, distinct Debug and Release DLL paths and 53 sections and 868 successful assertions in each run.

| Step | Result | Seconds |
| --- | --- | ---: |
| Set up job | Success | 1 |
| Checkout | Success | 7 |
| Set up the pinned .NET 10 SDK | Success | 4 |
| Verify SDK and smoke test runtime | Success | 4 |
| Audit dependency security | Success | 23 |
| Restore | Success | 1 |
| Build solution (Debug) | Success | 14 |
| Run smoke tests (Debug) | Success | 7 |
| Build solution (Release) | Success | 8 |
| Run smoke tests (Release) | Success | 7 |
| Build UpdateTemplateTags (Release) | Success | 3 |
| Post Set up the pinned .NET 10 SDK | Success | 0 |
| Post Checkout | Success | 2 |
| Complete job | Success | 0 |

GitHub job timestamps span 16:00:25–16:01:49 UTC on 2026-12-17, **84 seconds** excluding queue time. Step timestamps have whole-second precision and omit gaps. The [M9.3 implementation job](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093300375/job/154445029032) took 69 seconds, an observed increase of 15 seconds (22%). The [M9.3 documentation job](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50093727286/job/154446527895) took 67 seconds, a 17-second difference. Added steps consumed 24 seconds combined. Other timing changes offset part of that cost, including Release compilation dropping from 14 to 8 seconds. Individual hosted runs vary. Only the push trigger was exercised.

## Rollback

On clean `modernization/net10`, run `git revert ff02d37fa05fd3dc959eb9c4058847823d483f5c`. Compare Build with `878be63`, push the revert to the same branch and verify Build. This removes the added Debug and utility checks and command-scoped warning enforcement while preserving M9.3 auditing and the Release solution checks. Leave main and the baseline tag unchanged.
