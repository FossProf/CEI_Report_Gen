# SPINgen F1.4 Test Build Runner

## Result

The isolated test-build workflow completed for commit
`2ee837d2820086a967aa2dbf251757a7cd94957c` on
`feature/application-modernization`.

The runner performed the required locked win-x64 restore, Release solution build,
self-contained Generator publish and bounded process/window verification. Existing
SPINgen processes were detected and left untouched.

## Build and publish evidence

- Locked restore: PASS (`win-x64`, `solution`); twelve dependency locks unchanged.
- Release build: PASS; 0 warnings, 0 errors.
- Publish: PASS; self-contained `win-x64`, no restore, Generator only.
- SDK: `10.0.405`.
- Published files: 405; published bytes: 155,560,002.
- Executable SHA-256: `C3A9E525971C5B164BE0327420F5DF0E3BE5D1B6DB9545F5BBFC561D50FC7089`.
- Existing release artifact manifest remained unchanged; no installer or release
  directory was touched.

Final persistent review build:

- Test-build directory: `artifacts/test-build/SPINgen-F1.4-2ee837d2-20261228T014005Z-win-x64/`
- Executable: `artifacts/test-build/SPINgen-F1.4-2ee837d2-20261228T014005Z-win-x64/CEI.ReportGenerator.App.exe`
- Manifest: `artifacts/test-build/SPINgen-F1.4-2ee837d2-20261228T014005Z-win-x64/SPINgen-F1.4-TestBuild-Manifest.json`
- Process: `CEI.ReportGenerator.App`, PID `5836`.
- Window: `SPINgen`, main-window handle `37030324`, responsive.
- Launch elapsed: approximately 5.9 seconds.

The review instance uses isolated temporary `LOCALAPPDATA` and `APPDATA`
directories. No production project data or settings were accessed. The application
was left running for product-owner review.

## Runner

The reusable runner is [Run-LocalTestBuild.ps1](../scripts/Run-LocalTestBuild.ps1).
It refuses to overwrite an existing test-build directory, detects existing
SPINgen processes without terminating them, verifies the new process and main
window, and never invokes release, publish-release or installer scripts.

## Product-owner UAT checklist

Record PASS / FAIL / NOT TESTED:

1. Application starts normally.
2. Overview is visible.
3. Overview hierarchy is clear.
4. Widget cards are consistent.
5. Window resizing works without clipping.
6. Active/available projects display correctly.
7. Project selection opens the correct project.
8. Empty and invalid-project states fail safely.
9. Recent project display/open/remove behavior remains correct.
10. Recent reports show project, number, date and final/draft state correctly.
11. Recent report opening works.
12. Recent reports empty state is safe.
13. New Project works.
14. Open Project works.
15. Application Settings works.
16. Existing menu shortcuts remain functional.
17. ProjectWindow, Reports and Search remain functional.
18. Report editor and generation entry points remain available.
19. Text, buttons, hover, selection and focus remain usable.
20. Keyboard traversal is sensible.

Do not test alternate themes, Outlook, Calendar, Weather, AI, Template Wizard or
Historical Importer integration in this slice. The “Active Projects” label is a
product-review item because it currently uses `RecentProjectStore`; “Available
Projects” or “Recent Projects” may be more precise in a future slice.

## Technical-debt observations and limitations

TD-003 remains the local SDK permission limitation outside the elevated runner.
TD-007, TD-009, TD-010, TD-011, TD-012, TD-013 and TD-015 remain unchanged. Startup
and report refresh were responsive with the isolated empty profile; no large
recent-project dataset was available for a meaningful performance stress test.
No application source, project file, dependency, workflow, Core service, release
artifact or production data was modified.
