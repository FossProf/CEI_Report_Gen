# SPINgen A0 — UI baseline and design system audit

## 1. Executive summary

**PASS for A0** · 12 December 2026 · Source inspection and automated verification on Windows.

Both builds and both smoke runs passed. The Generator already has semantic brushes, but its color sources mix brand values and UI roles. Static lookups and directly assigned readiness brushes complicate live changes. The Importer has its own styling and no shared palette. The lowest-risk next step is to define a small set of Generator color roles at today's exact values. Leave all consumers intact until those values have been checked.

## 2. Repository baseline

| Check | Observed |
| --- | --- |
| Origin | https://github.com/FossProf/CEI_Report_Gen.git |
| Branch and HEAD | `main` tracking `origin/main` at `e2e922fd71a9961f16467ed09ae2adaea4fb5f9b` |
| Initial state | `git status --short --branch` showed only `## main...origin/main`. No staged, unstaged or untracked entries. SHA from `git rev-parse HEAD`. |
| SDKs | `dotnet --list-sdks` listed 9.0.306, 9.0.321 and 10.0.405. `dotnet --version` selected 10.0.405. CI requests 8.0.x. |
| Runtime | `dotnet --list-runtimes` included Microsoft.NETCore.App and Microsoft.WindowsDesktop.App 8.0.21 and 8.0.34. |
| Solution | All five `src` projects target `net8.0-windows`. Each product has a WPF App and a Core library. Generator.SmokeTests is the console harness. |
| Generator | `src/CEI.ReportGenerator.App/CEI.ReportGenerator.App.csproj:5–18` declares 0.4.0, file 0.4.0.0, informational **0.4.0-alpha**. |
| Importer | `src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj:5–17` declares 0.1.0, file 0.1.0.0, informational **0.1.0-alpha**. Windows Forms interop is enabled. |

Paths below use **G** for `src/CEI.ReportGenerator.App`, **V** for `G/Views`, **R** for `G/Resources` and **I** for `src/CEI.ReportImporter.App`. References are to the baseline commit.

## 3. Build and test results

`README.md:47–48,200–207` describes the local build, launch and Debug smoke workflow. Its DLL example uses `net8.0`. The actual output includes `-windows`, consistent with `.github/workflows/build.yml:15–27` and `scripts/build-release.ps1:29`. Used the CI restore/build pattern for both configurations, then ran each built harness directly. No packaging or application launch.

| Exact command from repository root | Result |
| --- | --- |
| `dotnet restore CEI_Report_Gen.sln` | First attempt failed with MSB4184 for each of five projects. SDK target Microsoft.NET.Sdk.targets(1497,5) could not evaluate GetPlatformSDKDisplayName(Windows, 7.0) because sandbox access to `%LOCALAPPDATA%\Microsoft SDKs` was denied. |
| `dotnet restore CEI_Report_Gen.sln` | Retried with SDK access. All five restored, no warnings or errors reported. |
| `dotnet build CEI_Report_Gen.sln --configuration Debug --no-restore` | Exit 0, five projects, 0 warnings, 0 errors, 28.25 s. |
| `dotnet build CEI_Report_Gen.sln --configuration Release --no-restore` | Exit 0, five projects, 0 warnings, 0 errors, 16.28 s. |
| `dotnet src/CEI.ReportGenerator.SmokeTests/bin/Release/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll` | Exit 0, 51 sections, 785 success lines, ALL SMOKE TESTS PASSED. |
| `dotnet src/CEI.ReportGenerator.SmokeTests/bin/Debug/net8.0-windows/CEI.ReportGenerator.SmokeTests.dll` | Exit 0, 51 sections, 785 success lines, ALL SMOKE TESTS PASSED. |

Counts per run use lines starting with `==` and trimmed lines starting with `ok:`. The latter include assertions and manual progress checks. The harness gives no independent test-case count. No additional automated test projects or suites surfaced in tracked files, solution, scripts or workflows.

Both runs printed **6 pre-existing original template validation errors**. The harness reports the count only. All five 0–4 photo generation checks passed the comparison for new Open XML errors. No other unexpected diagnostics. See `src/CEI.ReportGenerator.SmokeTests/Program.cs:20–41,1303,2577–2595,2851,3064–3072`. Tests use temporary GUID workspaces and cover settings, readiness, search, signatures, project portability, generation, finalization, rollback, historical parsing/review/import and repository hygiene. This establishes functional coverage without opening production projects.

