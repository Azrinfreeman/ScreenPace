# HzSwitcher: meaningful color system

Status: approved and implemented on 2026-10-29. Verification details below.

Approved choices: Windows-accent neutral tint, warm brightness controls, amber paused state.

Implementation adjustments: accent text meets 4.5:1 against raised surfaces; the track uses L=0.570 so it also reaches 3:1 there. Production tray drawing is shared with the capture harness in `UI/TrayIconRenderer.cs`. Trailer colors now come from capture-generated `brand.json`.
Baseline: version 1.8.0, C# / .NET 10 / Windows Forms.
Prepared: 2026-10-29.

## 1. Recommendation

Replace the current stock palette with a small set of colors that each answer one question the user has about their display. A color that does not answer a question is neutral.

| Question | Color | Status today |
| --- | --- | --- |
| What is this surface, and what sits above it? | Neutral panel ramp, tinted toward the user's Windows accent hue | Generic gray-blue (`#202124` family) |
| What is selected or about to happen? | Windows accent | Already used; keep |
| Is the app saving power right now? | Green | Used for Saver; keep and tighten |
| Does something need attention? | Amber | Also used for "profile active" on the tray icon, which is not a warning |
| Did something fail or is this destructive? | Red | Fine; make it one family |
| How bright is the picture? | Warm light, only on brightness controls | Uses the accent, so brightness looks identical to refresh rate |

No framework, package, settings-schema or layout change. This is a token and usage pass over `UI/Theme.cs` and the places that pick colors.

## 2. What is wrong now (source audit)

Reviewed `UI/Theme.cs` and every `Theme.*` use in `UI/` and `TrayApp.cs`. The running app was not re-inspected for this document.

- **Neutrals are the common dark-mode default.** `Bg #202124`, `Surface #292B2F`, `SurfaceRaised #35383D` were picked by eye. Steps are uneven (the two surface steps are not equal in perceived lightness) and the hue is a flat blue-gray with no relationship to the accent.
- **Status colors are unrelated to each other.** Green `#72D491`, amber `#E3B341`, red `#FF9A94` / `#C0392B` have different perceived lightness and chroma, so one looks louder than the others for no reason.
- **Amber is overloaded.** `TrayApp.SetIcon` uses `Theme.Warn` when an app profile is active. A profile is the user's own rule, not a warning. The newer pause state has no color of its own.
- **Brightness and refresh rate share one color.** The brightness slider and the selected rate chip are both accent blue, so the Display page reads as one blue control surface.
- **Accent appears in 13 places** with no written rule about which of them are selection, focus or primary action.
- Hard-coded values outside `Theme`: `Color.White` for text on danger buttons (`PillButton`, `Theme.StyleButton`) and a `Color.FromArgb(40, tone)` chip tint (`StatusChip`). These are fine in principle but should come from tokens.

## 3. Color concept: the signal chain

HzSwitcher sits between the user and a physical panel. Color follows that chain:

1. **The panel is quiet.** Surfaces are neutral and only separate by lightness (elevation), never by hue.
2. **The user's choice is the accent.** Windows owns the accent, so the app uses it only for what the user picked or is about to do: the selected rate, focus, the primary button, active navigation.
3. **The app's own actions get their own hues**, and only when the app is acting on its own: green means it is saving power; amber means it needs a human.
4. **Light is warm.** Brightness is the one control about light itself, so its fill is a warm off-white. Hue shifts toward 85° (amber) at low chroma, which also keeps it clearly different from the amber warning, which is saturated.

Why these hues: green (eco) and red (stop/failure) are universal; amber sits between them as "caution", so the three form a familiar traffic-light order. The accent is deliberately outside that family so "your choice" is never confused with "system status".

## 4. Token system

Colors are defined in OKLCH (perceptually even lightness), then converted to sRGB at startup. Hex values below are for hue 262 (the fallback accent hue) and are illustrative; the neutral hue follows the Windows accent (section 5).

### Neutrals (hue = accent hue, chroma 0.010 to 0.014)

