# M11.3.2a — Historical Importer Active-Operation Close Protection

Assessment date: 2026-12-23  
Branch: `modernization/net10`  
Starting commit: `266510bf86f9b1da7ad8011d8a3f31dbdcec176a`

## Outcome

Added a narrowly scoped WPF `Closing` handler to
`src/CEI.ReportImporter.App/MainWindow.xaml.cs`. The handler checks the
existing `_isImporting` state. Idle windows close normally with no additional
prompt. During an active import it sets `Cancel = true` and displays:

> An import is currently in progress. Wait for the import to finish or use Cancel Import before closing this window.

No cancellation is requested, no CTS is disposed, no synchronous wait is used,
and no other lifecycle state or production file was changed. Registration is
code-behind (`Closing += MainWindow_Closing`); XAML, App.xaml, the import engine,
and existing cancellation boundaries are unchanged.

## Control-flow verification

- `_isImporting` becomes true immediately before the awaited background import.
- The existing button changes to `Cancel Import`; clicking it invokes the
  existing `_importCancellationSource.Cancel()` path.
- Successful completion, cancellation, and handled exceptions all reach the
  existing `finally`, which disposes and clears the CTS and calls
  `SetImportingState(false)`.
- A close attempt during either active import or cancellation is prevented and
  leaves the operation/session/CTS intact.
- After `finally` restores `_isImporting == false`, a subsequent close is
  allowed without an additional prompt.
- No automatic cancellation, automatic close, `Task.Wait`, `Result`, nested
  dispatcher loop, transaction, persistence, or approval behavior changed.

This protects normal WPF close operations only. It does not protect against
process termination, Task Manager termination, power loss, machine shutdown,
crashes, or another application forcibly terminating the process.

## Verification

- Prior accepted M11.3.2 hosted Build: run `51500359430`, successful.
- Normal restore: passed.
- Strict Debug solution build: passed with zero warnings/errors.
- Debug smoke: **57 sections, 2,609 assertions passed**.
- Standalone `UpdateTemplateTags` Release build: passed with zero
  warnings/errors; the utility was not executed.
- Dependency audit: all six projects passed normal and `win-x64` graphs; no
  blocking high/critical vulnerability finding was reported.
- Existing release inventory: **476 files, 0 mismatches** by case-sensitive
  relative path, byte length, and SHA-256.

The local strict Release solution build remains blocked by the product-owner
SPINgen process holding the normal Release `CEI.ReportGenerator.Core.dll`
output. The process was not terminated and no locked binary was overwritten.
The accepted hosted run provides successful Debug and Release build/smoke
results for the unchanged 2,609-assertion suite. No stale local Release binary
was used as current-implementation evidence.

## Analyzer assessment

The temporary Recommended-mode analysis of the changed importer project
reported CA1001 twice (the existing `MainWindow` and the transitive generator
editor), CA2000 zero, and CA2213 zero. It emitted existing CA1305 formatting
diagnostics but none caused by the close handler. The accepted full-solution
baseline remains 27 CA1305 diagnostics and two CA1001 diagnostics; no new
disposal diagnostic was introduced. Analyzer configuration was not changed.

## Interactive verification status

No interactive close-during-import test was performed in this slice. The open
SPINgen instance was not interfered with, and no artificial production delay
was introduced. Therefore the active-close scenario is **NOT TESTED**, not
claimed as passed. The implementation is source-reviewed and covered by clean
compilation and the unchanged permanent regression suite.

## Product-owner synthetic UAT procedure

Use only synthetic source documents and a synthetic destination project:

1. Launch Historical Importer and open the synthetic destination project.
2. Confirm an idle window closes normally; reopen it.
3. Select a sufficiently large synthetic batch and begin importing.
4. While the import is active, attempt to close the window.
5. Verify the window remains open and the explanatory message is displayed.
6. Allow the import to finish; verify imported synthetic records and original
   source DOCX files remain valid, then close normally.
7. Repeat with the existing `Cancel Import` control.
8. Verify the close remains protected until cancellation and the existing
   cleanup/finally path complete, then close the window.
9. Record M11.3.2a close-protection results separately from the pending
   combined historical date-import UAT.

If the batch completes before a close attempt can be made, record the scenario
as NOT TESTED rather than PASS. Do not use production records or archives.

## Tracked files and rollback

Authorized tracked files changed:

- `src/CEI.ReportImporter.App/MainWindow.xaml.cs`
- `docs/Technical-Modernization-M11.3.2a-Implementation.md`

Rollback is a normal revert of the implementation commit on
`modernization/net10`; no production data or release artifact requires
restoration.