## 4. Existing UI architecture

Generator constructs services and loads preferences before opening its main window (`G/App.xaml.cs:11–47`). Windows combine event handlers with bindings and view models. The shell opens a project workspace with Reports and Search sharing one grid. Readiness presentation is partly imperative. The editor owns the generation result and error dialog flow (`V/ReportEditorWindow.xaml.cs:392–404,477–492`).

Importer starts directly via `I/App.xaml:4–6`. Its one window combines scanning, review and import. Its empty application resources do not inherit Generator resources. No other standalone dictionaries, code-created windows, custom control subclasses or WPF UserControls were found in either app.

## 5. Resource dictionary inventory

`G/App.xaml:6–12` merges the following **in order**. Counts include nested type references expressed with `StaticResource`. No `DynamicResource` occurrences were found in tracked XAML.

| Order under R | Static references | Definitions and dependencies |
| --- | ---: | --- |
| 1. Colors.xaml:3–26 | 0 | 22 literal colors, six canonical and sixteen derived. |
| 2. Brushes.xaml:3–24 | 22 | 22 SolidColorBrush objects resolve 21 distinct color keys. |
| 3. Typography.xaml:3–44 | 8 | TextBlock styles depend on text and accent brushes. |
| 4. Controls.xaml:3–249 | 75 | Implicit styles, named variants, button template and triggers reference brushes and earlier styles. |
| 5. Icons.xaml:3–end | 2 | Shared Path styles depend on accent and base style. Geometry is independent of fill. |

### Complete light palette and mapping

Read each color stem as `Cei…Color` and each brush stem as `…Brush`. Rows follow Colors.xaml. Values are opaque RGB.

| Color stem | RGB | Brush stem |
| --- | --- | --- |
| Charcoal | #58585A | PrimaryText |
| Gold | #9D782C | BrandGold |
| Teal | #5B8C9C | PrimaryAccent |
| TealSecondary | #5C92A0 | SecondaryAccent |
| SupportingGray | #6E6E6E | SecondaryText |
| White | #FFFFFF | White |
| Background | #F5F6F6 | AppBackground |
| Panel | #FFFFFF | Surface |
| Border | #D7DADB | Border |
| Text | #333333 | None |
| MutedText | #6E6E6E | MutedText |
| HeaderTint | #EAF1F3 | Header |
| Selection | #DCEBED | Selection |
| SelectionBorder | #8DAEB7 | SelectionBorder |
| Hover | #EDF4F5 | Hover |
| TealDark | #4F7A87 | PrimaryAccentDark |
| TealDarker | #436A75 | PrimaryAccentDarker |
| GoldTint | #F3EAD7 | GoldTint |
| Ready | #2F7D5A | StatusReady |
| Warning | #9D782C | StatusWarning |
| Error | #B24A3D | StatusError, Danger |
| ErrorTint | #F7E6E3 | DangerTint |

### Shared presentation

- **Type** — Controls.xaml:22–28 declares Segoe UI 13 on Window. Typography.xaml defines AppTitleText 22, PageTitleText 20, SectionTitleText 15, FieldLabelText 12 (margin 0,12,0,4), BodyText 13, SecondaryText 12 and StatusText 12. Titles, labels and status use SemiBold. FieldLabel derives from FieldLabelText. Sizes are WPF device-independent units.
- **Controls** — Controls.xaml:30–81 styles TextBox/FieldBox, ComboBox, DatePicker, CheckBox, Menu, MenuItem and Separator. Lines 3–20 and 83–139 provide rounded button chrome, gold keyboard focus, hover, pressed and disabled states, with PrimaryButton, SecondaryButton, QuietButton and DangerButton based on Button. Secondary inherits unchanged.
- **Collections and layout** — Lines 141–234 style ListBox/items, tabs, status bar/items and DataGrid/header/row/cell. Selected cells use neutral text on SelectionBrush. Keyboard focus adds a gold border. Lines 236–249 define PanelCardStyle (radius 5, padding 12) and SectionDividerStyle.
- **Icons** — `G/Assets/Icons` contains 18 Bootstrap SVGs and an MIT notice. `R/Icons.xaml:3–15,17–end` supplies 16-unit SmallIconPath and 18-unit SectionIconPath, Uniform stretch, default PrimaryAccentBrush and 18 GeometryGroups. Views set Path.Data and sometimes override Fill. No runtime SVG loader is needed.

