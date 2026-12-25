# Dependency audit verification fixture

This development-only fixture exercises NuGet's native V3 `VulnerabilityInfo` protocol against the committed `scripts/Test-DependencySecurity.ps1`. It is not part of the application or release pipeline.

## Prerequisites

- Windows PowerShell (`powershell.exe`) or PowerShell 7 (`pwsh`), .NET SDK 10.0.405, and Git.
- Network access to `api.nuget.org` for legitimate package acquisition.
- No administrator rights, firewall changes, machine configuration, credentials or persistent service.

## Invocation

From the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/DependencyAuditVerification/Invoke-DependencyAuditVerification.ps1 -Case all
```

Use `pwsh` instead when PowerShell 7 is available. Run one case with `-Case low`, `moderate`, `high`, `critical`, `retrieval-failure`, or `incomplete`. Run `-EvaluatorSelfTest` for harness-only evaluator controls.

The script emits structured per-case results and returns exit code 0 only when every requested case is `PASS`. `FAIL` means an observed assertion failed; `BLOCKED` means an unrelated environment, SDK, network, process, or timeout prevented security-policy evaluation. Either classification returns nonzero.

## Isolation and lifecycle

Each case clones the repository into a disposable checkout, verifies the clone revision, writes a checkout-local `NuGet.Config`, starts a fixture-owned loopback `TcpListener` on an available port, and uses isolated `NUGET_PACKAGES` and `NUGET_HTTP_CACHE_PATH` directories. It records phase-separated protocol requests, bounds readiness and audit execution, and shuts down through its `/shutdown` endpoint. Temporary checkouts, caches, configuration and logs are removed in `finally` cleanup. Add `-KeepTemporary` only when troubleshooting.

The fixture never changes user or machine NuGet configuration, permanent package sources, project files, dependency locks, package versions or shared package caches.

## Cases

The synthetic advisory targets `DocumentFormat.OpenXml.Framework` version 3.5.1 with range `[3.5.1, 3.5.2)`.

- `low`: severity 0, NU1901, nonblocking.
- `moderate`: severity 1, NU1902, nonblocking.
- `high`: severity 2, NU1903, blocking.
- `critical`: severity 3, NU1904, blocking.
- `retrieval-failure`: HTTP 500 vulnerability index, blocking audit-data failure.
- `incomplete`: missing VulnerabilityInfo resource, blocking coverage failure.

The fixture follows the official [VulnerabilityInfo API](https://learn.microsoft.com/en-us/nuget/api/vulnerability-info), [service-index API](https://learn.microsoft.com/en-us/nuget/api/service-index), and [audit-source configuration](https://learn.microsoft.com/en-us/nuget/reference/nuget-config-file) documentation. Diagnostics must come from native NuGet restore; mocked diagnostic strings are not accepted.

## Hosted verification

Manually dispatch **Dependency Audit Verification** from `modernization/net10`. The workflow is `workflow_dispatch` only, uses the accepted pinned Windows runner/actions and SDK setup, has a bounded job timeout, fails on `FAIL` or `BLOCKED`, and retains sanitized JSON evidence with `if: always()`.

## Limitations

Blocking cases fail fast because the production script audits win-x64 first; direct normal-mode native controls supplement those cases. If the host cannot access the Windows SDK lookup path, the result is `BLOCKED`, not a passing security-policy rejection. Preserve diagnostics for review with `-KeepTemporary`; normal runs clean temporary data.
