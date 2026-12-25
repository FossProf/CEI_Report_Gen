# M11.5.2b.3 — Reusable Security Advisory Verification Fixture

## Result

**PARTIAL.** The reusable fixture and native protocol controls were implemented, but the six integrated cases could not complete in this managed Windows environment. The committed production audit script was not changed and the limitation is environmental.

- Branch: `modernization/net10`
- Starting commit: `a0f4437d15fc1d0e857925e6ef840ee40ba5dd8e`
- Prior hosted Build: run `51700042282`, conclusion `success`
- Authorized tracked files: the fixture script, its README, and this record only.

## Capability and fixture evidence

Loopback binding, dynamic-port selection, local JSON retrieval, owned-process shutdown, temporary checkout-local NuGet configuration, isolated package/http caches, and disposable cleanup were verified. The host's `HttpListener` is unavailable (`PlatformNotSupportedException`), so the retained fixture uses a loopback-only .NET `TcpListener` with an HTTP/1.1 response implementation. No firewall, registry, administrator privilege, user NuGet configuration, machine configuration, shared cache, or production data was touched.

The fixture serves the documented NuGet V3 service index, `VulnerabilityInfo/6.7.0` resource, vulnerability index/page, HTTP 500 retrieval failure, and incomplete resource variants. Direct retrieval verified the service index, vulnerability index, affected package `DocumentFormat.OpenXml.Framework`, range `[3.5.1, 3.5.2)`, and synthetic severity. The request log observed the expected index and page endpoints and `/shutdown`.

Invoke it with:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/DependencyAuditVerification/Invoke-DependencyAuditVerification.ps1 -Case all
```

## Native controls

Disposable SDK-style controls used the actual NuGet restore engine and valid lock files. A low advisory produced the expected nonblocking warning (`NU1901`) and a high advisory produced the expected blocking diagnostic (`NU1903`) with nonzero restore. Separate native lock controls still reject changed requirements (`NU1004`), changed lock content hashes (`NU1403`), and wrong/missing RID lock modes (`NU1004`). These controls did not alter committed locks or package versions.

## Integrated matrix

Each case was invoked through the retained script against a disposable clone. The fixture reached the synthetic service and vulnerability endpoints, then the integrated script failed before advisory evaluation while evaluating the Windows Desktop SDK:

`MSB4184: ToolLocationHelper.GetPlatformSDKDisplayName(Windows, 7.0) ... Access to the path 'C:\Users\AnthonyWintergerst\AppData\Local\Microsoft SDKs' is denied.`

Consequently, no case can honestly be marked as a completed integrated pass in this host. The expected native/integrated matrix is retained by the fixture as follows:

| Case | Expected native diagnostic | Integrated result in this host |
|---|---|---|
| low | NU1901, nonblocking | Blocked before evaluation by MSB4184 |
| moderate | NU1902, nonblocking | Blocked before evaluation by MSB4184 |
| high | NU1903, blocking | Blocked before evaluation by MSB4184 |
| critical | NU1904, blocking | Blocked before evaluation by MSB4184 |
| retrieval-failure | NU1900 or applicable blocking audit failure | Blocked before evaluation by MSB4184 |
| incomplete | NU1905 or applicable coverage failure | Blocked before evaluation by MSB4184 |

Because the RID operation is first, the required fail-fast ordering and subsequent normal-mode integrated operations remain unverified here. A permitted Windows environment with access to the Windows SDK lookup path is required to complete this matrix; no production workaround was introduced.

## Production and preservation checks

Before and after fixture work, the committed `scripts/Test-DependencySecurity.ps1` completed all eight legitimate operations with project coverage of 4/4 (SmokeTests), 3/3 (Importer App), and 2/2 (utility). `scripts/Restore-LockedDependencies.ps1 -Mode normal -Target all` also passed. All twelve committed lock files remained byte-identical.

The prospective release manifest remains unchanged: 476 expected, 476 actual, missing 0, unexpected 0, size mismatches 0, and hash mismatches 0. Existing release artifacts were not rebuilt or overwritten.

## Files and rollback

Added:

- `tools/DependencyAuditVerification/Invoke-DependencyAuditVerification.ps1`
- `tools/DependencyAuditVerification/README.md`
- `docs/Technical-Modernization-M11.5.2b.3-Verification.md`

Rollback is the normal reviewed commit revert of these three files only; no application, dependency, workflow, lock, or artifact rollback is required. The fixture remains development-only and is not wired into production or release workflows.