## 6. Window and control inventory

All nine roots are Window subclasses with matching .xaml.cs files. **S** counts explicit static lookups, including local keys. Generator windows also have access to implicit styles. Literal columns cover direct properties and local setters. Dashes mean none found. The last column identifies future checks.

| File and purpose | S and representative resources | Local styles or templates | Literal foreground / background / border | Observed type and spacing | Dependency to check |
| --- | --- | --- | --- | --- | --- |
| V/MainWindow.xaml — launch, create/open and recent projects | 40 · AppTitleText, PanelCardStyle, menu icons, Primary/Danger buttons | No style. Recent item template 82–99 | — / — / — | Margin 16 at 42, local SemiBold and 11-unit path at 94–95 | Transparent logo at 52, menus and recent selection |
| V/ApplicationSettingsWindow.xaml — project defaults and temperature preferences | 19 · FieldLabel, FieldBox, SectionDividerStyle, DangerBrush | None | — / — / — | Margin 16 at 8, hour combos 4,3 padding and size 13 at 61–63 | Validation, editable fields and drop-down states |
| V/ProjectSetupWindow.xaml — project details, folders and signatures | 45 · SectionTitleText, FieldBox, FieldLabel, QuietButton, DangerBrush | None | — / — / — | Margin 16 at 7, signature combos 4,3 and 13 at 99,113 | Signature selection, validation and folder picker |
| V/ProjectWindow.xaml — readiness, reports, search and actions | 91 · PageTitleText, StatusText, BrandGoldBrush, grid and button styles | WorkspaceToggleStyle and template 8–43, Match cell template 429–436 | — / Transparent / Transparent at 12–13 | Margin 16 at 137, gold number 15 SemiBold and badge padding 10,4 at 167–178, action weight 251 | Checked/focused toggles, selected rows and code-assigned readiness colors |
| V/NewReportFromExistingConfirmationWindow.xaml — confirm copied and cleared fields | 8 · copy icon, PageTitleText, PanelCardStyle, Primary/Secondary buttons | None | — / — / — | Margin 16 at 9, two 12-unit gaps at 24,40. No local size override | Inherited Run text and height-to-content layout |
| V/ReportEditorWindow.xaml — report fields, photos and generation | 42 · FieldBox, FieldLabel, SurfaceBrush, BorderBrush, DangerButton | No style. Photo item template 130–153 | — / #66FFFFFF at 157 / — | Margin 16 at 7, tab insets 10 at 33,106, combo 4,3 at 64, caption 11 at 146, prompt 20/16 at 166,174 | PhotoEmptyState blending, tabs, thumbnail selection and input states |
| V/GenerationResultWindow.xaml — open preview, return or accept final | 12 · StatusReadyBrush, PageTitleText, PanelCardStyle, PrimaryButton | None | — / Transparent at 28 / — | Margin 20 at 7, Consolas 12 at 27, buttons 8,5 at 32–38 | Read-only text over card, success icon and final action |
| V/GenerationErrorDialog.xaml — show failures, copy diagnostics and locate log | 11 · DangerBrush, PanelCardStyle, SecondaryTextBrush, QuietButton | None | — / Transparent at 26 / — | Margin 20 at 7, Consolas 12 at 25, log path 11 at 29, buttons 8,5 | Diagnostic selection and error icon visibility |
| I/MainWindow.xaml — scan historical reports, review fields and import selected records | 0 · platform defaults | None | DimGray / #FFF5F5F5, #FFFFF8E1 / #FFD8D8D8, #FFE6C36A | Margin 16 at 10, title 24 at 20, headings 16 at 118,161, metadata 11 at 196–280, button padding 12,6 or 18,6 | Separate application resources, warning panel, grid, metadata and review controls |

**System dialogs** have no repository XAML or local styles. Generator uses MessageBox and OpenFolderDialog (`V/MainWindow.xaml.cs:161,184`, `V/ApplicationSettingsWindow.xaml.cs:46`, `V/ProjectSetupWindow.xaml.cs:104`) and OpenFileDialog (`V/ReportEditorWindow.xaml.cs:99`). Importer uses Forms.FolderBrowserDialog and MessageBox (`I/MainWindow.xaml.cs:40,56,70,85`). Their colors, typography and layout depend on the platform.

