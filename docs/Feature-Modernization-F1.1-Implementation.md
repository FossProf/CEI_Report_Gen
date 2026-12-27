# SPINgen F1.1 — Semantic Resource Foundation

## Status

Implementation is limited to the authorized semantic resource foundation and F0
roadmap reconciliation. The feature branch started at
`b4e828f9d00e288c884c3127efa135b40239c395` (`feature/application-modernization`),
the accepted F0 commit. No application behavior, layout, project contract,
dependency, workflow, importer resource or release artifact was changed.

## Exact implementation

`Resources/Colors.xaml` retains all 22 original color keys and values and adds
exactly four compatibility tokens:

| Token | Value | Purpose |
|---|---|---|
| `TextPrimaryColor` | `#FF58585A` | Primary text role; current charcoal value. |
| `TextSecondaryColor` | `#FF6E6E6E` | Secondary text role; current supporting-gray value. |
| `ActionPrimaryColor` | `#FF5B8C9C` | Primary action role; current teal value. |
| `TextOnActionPrimaryColor` | `#FFFFFFFF` | Future action foreground role; currently unused. |

These are compatibility tokens, not a final alternative-theme palette.

`Resources/Brushes.xaml` retains all 22 brush keys and changes exactly three
references:

| Existing brush | Before | After | Resolved ARGB |
|---|---|---|---|
| `PrimaryTextBrush` | `CeiCharcoalColor` | `TextPrimaryColor` | `#FF58585A` |
| `SecondaryTextBrush` | `CeiSupportingGrayColor` | `TextSecondaryColor` | `#FF6E6E6E` |
| `PrimaryAccentBrush` | `CeiTealColor` | `ActionPrimaryColor` | `#FF5B8C9C` |

No unnecessary brush was added, `WhiteBrush` was not remapped, no consumer was
changed and no `DynamicResource` reference was introduced.

## Roadmap reconciliation

The F0 baseline now distinguishes source-established findings from newly
established product direction: F0 foundation; F1 shell/UI modernization and
overview dashboard; F2 themes; F3 integrated historical importer; F4 template
wizard/library; F5 field notes; F6 project documents; F7 dynamic filenames; F8
external connectors/widgets; and F9 optional local AI. Dashboard widget concepts,
website shortcuts, connector levels, offline behavior and the Importer migration
considerations are recorded as future direction only. No connector authentication,
dashboard, Importer integration or template wizard was implemented.

## Verification

The following checks were performed from the repository root:

- Resource inventory: 22 colors before / 26 after; 22 brushes before / 22 after.
- Original color keys and literal values are preserved; all brush keys are preserved.
- The three affected brush references resolve to the original ARGB values shown above.
- Resource merge order remains `Colors.xaml`, `Brushes.xaml`, `Typography.xaml`,
  `Controls.xaml`, `Icons.xaml`.
- No `DynamicResource` additions or consumer changes were found.
- Six tracked `packages.lock.json` files remain byte-for-byte unchanged; these
  represent the normal and win-x64 lock configurations used by the repository.
- `docs/verification/Release-Artifact-Preservation-Baseline.json` remains unchanged;
  the 476-file preservation comparison is reported with the hosted/local evidence.
- No project files, schemas, workflows, dependencies, `main`,
  `modernization/net10`, tags or TB1 artifacts were changed.

Hosted ordinary Build 129 independently completed successfully for commit
`ba4453b63a6b3d671f8b62ed5c63d6980d6abe7b`. The inspected job completed pinned SDK
selection (`10.0.405`), locked restore and lock immutability, dependency audit for
all six projects in both normal and win-x64 modes, strict Debug and Release solution
builds (0 warnings / 0 errors), Debug and Release smoke suites (`2,756` assertions
each; `ALL SMOKE TESTS PASSED`) and the standalone UpdateTemplateTags Release build
(0 warnings / 0 errors). The workflow itself was not changed.

Established strict local execution remains subject to the documented TD-003 MSB4184
Windows SDK permission restriction; this slice does not weaken safeguards or execute
`UpdateTemplateTags` locally. Hosted evidence is distinguished from the local
limitation above.

## Technical debt reconciliation

TD-003 remains affected as a verification limitation. TD-007 and TD-009 remain
open and are not changed by this additive resource work. TD-010 through TD-013
remain release-blocking. No new evidence-backed debt was established and no
unrelated debt was resolved or waived.

## Rollback

Revert the F1.1 implementation commit, or restore the three authorized files from
the accepted F0 commit. This removes only the four tokens, the three mappings and
the roadmap/implementation documentation; it does not alter application data or
release artifacts.