| Token | OKLCH L | Hex @262 | Role | Contrast vs Surface |
| --- | --- | --- | --- | --- |
| `Bg` | 0.215 | `#171A1E` | Window background, nav rail | 1.11 |
| `Surface` | 0.255 | `#202328` | Display panel, dialogs | 1.00 |
| `Raised` | 0.300 | `#2B2E34` | Buttons, inputs, chips | 1.16 |
| `RaisedHover` | 0.345 | `#363940` | Hover/press | 1.36 |
| `Border` | 0.385 | `#40444A` | Decorative dividers only | 1.61 |
| `InputBorder` | 0.620 | `#82868F` | Control boundaries (must be perceivable) | 4.32 |
| `Track` | 0.570 | `#737880` | Unfilled slider track, off toggle | 3.55 |
| `TextMuted` | 0.780 | `#B4B7BE` | Secondary text | 7.85 |
| `Text` | 0.950 | `#EDEEF2` | Primary text | 13.59 |

L steps of about 0.045 give even elevation; the current surfaces are uneven. Contrast figures were computed, not estimated. `Track` was raised to L=0.570 during implementation to clear 3:1 on `Raised` as well as `Surface` and `Bg`.

### Meaning colors (equal lightness, so none shouts)

| Token | OKLCH | Hex | Means | Used for | On Surface |
| --- | --- | --- | --- | --- | --- |
| `Accent` | Windows value, lightened to ≥ 4.5:1 on Raised | `#5A98F3` fallback | Your choice | Selected rate, focus ring, primary button, active nav, profile-active tray dot | 5.42 |
| `Saver` | 0.82 / 0.14 / 155 | `#71DF9C` | Power saved | Saver progress, tray icon while saver is active, "Saver active" line | 9.56 |
| `Warn` | 0.82 / 0.14 / 85 | `#EEBC4A` | Needs a human | Software-dimming caveat, restore needs attention, paused automation | 8.95 |
| `DangerText` | 0.78 / 0.13 / 25 | `#FF958D` | Failure | Inline errors, rate-change failure | 7.46 |
| `Danger` (fill) | 0.52 / 0.17 / 27 | `#B6322D` | Destructive action | Unpin all, destructive buttons (white text 6.03:1) | n/a |
| `Light` | 0.88 / 0.07 / 85 | `#EDD5A3` | Brightness level | Brightness slider fill and thumb, brightness percentage | 10.99 |

Rule for the family: green, amber and red text colors sit within 0.04 L of each other, so status reads by hue, not by one being brighter.

## 5. Approved decisions

1. **Tint neutrals with the Windows accent hue (recommended)** or keep a fixed hue. Tinting means a red-accent user gets a faintly warm-black app and a blue-accent user a faintly cool one, with similar contrast; WCAG luminance also varies with hue, so each pairing is tested. The cost is one OKLCH helper in `Theme` and recalculating neutrals when the accent changes (the accent-change event already exists).
2. **Warm brightness fill (recommended)** or keep accent. Warm separates "light" from "rate" at a glance. Risk: cream next to amber warnings. Mitigation is chroma: `Light` is 0.07, `Warn` is 0.14, and warnings always carry text.
3. **Pause color:** amber with a "Paused" label (recommended) or neutral muted. Pause is intentional but needs resuming, which is exactly what amber says.

## 6. Where each color is used

| Element | Today | Proposed |
| --- | --- | --- |
| Selected rate chip | Accent fill | Accent fill, check mark kept (state is not color-only) |
| Preset buttons | `SurfaceRaised` | `Raised`; never accent, since presets are actions |
| Brightness slider fill / thumb / value | Accent | `Light` |
| Hardware vs software brightness | Text label | Same, plus `Warn` only on the software-dimming caveat line |
| Saver progress bar | Accent normally, Saver green during saver | Accent while counting down, `Saver` once active |
| Tray icon dot: saver active | Green | `Saver` |
| Tray icon dot: app profile active | Amber | `Accent` |
| Tray icon dot: automation paused | None | `Warn` |
| Nav rail active marker | Accent | Accent |
| Toggles | Accent on | Accent on, `Track` off, with thumb position as the non-color cue |
| Destructive buttons | `Danger` fill, hard-coded white text | `Danger` fill, `ReadableText(Danger)` |
| Inline errors | `DangerText` | Same token, new value |
| Diagnostics report | Raised block, default text | `Raised` block; failures in `DangerText` with a leading word, not just color |
| Menus and pin menu | Surface / Raised / Accent hover | Same roles, new values |

