# M11.3.3a — Targeted Analyzer Enforcement Pilot

Assessment date: 2026-12-23  
Branch: `modernization/net10`  
Starting commit: `0b22d08445702ad70615387015672a3b796d3f15`

## Outcome

This was a disposable analyzer pilot. No production source, permanent
regression source, analyzer configuration, dependency, workflow, or template
was changed in the primary tree. The disposable checkout was removed after the
pilot.

The accepted M11.3.2a hosted Build was run `51502170627` and completed
successfully: [GitHub Actions run 51502170627](https://github.com/FossProf/CEI_Report_Gen/actions/runs/51502170627).
Its hosted steps all succeeded for SDK setup, dependency audit, restore, Debug
build/smoke, Release build/smoke, and UpdateTemplateTags Release build.

## Effective analyzer configuration

The repository has no `.editorconfig`, `.globalconfig`, `Directory.Build.targets`,
or other analyzer configuration. `src/Directory.Build.props` sets only
`Nullable=enable` and `ImplicitUsings=enable`; the utility imports those props.
Project files do not set `EnableNETAnalyzers`, `AnalysisLevel`, `AnalysisMode`,
`WarningLevel`, `TreatWarningsAsErrors`, `WarningsAsErrors`, or `NoWarn`.
Strict CI passes `-p:TreatWarningsAsErrors=true` command-scoped.

The SDK is `10.0.405` (MSBuild 18.9.25). The analyzer assemblies used by the
pilot were:

- `Microsoft.CodeAnalysis.NetAnalyzers.dll` version `10.4.526.57119`
- `Microsoft.CodeAnalysis.CSharp.NetAnalyzers.dll` version `10.4.526.57119`

Generated WPF files were not treated as authored source findings. No generated
code configuration was present or changed.

## Explicit CA2000/CA2213 pilot

The disposable checkout used a root `.editorconfig` containing only:

```ini
[*.cs]
dotnet_diagnostic.CA2000.severity = warning
dotnet_diagnostic.CA2213.severity = warning
```

All six projects were rebuilt with `-t:Rebuild`, Debug and Release,
`AnalysisMode=Recommended`, and analyzers enabled. Raw emitted CA2000 counts
included transitive project diagnostics; deduplicated source locations were
used for interpretation:

| Project | Debug raw CA2000 | Release raw CA2000 | CA2213 |
|---|---:|---:|---:|
| Generator App | 4 | 4 | 0 |
| Generator Core | 2 | 2 | 0 |
| Generator SmokeTests | 82 | 82 | 0 |
| Importer App | 2 | 2 | 0 |
| Importer Core | 2 | 2 | 0 |
| UpdateTemplateTags | 2 | 2 | 0 |

The repeated counts are the same source findings reported through project
references, not independent defects. CA2213 produced no production diagnostic.

## Production findings

### CA2000 at `src/CEI.ReportGenerator.Core/Services/TemplateValidator.cs:60`

The analyzer flags `WordprocessingDocument.Open(...)` before the existing
`using (document)` block. Source review confirms the document is disposed on
the successful open path and exceptions are handled before ownership transfer.
This is an analyzer/ownership-pattern false positive with a possible
maintainability improvement (a scoped `using` inside the try block), not a
confirmed leak. No change is recommended in this pilot.

### CA2000 at `src/CEI.ReportGenerator.App/App.xaml.cs:15`

The application creates one shared `HttpClient` and transfers it to the
location and temperature services for application lifetime. The warning is an
ownership-context false positive for an intentional long-lived client, not a
per-request leak. Do not dispose it from an individual consumer or add broad
`IDisposable` behavior to `App` without a separate lifetime design.

### Smoke-test CA2000 findings

The smoke project reports many test-fixture allocations (`HttpClient`, test
handlers/responses, `TemperatureAssistanceSession`, and `Process`). These are
test ownership/fixture maintainability findings and are not production defects.
They should not be used to justify blanket enforcement without test-specific
cleanup work.

Confirmed production defects: **0**.  
Production potential/maintainability findings: **2**, both ownership-context
cases above.  
CA2213 production defects: **0**.

## Independent controls

CA2000 negative fixture:

```csharp
using System.IO;
namespace Controls;
public static class LeakFixture
{
    public static void Leak()
    {
        var stream = new StreamWriter("fixture.txt");
        stream.WriteLine("leak");
    }
}
```

Under the pilot policy and `TreatWarningsAsErrors=true`, it emitted CA2000 at
the `new StreamWriter("fixture.txt")` expression and exited **1**.

CA2213 negative fixture:

```csharp
using System.IO;
namespace Controls;
public sealed class OwnerFixture : System.IDisposable
{
    private readonly StreamWriter _writer = new StreamWriter("fixture.txt");
    public void Dispose() { }
}
```

It emitted CA2213 at the `_writer` field and exited **1**. The diagnostic text
identified the field and required `Dispose`/`Close`.

Corrected positive controls used `using var` for CA2000 and `_writer.Dispose()`
inside `Dispose()` for CA2213. Both strict builds exited **0**, with zero
warnings/errors and no suppression.

## Configuration placement and enforcement recommendation

A repository-root `.editorconfig` gives all current C# projects and the utility
the clearest, source-visible scope. A source-scoped file would require a second
configuration for the utility; a global analyzer configuration would be less
discoverable and could unexpectedly cover future projects. If enforcement is
approved later, prefer a minimal root `.editorconfig` containing only CA2000 and
CA2213 after the production/test ownership findings are separately resolved or
explicitly accepted.

`TreatWarningsAsErrors=true` is sufficient to enforce these warnings in strict
CI, as demonstrated by both negative fixtures. It would also fail current
production/test builds because CA2000 findings are present. No permanent
enforcement is recommended yet. CA2213 is a reasonable targeted candidate once
its zero-production result is reconfirmed; CA2000 needs ownership cleanup or a
documented policy first. Do not enable CA1001, CA1305, CA1859, CA1861, CA1862,
CA1865, CA1716, CA1822, or CA2201 in this slice.

## Build-time observation

One nonincremental Generator Core Debug measurement in the disposable checkout
was 1,849 ms without the pilot `.editorconfig` and 3,175 ms with it. This is a
single machine-load-sensitive observation, not a performance claim; restore,
SDK startup, and WPF compilation were not part of the comparison.

## Baseline verification and preservation

- The unchanged primary tree retains 57 sections and 2,609 assertions; its
  Debug smoke rerun passed all 2,609 assertions.
- Normal restore and strict Debug solution build passed with zero warnings/errors.
- Standalone strict UpdateTemplateTags Release build passed; the utility was not
  executed.
- Dependency audit passed for all six projects in normal and `win-x64` graphs.
- A fresh release-artifact comparison found **476 files, 0 mismatches** by
  case-sensitive relative path, length, and SHA-256.
- The local Release solution remains blocked by the open SPINgen process locking
  Release output. It was not terminated and no stale Release smoke binary was
  used as current evidence. Hosted CI remains the Release verification source.

## Tracked files and rollback

Only this document is added:

`docs/Technical-Modernization-M11.3.3a-Analyzer-Enforcement-Pilot.md`

Rollback is removal/revert of this documentation commit. The disposable
`.editorconfig`, fixtures, and worktree were removed; no production rollback is
required.
