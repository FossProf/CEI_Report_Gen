# SPINgen F1.2 — Expanded Semantic Resource Foundation

## Status and scope

F1.2 started at accepted F1.1 commit
`bb0d04486428137cf1a9c79a98b3d4ba0c60eb42` on `feature/application-modernization`.
This slice adds compatibility tokens for verified Generator functional roles and
maps existing brushes to those tokens. It does not change consumers, layouts,
application behavior, dependencies, Core, Importer resources, palettes, dynamic
resources, theme switching or persistence.

## F1.1 finding reconciliation

- The repository has twelve tracked dependency locks: six `packages.lock.json`
  files and six `packages.win-x64.lock.json` files. All remained unchanged.
- A fresh artifact comparison was performed: expected 476 files, actual 476,
  missing 0, extra 0, size mismatches 0, SHA-256 mismatches 0.
- The F0 roadmap now uses consistent F1.x/F2.x identifiers. Duplicate consumer
  migration rows were removed. Runtime switching (F2.2) and preference persistence
  (F2.3) have separate acceptance criteria; switching does not require persistence.
- Historical A0/F0 findings remain labeled historical where applicable. The F0
  roadmap records the complete future Historical Importer and Template Wizard
  direction without implementing either feature.
- Rollback is to revert both F1.1 commits (`ba4453b` and `bb0d044`) or restore the
  three F1.1 files and F0 roadmap from the accepted F1.1 commit.

## Consumer assessment

Generator `App.xaml` still merges `Colors.xaml`, `Brushes.xaml`, `Typography.xaml`,
`Controls.xaml` and `Icons.xaml` in that order. `Controls.xaml` consumes brushes
for application/panel/header surfaces, primary and secondary text, action accents,
borders, selection, hover, status and danger states. Keyboard focus uses the brand
gold brush; primary buttons intentionally use `WhiteBrush` as a fixed action
foreground. `BrandGoldBrush`, `GoldTintBrush` and `WhiteBrush` therefore remain
fixed brand/decorative resources. No consumer XAML or code-behind was modified.

Imperative readiness assignments and the Importer’s literal/platform-default
resources remain unresolved boundaries for F1.3 and later work. No speculative
disabled, widget-specific or alternative-palette token was added.

## Semantic additions

The four F1.1 tokens remain unchanged. F1.2 adds these fifteen verified functional
tokens, all using the existing resolved ARGB values:

| Token | Value | Role |
|---|---|---|
| `SurfaceApplicationColor` | `#FFF5F6F6` | Application background |
| `SurfacePanelColor` | `#FFFFFFFF` | Panel/surface background |
| `SurfaceHeaderColor` | `#FFEAF1F3` | Header surface |
| `TextMutedColor` | `#FF6E6E6E` | Muted text |
| `ActionSecondaryColor` | `#FF5C92A0` | Secondary accent |
| `ActionDarkColor` | `#FF4F7A87` | Dark action accent |
| `ActionDarkerColor` | `#FF436A75` | Darker action accent |
| `InteractionHoverColor` | `#FFEDF4F5` | Hover state |
| `InteractionSelectionColor` | `#FFDCEBED` | Selection state |
| `InteractionSelectionBorderColor` | `#FF8DAEB7` | Selection boundary |
| `BorderGeneralColor` | `#FFD7DADB` | General border |
| `StatusReadyColor` | `#FF2F7D5A` | Ready status |
| `StatusWarningColor` | `#FF9D782C` | Warning status |
| `StatusErrorColor` | `#FFB24A3D` | Error/danger status |
| `StatusErrorTintColor` | `#FFF7E6E3` | Error/danger tint |

## Complete brush inventory

