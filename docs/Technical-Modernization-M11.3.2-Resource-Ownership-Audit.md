# M11.3.2 — Disposable Resource Ownership Audit

Assessment date: 2026-12-23  
Branch: `modernization/net10`  
Starting commit: `c827f7f141d9e36652bec72225a947d4c44d2236`

## Scope and accepted baseline

This was an assessment-only slice. No production source, permanent regression
source, dependency, project, workflow, template, or configuration file was
changed. The accepted M11.3.1d.2 baseline is 57 permanent regression sections
and 2,609 assertions.

The preceding hosted Build, run `51482183037`, completed successfully. Its job
steps independently report success for dependency audit, restore, Debug build
and smoke, Release build and smoke, and standalone UpdateTemplateTags Release
build. Downloading hosted step logs was not available with the repository token,
so hosted assertion totals were not independently extracted from log text.

## Verification reconciliation

The M11.3.1d.2 count is internally consistent. Starting from 2,444 assertions,
seven obsolete unsupported-format assertions were removed. The reported 172
additions include seven replacement success assertions plus 165 new controls,
so `2,444 - 7 + 172 = 2,609`. There was no unaccounted seven-assertion loss.

The negative-control execution evidence came from the issued-report helper. It
generated the helper's `generated.docx` fixture (not a valid date-bearing
filename), removed only `yyyy/MM/dd` from the exact-format list, and failed
under `en-US` with `A-rejected`, no parsed date, and process exit 1. Because the
filename was `generated.docx`, filename fallback could not conceal the defect.
The earlier description suggesting a valid date-bearing filename was
inaccurate; no such failing fixture was used in that run.

## Analyzer assessment

Temporary command-scoped Recommended-mode analysis produced these deduplicated
diagnostics:

| Rule | Count | Locations / interpretation |
|---|---:|---|
| CA1305 | 27 | Existing culture-sensitive formatting sites; no changes made. |
| CA1001 | 2 | `ReportEditorWindow.xaml.cs:17` and `CEI.ReportImporter.App/MainWindow.xaml.cs:14`. |
| CA2000 | 0 | No undisposed ownership diagnostic. |
| CA2213 | 0 | No disposable-field disposal diagnostic. |

The two CA1001 findings are analyzed below. No analyzer rule was enabled,
suppressed, or remediated.

## Ownership findings

### Report editor temperature session — ANALYZER FALSE POSITIVE

`ReportEditorWindow` constructs `_temperatureSession` in its constructor
(`src/CEI.ReportGenerator.App/Views/ReportEditorWindow.xaml.cs:17, 34-49`),
subscribes to `PropertyChanged`, and disposes it from the WPF `Closed` event
(`:75`). `TemperatureAssistanceSession.Dispose()` cancels and disposes its
current lookup CTS (`ViewModels/TemperatureAssistanceSession.cs:145-148`), and
each refresh cancels/disposes the previous CTS before replacement (`:170,
:243-248`). Window construction failure before the `Closed` event is a narrow
potential edge case, but no leak was reproduced and normal/exceptional lookup
paths are guarded. The Closed-event ownership is sufficient for the normal WPF
window lifetime; adding `IDisposable` to the window would be inappropriate.

### Historical importer cancellation source — POTENTIAL DEFECT, not confirmed

`MainWindow` creates `_importCancellationSource` only after the selected-item
validation (`MainWindow.xaml.cs:334`), passes its token to the awaited
`Task.Run` import (`:337-338`), and disposes/clears it in `finally` (`:359-360`).
The import engine checks cancellation between selected items and returns after
the awaited operation. The `_isImporting` guard prevents overlapping import
operations and the button itself prevents overlapping scans in normal UI use.

There is no `Closing`/`Closed` handler that cancels an active import. Closing the
window during a scan/import could therefore leave background work running until
the operation naturally completes; the CTS is still disposed by the async
handler's `finally`, so this is not evidence of a permanent CTS leak. It is a
lifecycle/cancellation UX risk and should be addressed only with a narrowly
scoped close/cancel design after interactive review. No correction was made.

### Other targeted ownership patterns

- `HistoricalDocumentParser` owns each `WordprocessingDocument` with `using`;
  parser exceptions release the package and file handle.
- `TemplateFiller`, `ReportGenerator`, `ProjectStore`, and `TemplateValidator`
  use scoped OpenXML documents and streams. No CA2000/CA2213 finding or file
  deletion failure was observed.
- `ImageNormalizer` disposes `Bitmap` and `MemoryStream` with `using`.
- `PhotoItem` creates an `OnLoad` `BitmapImage` from a `MemoryStream` without an
  explicit stream disposal. This is a LOW maintainability finding: `OnLoad`
  copies the bytes and no leak or locked-file reproduction was observed, but a
  future narrow cleanup could scope that stream.
- `App` creates one shared `HttpClient` for the application lifetime and shares
  it with location/temperature services. This is intentional long-lived
  ownership, not an accidental per-request client leak.
- Smoke tests create disposable `HttpClient`, handlers, CTS instances, DOCX
  packages, and synthetic files in scoped test code.
- No timers or file watchers were found in the targeted production inventory.

Confirmed resource defects: **0**.  
Potential lifecycle/maintainability findings: **2** (importer close-time
cancellation; PhotoItem stream scoping).  
Analyzer false positives: **1** (ReportEditorWindow CA1001).  
Correct framework/application-lifetime ownership: shared `HttpClient`, scoped
OpenXML/image resources, and the report editor Closed-event disposal.

## Synthetic lifecycle evidence

The unchanged Debug smoke suite ran in an isolated temporary workspace and
passed **2,609 assertions / 57 sections**. Its existing production-API coverage
repeated historical parser execution, generated and reopened DOCX packages,
verified source-file preservation, and removed synthetic project fixtures.
The accepted hosted run also passed Debug and Release smoke and the utility
build. No production records, archives, settings, or installed application were
accessed. Interactive WPF close-during-import instrumentation was not attempted;
that limitation is why the importer close-time item remains potential rather
than confirmed.

## Build and security results

- Normal restore: passed.
- Strict Debug solution build: passed, zero warnings/errors.
- Debug smoke: passed, 2,609 assertions.
- Strict Release solution build: locally blocked by the product-owner-open
  SPINgen process locking `CEI.ReportGenerator.Core.dll` in the normal Release
  output. The process was not terminated and no locked binary was overwritten.
- Standalone `UpdateTemplateTags` Release build: passed, zero warnings/errors;
  the utility was not executed.
- Hosted M11.3.1d.2 run: all Debug/Release build and smoke steps plus utility
  build succeeded.
- Dependency audit: all six projects passed in normal and `win-x64` graphs;
  no blocking high/critical vulnerability result was reported.

## Release artifact preservation

A fresh comparison of the 476-file release inventory verified case-sensitive
relative paths, byte lengths, and SHA-256 hashes: **476 files, 0 mismatches**.
No release artifact was generated, replaced, or deleted.

## Recommendations and next boundary

Do not add broad `IDisposable` implementations. M11.3.3 should consider only a
narrow close-time cancellation policy for the importer after product-owner
workflow review, and optionally scope the `PhotoItem` thumbnail stream. CA2000
and CA2213 are reasonable targeted enforcement candidates because they express
concrete disposal correctness. CA1001 requires ownership context and is not a
blanket-enforcement candidate; CA1305 remains a separate culture-hardening
track. No M11.3.3 implementation was started.

## Tracked files

Only this assessment document is added:

`docs/Technical-Modernization-M11.3.2-Resource-Ownership-Audit.md`