## 7. Hardcoded styling findings

- **Generator** — The only view hex paint is 40% opaque white on the photo empty state. Transparent setters also occur in the toggle and both generation dialogs above and in QuietButton (`R/Controls.xaml:130`). Transparency depends on the underlying surface. The toggle uses the same HoverBrush for mouse and keyboard focus.
- **Importer** — `I/MainWindow.xaml` repeats DimGray 18 times (62, 96, 165, 195, 200, 210, 215, 226, 231, 238, 244, 250, 256, 262, 268, 274, 280, 299). Neutral panel fill is at 27, repeated gray borders at 28, 111 and 148, warning fill and border at 173–174.
- **Duplication** — Three forms override the shared ComboBox padding of 6,4 with 4,3. Both generation dialogs repeat diagnostic typography, 20-unit margins and tighter buttons than the shared 10,5. These are observed differences. Monospace diagnostics may be intentional.
- **Role coupling** — Gold and warning, panel and white, supporting and muted gray each share a value across different keys. Error and destructive actions share one source key. HoverBrush serves alternating grid rows and pointer feedback (`R/Controls.xaml:197,215–216`). Equal light values need not remain equal in another palette.

## 8. Existing design-system documentation assessment

`docs/UI-Design-System.md` accurately describes the Generator's canonical colors, merge order, title hierarchy, four button variants, light cards, grid selection, text-supported status, Bootstrap Icons 1.13.1 provenance and logo packaging (`G/CEI.ReportGenerator.App.csproj:18,26–28`). The shell matches `docs/Architecture.md:151–172`. `docs/DeveloperArchitecture.md:15–31` and `docs/DevelopmentGuidelines.md:12–32` place presentation in App and keep report rules and document manipulation outside UI changes.

The following gaps affect future work.

- The derived palette calls #333333 primary body text. BodyText actually resolves through PrimaryTextBrush to #58585A (`R/Typography.xaml:28–31`, `R/Brushes.xaml:5`). The guide's charcoal typography description agrees with the implementation. The color list omits selection border, hover and error tint.
- The brush list omits MutedText, PrimaryAccentDark/Darker, GoldTint, SelectionBorder, Hover, Danger, DangerTint and White variants. The guide does not describe the editor overlay, Importer literals, workspace template or imperative lookups.
- Machine-local absolute links limit portability. The guide uses px for WPF units and lacks a theme replacement contract, state-by-state contrast targets and verification steps. Keyboard visibility and native behavior remain design intentions requiring interactive checks.

## 9. Theme readiness assessment

**Good starting point for a second palette. Live switching requires additional work.** The Generator has 107 static references in dictionaries and 268 in views. Many reference styles and geometry that can remain static. `G/AssemblyInfo.cs:3–10` declares no theme-specific dictionary location. No runtime palette selector or swap logic was found.

1. **Separate roles from brand values.** Preserve brand constants and stable brush keys. Distinguish surface, text, text on accent, focus, selection, interaction and status roles. Resolve the editor overlay against its actual backdrop.
2. **Choose startup or live replacement.** For startup selection, resolve the palette before constructing dependent brushes and styles. For live changes, replace one complete themed brush dictionary at a stable merge position and use dynamic lookups on theme-sensitive dependency properties, including setters, triggers and fills. Replacing color entries alone leaves existing static brushes and their consumers holding previous values. Keep invariant templates and geometry static.
3. **Handle local assignments.** `V/ProjectWindow.xaml.cs:641–657,981–984` resolves geometry and brushes using FindResource and assigns local values. Ready uses HoverBrush and attention uses DangerTintBrush. Refresh those assignments or use resource references on the affected properties when changing theme. Check already-open windows as well as newly created ones.
4. **Keep preferences local.** `G/ApplicationSettings.cs:5–28`, `G/ApplicationSettingsStore.cs:9–55`, `G/AppIdentity.cs:17–27` and `G/App.xaml.cs:13–14,45–47` provide defaults, cloning, camel-case JSON, legacy fallback and apply hooks at `%LOCALAPPDATA%\SPINgen\settings.json`. No theme field exists. Later, default absent or invalid values to light, test clone/save/reload and decide separately how Importer participates. Keep project and report formats unchanged.
5. **Verify native and custom states.** Inspect editable controls, ComboBox popups, calendars, menu popups, scrollbars, selection, disabled text, title bars and system dialogs separately. The button and workspace toggle own their templates. Other controls retain platform template parts. Verify actual inherited fonts and paints on derived Window types before relying on the implicit Window style.
6. **Check accessibility.** Calculated opaque sRGB contrast against white using (lighter luminance + 0.05) / (darker luminance + 0.05) is 7.10:1 for charcoal, 5.10:1 for supporting gray, 3.70:1 for teal and 4.07:1 for gold. With a proposed 4.5:1 normal-text target, primary white-on-teal buttons, secondary teal-on-white buttons and small gold text merit review. Preserve current values in A1. Later check focus against adjacent fills, keyboard-only navigation, high contrast, scaling, disabled states, status labels and the logo on each surface. These calculations are preliminary and exclude transparency and actual rendering.