| Brush | Previous reference | New reference | Previous/new ARGB | Changed | Functional role |
|---|---|---|---|---|---|
| `AppBackgroundBrush` | `CeiBackgroundColor` | `SurfaceApplicationColor` | `#FFF5F6F6` | Yes | Application background |
| `SurfaceBrush` | `CeiPanelColor` | `SurfacePanelColor` | `#FFFFFFFF` | Yes | Panel surface |
| `PrimaryTextBrush` | `TextPrimaryColor` | `TextPrimaryColor` | `#FF58585A` | No | Primary text |
| `SecondaryTextBrush` | `TextSecondaryColor` | `TextSecondaryColor` | `#FF6E6E6E` | No | Secondary text |
| `MutedTextBrush` | `CeiMutedTextColor` | `TextMutedColor` | `#FF6E6E6E` | Yes | Muted text |
| `PrimaryAccentBrush` | `ActionPrimaryColor` | `ActionPrimaryColor` | `#FF5B8C9C` | No | Primary action |
| `SecondaryAccentBrush` | `CeiTealSecondaryColor` | `ActionSecondaryColor` | `#FF5C92A0` | Yes | Secondary accent |
| `PrimaryAccentDarkBrush` | `CeiTealDarkColor` | `ActionDarkColor` | `#FF4F7A87` | Yes | Dark action |
| `PrimaryAccentDarkerBrush` | `CeiTealDarkerColor` | `ActionDarkerColor` | `#FF436A75` | Yes | Darker action |
| `BrandGoldBrush` | `CeiGoldColor` | `CeiGoldColor` | `#FF9D782C` | No | Brand/focus indicator |
| `GoldTintBrush` | `CeiGoldTintColor` | `CeiGoldTintColor` | `#FFF3EAD7` | No | Brand tint |
| `BorderBrush` | `CeiBorderColor` | `BorderGeneralColor` | `#FFD7DADB` | Yes | General border |
| `SelectionBrush` | `CeiSelectionColor` | `InteractionSelectionColor` | `#FFDCEBED` | Yes | Selection |
| `SelectionBorderBrush` | `CeiSelectionBorderColor` | `InteractionSelectionBorderColor` | `#FF8DAEB7` | Yes | Selection border |
| `HeaderBrush` | `CeiHeaderTintColor` | `SurfaceHeaderColor` | `#FFEAF1F3` | Yes | Header surface |
| `HoverBrush` | `CeiHoverColor` | `InteractionHoverColor` | `#FFEDF4F5` | Yes | Hover |
| `StatusReadyBrush` | `CeiReadyColor` | `StatusReadyColor` | `#FF2F7D5A` | Yes | Ready status |
| `StatusWarningBrush` | `CeiWarningColor` | `StatusWarningColor` | `#FF9D782C` | Yes | Warning status |
| `StatusErrorBrush` | `CeiErrorColor` | `StatusErrorColor` | `#FFB24A3D` | Yes | Error status |
| `DangerBrush` | `CeiErrorColor` | `StatusErrorColor` | `#FFB24A3D` | Yes | Danger status |
| `DangerTintBrush` | `CeiErrorTintColor` | `StatusErrorTintColor` | `#FFF7E6E3` | Yes | Danger tint |
| `WhiteBrush` | `CeiWhiteColor` | `CeiWhiteColor` | `#FFFFFFFF` | No | Fixed white/brand foreground |

## Resource verification

The before/after inventory is 26/41 colors and 22/22 brushes. All original color
keys and values remain present, all brush keys remain present, and every brush
reference resolves. The 22 resolved brush ARGB values are unchanged. The F1.1
four tokens remain present. Resource merge order is unchanged and no
`DynamicResource` reference or consumer change was introduced.

## Accessibility assessment

Source-known contrast ratios (WCAG relative-luminance calculation) include:

| Pairing | Ratio | Assessment |
|---|---:|---|
| Primary text / application background | 6.56:1 | Meets normal-text AA |
| Primary text / panel | 7.10:1 | Meets normal-text AA |
| Primary button / white foreground | 3.70:1 | Suitable for large text/non-text indicators; below normal-text AA if used for small text |
| Danger / error tint | 4.41:1 | Borderline for normal text; requires rendered review |
| Primary text / selection | 5.80:1 | Meets normal-text AA |
| Primary text / hover | 6.37:1 | Meets normal-text AA |
| Primary text / header | 6.21:1 | Meets normal-text AA |
| Status bar / white foreground | 7.10:1 | Meets normal-text AA |

These are source-level pairings, not a full accessibility or rendered-visual
compliance claim. Disabled states, native controls, focus visibility, DPI and
screen-reader order require later interactive verification. Existing values were
not changed; the primary-button and danger-tint findings remain future palette
design considerations.

## Verification and limitations

All twelve lock files and the artifact manifest remained unchanged. The fresh
artifact comparison returned `expected=476 actual=476 missing=0 extra=0
size_mismatches=0 sha256_mismatches=0`. Local locked restore/build remains subject
to TD-003’s MSB4184 Windows SDK permission restriction; hosted verification is the
authoritative build evidence. No application was launched and no interactive UAT
was required for this resource-parity-only slice.

TD-003, TD-009 and TD-015 remain open/affected as documented; release-blocking
TD-010 through TD-013 remain unchanged. No new evidence-backed debt was added and
no release gate was waived.

## Rollback and next slice

Revert the F1.2 implementation commit, or restore `Colors.xaml`, `Brushes.xaml`,
the F0 baseline and F1.1 documentation to the F1.1 accepted commit. The next
recommended slice is F1.3 targeted consumer migration, beginning with a reviewed
inventory of remaining literals and imperative readiness assignments; it requires
rendered, keyboard/focus and DPI regression evidence.