## 7. Accessibility and color blindness

- Normal text ≥ 4.5:1, essential control boundaries and focus ≥ 3:1, as before. The existing contrast test is tightened, see section 9.
- Every color-coded state keeps a second cue: check mark on the selected rate, text label on saver / paused / software dimming, icon shape on the tray dot (ring for paused, filled for the others).
- Green, amber and red are not the only way to tell saver, paused and failure apart; verify with deuteranopia and protanopia simulation on screenshots.
- High contrast: all tokens already switch to system colors. The new tokens (`Light`, `RaisedHover`) must map to `SystemColors.Highlight` / `ButtonFace` there.
- The app stays dark in all non-high-contrast cases.

## 8. Implementation map

| File | Change |
| --- | --- |
| `UI/Theme.cs` | Add an OKLCH → sRGB helper. Define neutrals from the accent hue and fixed L/C values; add `Light`, `RaisedHover`. Replace hex literals for `Saver`, `Warn`, `Danger`, `DangerText`. Recompute neutrals inside the existing `AccentChanged` path. Keep the high-contrast branches. |
| `UI/Controls/ThemedSlider.cs` | Add a fill-color property; Display passes `Theme.Light` for brightness. Default stays `Accent`. |
| `UI/Controls/PillButton.cs`, `Theme.StyleButton` | Use `Theme.ReadableText(Danger)` instead of `Color.White`. |
| `UI/Controls/StatusChip.cs` | Tint from the token instead of a fixed alpha over an arbitrary tone. |
| `UI/MainForm.cs` | Brightness controls use `Light`; saver bar follows section 6. |
| `TrayApp.cs` (`SetIcon`) | Profile active → `Accent`, paused → `Warn` ring, saver → `Saver`. Check the dot at 16 px and 32 px. |
| `UI/TrayIconRenderer.cs` | Shared production bitmap renderer used by the tray, pixel tests, and offscreen capture. |
| `UI/ThemedMenuRenderer.cs`, `UI/WindowPinMenu.cs` | Pick up new neutrals; no logic change. |
| `tests/HzSwitcher.Tests/UiTests.cs` | Contrast assertions per token pair; neutral lightness steps; accent-hue tint stays within chroma limits. |
| `README.md`, poster, trailer | Re-capture screenshots and the 55 s trailer after the change; the poster currently shows the old palette. |

## 9. Delivery sequence after approval

1. **Tokens:** add the OKLCH helper and new token values behind the existing property names, so every control updates without edits. Build and run tests.
2. **Meaning pass:** apply section 6 (slider fill, tray states, danger text color, pause color).
3. **Verification:** screenshot every page, dialog, menu and the tray at 100% and 150% DPI, with accent set to blue, red, yellow and very dark. Run color-blindness simulation. Run the contrast tests. Tighten the small accent-label assertion from 3:1 to 4.5:1 where text is normal size.
4. **Docs and media:** update README and CHANGELOG, re-capture demo screens, re-render poster and trailer.

Each step leaves the app usable. Display, saver, profile and brightness logic are untouched.

## 10. Acceptance criteria

- Every non-neutral color in the UI traces to a row in section 4 and a meaning in section 6.
- Neutral steps are visually even; `Surface` vs `Raised` and `Raised` vs `RaisedHover` are distinguishable without borders.
- Brightness and refresh-rate controls are distinguishable at a glance in a grayscale screenshot (position and labels) and in color (warm vs accent).
- Amber appears only for attention states. The tray profile dot is no longer amber.
- Contrast: text ≥ 4.5:1, boundaries and focus ≥ 3:1 for every state, including hover and disabled, with a very dark and a very light Windows accent.
- High contrast, both at launch and while open, still uses system colors.
- No state is communicated by hue alone.