## 10. Identified risks and technical debt

| Priority for future testing | Risk | Verification |
| --- | --- | --- |
| High | Reordering dictionaries or renaming string keys could break window construction or readiness updates. | Load every view and exercise both readiness states. |
| High | Static and locally assigned colors could leave mixed palettes in open windows. | Switch twice with editor and project open, then compare a fresh window. |
| High | Small accent text, focus and selection could lose legibility. | Measure actual state pairs and check keyboard navigation in both apps. |
| Medium | Importer defaults, platform dialogs and custom templates can diverge. | Test separately before any shared rollout. |
| Medium | Functional smoke tests cannot detect layout drift or missing focus cues. | Capture repeatable visual baselines using disposable fixtures at fixed DPI. |

## 11. Recommended modernization sequence

1. Approve a small semantic color contract and verify value parity (A1).
2. In a separate slice, map existing brushes to verified roles while preserving public keys. Establish window and state regression checks.
3. Address remaining literals and imperative refresh paths incrementally. Decide Importer ownership before changing its resources.
4. Validate a second palette at startup. Introduce persistence and live switching separately if required. Repeat functional and visual checks at each step.

## 12. Proposed A1 scope

**Proposal only.** Limit the production change to four additive Color entries in `R/Colors.xaml`. Use the exact current resolved values below. Retain all existing keys, brush mappings, lookup modes and merge order.

| Proposed key | Existing reference | Required ARGB |
| --- | --- | --- |
| TextPrimaryColor | PrimaryTextBrush | #FF58585A |
| TextSecondaryColor | SecondaryTextBrush | #FF6E6E6E |
| ActionPrimaryColor | PrimaryAccentBrush | #FF5B8C9C |
| TextOnActionPrimaryColor | PrimaryButton foreground via WhiteBrush | #FFFFFFFF |

Use existing background, panel, border and status roles unchanged. Temporary duplicate values allow independent verification before any consumer migration. Do not add a palette loader, settings, dark values, view edits, contrast adjustments, Importer changes or report behavior changes.

**Acceptance** — Compare the dictionary against the approved baseline. Require exactly four unique additions, identical old keys and values, and exact ARGB equality to each referenced brush. Confirm no other production diff. Repeat section 3, then compare the shell, project and primary button states at matching DPI with disposable data. Reject any visible difference. A1 can be rolled back by removing only the four unreferenced additions.

## 13. Unresolved questions

- Should a future preference apply to both executables, and is live switching required?
- Which contrast targets and Windows high-contrast behavior should govern future changes to brand-colored text and focus?
- Which display scales and representative disposable projects should anchor visual comparisons?

None blocks the additive A1 proposal.

## 14. Verification and acceptance results

**PASS** for the requested discovery and documentation scope. The initial tree was clean. Restore, both solution builds and both smoke runs succeeded after SDK access was resolved. Six existing template findings remain unchanged. All 16 tracked XAML files are accounted for across two application roots, five dictionaries and nine windows. The review covered corresponding code-behind, settings, styles, design guidance and architecture.

The only intended repository addition is `docs/UI-Modernization-A0-Audit.md`. Builds created ordinary ignored outputs. No application, dependency, project, template, installer, existing documentation or production data edits were made. No A1 implementation, staging, commit or push. No interactive visual, screen-reader or live theme test was performed. Automated success does not certify visual parity or accessibility.
