# M11.6.2 — RecentProjectStore Isolation and Regression Coverage

## Status

**PASS for authorized implementation and hosted verification.**

- Branch: `modernization/net10`
- Starting commit: `12904e8aca05c25f70a198aeb339476a1c5a1d7a`
- Prior hosted Build 118: success; observed smoke total 2,741 assertions
- Current hosted Build 120: **success**; observed smoke total **2,756 assertions** (15 new assertions).

## Implementation

`RecentProjectStore` retains all public methods and the existing default ApplicationData location. It now delegates to narrowly scoped internal `LoadAt`, `RecordAt`, and `RemoveAt` methods accepting an explicit absolute JSON path; nested load, pruning and persistence operations use that path consistently. Test-only access is restricted with `InternalsVisibleTo("CEI.ReportGenerator.SmokeTests")`.

`RecentProjectStoreChecks` uses only disposable synthetic project folders and two independent recent-project files. It covers missing, empty, malformed and valid collections; pruning, ordering, duplicate replacement, case-insensitive duplicate elimination, retention boundaries, remove behavior, persistence failure, cross-store isolation and sentinel preservation. No real user-profile recent-project file is accessed.

## Native verification boundary

Local native execution remains blocked by the established `MSB4184` Windows SDK access restriction, so the new checks were not executed locally. Hosted Build 120 completed dependency audit, locked restore, strict Debug/Release builds, smoke execution and utility build with zero warnings/errors. No production project data, settings, dependencies, locks, workflows, templates or artifacts were changed.

## Preservation

The repository retains six normal and six RID dependency locks. The current release artifact baseline remains 476 expected files with zero missing, unexpected, size or SHA-256 mismatches from the latest comparison. Negative mutation controls remain unexecuted pending permitted native execution.