## 11. Risks and limits

- Windows owns the accent, so the "designed" accent cannot be fixed. Tinting neutrals toward it keeps the palette coherent for any choice, but extreme accents (pure yellow, very dark navy) need the screenshot pass in step 3.
- Small changes in neutral lightness shift every contrast pair; the tests, not eyeballing, are the guard.
- Perceived color depends on the user's panel (that is the product's subject). Values are verified numerically here, not on physical monitors.
- The warm brightness fill is a judgement call; it is a one-line revert if it reads poorly.

## 12. Implementation verification

- `dotnet test tests/HzSwitcher.Tests --no-restore --verbosity minimal`: 148 passed, none failed or skipped.
- `dotnet build -c Release --no-restore --verbosity minimal`: passed with no warnings or errors.
- Added known-value OKLCH conversion checks, extreme-accent contrast and neutral-ramp checks, semantic-text/tint contrast checks, and 16/32 px tray marker pixel checks.
- `python artifacts/trailer-55s/project/capture/capture.py --qa`: 152 production-control captures across blue, red, yellow, and near-black accents at 100% and 150% layout scales. Includes all four main pages, software dimming, paused states, five editors, menus, and tray markers. Diagnostics was also recaptured for the trailer.
- Reviewed the capture matrix, tray markers, and linear-sRGB deuteranopia/protanopia simulations. Local QA files are under `artifacts/trailer-55s/qa/color-system/`.
- Refreshed the production screenshot assets, capture contact sheet, README poster, and both 55-second trailers. `npm run check` passed. Both exports passed complete-stream FFmpeg decoding and resolution/frame-rate checks; video sample tables confirm 1,650 frames each. Trimmed AAC padding to retain a 55.00-second container without re-encoding the video.
- The diagnostics report stays copyable plain text, including explicit failure descriptions; refresh/copy errors use the existing red error label.
- Live Windows high-contrast switching, physical monitor DPI changes, and actual hardware behavior were not exercised. Captures use isolated simulated device state; no display settings were changed. No commit or push was made.

## 13. Local release packaging

- Published the current source as the self-contained, compressed single-file Windows x64 release at `artifacts/1.8.0/HzSwitcher.exe`.
- Recompiled `artifacts/installer/HzSwitcher-Setup-1.8.0.exe` with the existing Inno Setup script and the refreshed release executable.
- Verified the portable executable's x64 PE header and file version 1.8.0.0. Generated and rechecked SHA-256 sidecars for both executables.
- Corrected the README publish command to target `artifacts/1.8.0`, matching the installer source path. The installer was built locally; installation and live desktop-setting changes were not performed.

## 14. Desktop layout correction

- Reproduced the reported failure in the running desktop app: AutoSize shrank the main surface, clipped headings, and collapsed the brightness slider. Earlier capture-only minimum widths masked this problem; those images were insufficient layout verification.
- `LayoutStack` now constrains AutoSize children to the available width, including after scrollbar changes, while preserving fixed-size control heights. Detection lists keep their multiline height, and dialog introductions explicitly wrap to the available width.
- Removed all capture-only width overrides. Added `capture.py --desktop-qa` for focused layout checks. The final run produced 38 captures at 100% and 150% layout scales, covering all four pages, paused/software states, five editors, menus, and tray markers without width overrides.
- Verified the running Windows app's Display, Automation, Shortcuts, General, profile editor, and shortcut editor. Rechecked the final Detection settings dialog on the desktop to confirm visible multiline fields and accessible Save/Cancel actions. No settings edits were saved.
- All 152 tests passed, including regressions for shrinking/growing nested AutoSize containers, slider width, multiline field height, and wrapped editor instructions. Rebuilt the self-contained release and installer, and regenerated/verified both SHA-256 sidecars.
- Updated and restarted `C:\HzSwitcher\HzSwitcher.exe`; its hash matches the rebuilt portable release. The previous binary is preserved as `C:\HzSwitcher\HzSwitcher.before-layout-fix-20261029-063025.bak`. No commit or push was made. Physical DPI switching and live high-contrast changes remain untested.
