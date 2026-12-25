# Dependency audit verification fixture

This development-only fixture exercises NuGet’s native V3 `VulnerabilityInfo` protocol against the committed `scripts/Test-DependencySecurity.ps1`. It is not part of the application or release pipeline.

## Prerequisites

- Windows PowerShell (`powershell.exe`) or PowerShell 7 (`pwsh`), .NET SDK 10.0.405, and Git.
- Network access to `api.nuget.org` for legitimate package acquisition.
- No administrator rights, firewall changes, machine configuration, credentials or persistent service are required.

## Invocation

From the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/DependencyAuditVerification/Invoke-DependencyAuditVerification.ps1 -Case all

Use `pwsh` instead when PowerShell 7 is available.
```

Run one case with `-Case low`, `moderate`, `high`, `critical`, `retrieval-failure`, or `incomplete`.

## Isolation and lifecycle

Each case clones the repository into a disposable checkout, writes a temporary checkout-local `NuGet.Config`, starts a fixture-owned loopback `TcpListener` on an available port, and uses isolated `NUGET_PACKAGES` and `NUGET_HTTP_CACHE_PATH` directories. The server exposes only loopback V3 service-index and `VulnerabilityInfo` endpoints. It records requests, waits for readiness, has bounded shutdown behavior, and is terminated through its `/shutdown` endpoint. Temporary checkouts, caches, configuration and logs are removed in `finally` cleanup. Add `-KeepTemporary` only when troubleshooting a failed case.

The fixture never changes the user or machine NuGet configuration, permanent package sources, project files, dependency locks, package versions or shared package cache.

## Cases and expected behavior

The synthetic advisory targets the existing resolved transitive package `DocumentFormat.OpenXml.Framework` version 3.5.1 with range `[3.5.1, 3.5.2)`.

- `low`: severity 0, expected NU1901 and a successful complete integrated audit.
- `moderate`: severity 1, expected NU1902 and a successful complete integrated audit.
- `high`: severity 2, expected NU1903 and a blocking integrated audit.
- `critical`: severity 3, expected NU1904 and a blocking integrated audit.
- `retrieval-failure`: the vulnerability index returns HTTP 500, expected blocking audit-data failure.
- `incomplete`: the service index omits `VulnerabilityInfo`, expected unsupported/incomplete audit-source failure.

NuGet severity values and V3 response shapes follow the official [VulnerabilityInfo API](https://learn.microsoft.com/en-us/nuget/api/vulnerability-info), [service-index API](https://learn.microsoft.com/en-us/nuget/api/service-index), and [audit-source configuration](https://learn.microsoft.com/en-us/nuget/reference/nuget-config-file) documentation. The fixture uses no mocked diagnostic text; diagnostics must come from native NuGet restore.

## Known limitations and troubleshooting

Blocking cases fail fast because the integrated script audits win-x64 first. If a case cannot reach the synthetic endpoint, inspect the emitted request log before cleanup by running a single case under a debugger or temporarily preserving the fixture root locally. A separate direct normal-mode native restore may be used to supplement a blocking case; do not alter the production audit script to make a fixture pass.
