# SPINgen M1 — System.IO.Packaging security fix

13 December 2026 · `modernization/net10` · Base `5edb3864a44300b79fa80dc5b01af058958899a9`

## Change and scope

[M0 §12](Technical-Modernization-M0-Audit.md#12-recommended-m1-scope) proposed a direct minimum version for the Open XML packaging dependency. Added one `PackageReference` for `System.IO.Packaging` version `8.0.1` in `src/CEI.ReportGenerator.Core/CEI.ReportGenerator.Core.csproj`. The reference flows to consumers through Generator Core. No private asset restriction or central package policy was introduced.

The previous chain was `DocumentFormat.OpenXml 3.0.2 → DocumentFormat.OpenXml.Framework 3.0.2 → System.IO.Packaging 8.0.0`. Microsoft identifies 8.0.1 as the patched 8.x version for both high-severity denial-of-service advisories, [CVE-2024-43483](https://github.com/advisories/GHSA-qj66-m88j-hmgj) and [CVE-2024-43484](https://github.com/advisories/GHSA-f32c-w444-8ppv). Checked those advisories and the [NuGet listing](https://www.nuget.org/packages/System.IO.Packaging/8.0.1) during M1.

## Restore and advisory evidence

On Windows x64 using SDK 10.0.405, ran the following from the repository root before and after the edit. Each scan used the corresponding fresh assets. Compared package IDs and versions in all six `obj/project.assets.json` files for both restore modes.

```powershell
$solution = 'CEI_Report_Gen.sln'
$tool = 'tools/UpdateTemplateTags/UpdateTemplateTags.csproj'
foreach ($target in $solution, $tool) {
    dotnet restore $target --force --no-cache
}
foreach ($target in $solution, $tool) {
    dotnet package list --project $target --no-restore --include-transitive --vulnerable
}
foreach ($target in $solution, $tool) {
    dotnet restore $target --runtime win-x64 --force --no-cache
}
foreach ($target in $solution, $tool) {
    dotnet package list --project $target --no-restore --include-transitive --vulnerable
}
```

| Projects | Before, normal and win-x64 | After, normal and win-x64 |
| --- | --- | --- |
| Generator Core, App and SmokeTests | 8.0.0, both advisories | 8.0.1, no known vulnerabilities reported |
| Importer Core and App | 8.0.0, both advisories | 8.0.1, no known vulnerabilities reported |
| UpdateTemplateTags outside the solution | 8.0.0, both advisories | 8.0.1, no known vulnerabilities reported |

The sole resolved package change was Packaging. Open XML and its Framework remained at 3.0.2, Drawing.Common at 8.0.8 and Microsoft.Win32.SystemEvents at 8.0.0. No downgrades or restore warnings appeared. These results apply to the scanned NuGet graphs and advisory sources at verification time.

## Build and regression checks

```powershell
foreach ($config in 'Debug','Release') {
    dotnet build $solution --configuration $config --no-restore --no-incremental
    dotnet "src/CEI.ReportGenerator.SmokeTests/bin/$config/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll"
}
dotnet build $tool --configuration Release --no-restore --no-incremental
```

| Check | Result |
| --- | --- |
| Debug and Release solution builds after win-x64 restore | Both passed, each with zero warnings and zero errors |
| Unmodified smoke harness, Debug and Release | Both passed, 51 sections and 786 success lines each |
| UpdateTemplateTags Release build | Passed, zero warnings and zero errors. Built only, never run against a template. |

A temporary diagnostic copy of the smoke harness referenced the working projects and ran in Release before and after the change. It logged the normalized XPath and description from the existing ValidateDocument helper, SHA-256 of each uncompressed DOCX part keyed by photo count and path, the loaded Packaging assembly location and the historical import source hash. No instrumentation was committed. The existing smoke harness used disposable projects.

- All **233 diagnostic records** agreed. The template retained six existing validation identities. The five generated reports with zero through four photos retained the same 30 validation records in aggregate. No new validation error appeared.
- **195 of 195 DOCX parts** matched by path and SHA-256 across the five reports. This comparison excludes ZIP container timestamps.
- Historical parsing, review, import, collision handling and archive preservation checks passed. The imported fixture's source SHA-256 was `a0aa2208d7dac9d0dbcf2b49dd07ddb5689b36b5d8674f7b4626512202f7e8bb` in both runs and matched the template used to seed it.
- Both standard smoke runs matched the fresh pre-change success sequence, including project loading, settings, search, signatures and finalization. A0 recorded 785 success lines. M1 measured 786 on both sides of the change. These counts represent console messages, not distinct test cases.

## Isolated publish and artifact preservation

Used a fresh directory under the system temporary folder, separate from the repository and existing release outputs. Equivalent PowerShell invocation after the win-x64 restore follows.

```powershell
$out = Join-Path ([IO.Path]::GetTempPath()) ("SPINgen-M1-" + [guid]::NewGuid())
dotnet publish src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj --configuration Release --runtime win-x64 --self-contained true --output $out --no-restore
```

The publish succeeded. The bundled template matched the repository template by SHA-256. The executable retained 0.4.0-alpha and the pre-commit revision. It is a test output only.

- NuGet resolved 8.0.1 throughout. The standalone utility's Packaging DLL matched the restored 8.0.1 net8.0 asset byte for byte by SHA-256. Its embedded product version reads 8.0.10.
- Both diagnostic runs loaded Packaging from Microsoft.WindowsDesktop.App 8.0.34. The isolated self-contained output contained one Packaging DLL, product version 8.0.34, supplied by the Windows Desktop runtime pack. The graph fix leaves that runtime selection unchanged.
- All 476 existing [M0.2 release files](Technical-Modernization-M0.2-Recovery-Checkpoint.md) under the installer, release and win-x64 publish directories matched their pre-work relative paths, sizes and SHA-256 hashes. No release script ran. The product owner deferred independent artifact and production data backups until release preparation.

## Acceptance and rollback

**PASS for M1 technical review.** The change addresses the two reported package advisories. The .NET 8 lifecycle risk remains. No framework, UI, application logic, template, installer, workflow or SDK selection changes were made. Interactive UI and installed application testing were outside scope. No deployment or M2 work occurred.

If review identifies a regression, revert the M1 commit on the modernization branch and repeat the graph and behavior checks. That restores the affected package resolution, so reopen the security finding and hold release until a replacement is verified.
