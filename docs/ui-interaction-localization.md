# UI, Interaction, and Localization Architecture

This document summarizes the HUD layout, multi-modal dispatch controls, bilingual localization pipeline, and accessibility verification tools used in **Campus Rush** (SWE305).

## 1. UGUI / TextMeshPro HUD Design

The dispatch interface is built procedurally on Unity UGUI (`CanvasKit.cs`, `DispatchHud.cs`, `DispatchMenu.cs`) using TextMeshPro (`UiFontProvider.cs`) so that both English and Simplified Chinese glyphs render cleanly without clipping or bitmap blur.

- **Dark glass surfaces**: HUD cards, urgent order rows, route previews, and modal panels sit on a dark slate glass base (`RGB(18, 25, 34)`). Keeping the background luminance low (`L ≈ 0.0094`) lets bright delivery routes, pickup badges, and countdown badges stand out over the sunlit campus map.
- **Safe-area framing**: `DispatchAccessibility.ComputeSafeHudRect(width, height, marginPx)` computes a consistent inset bounding box (default `16px` margin, clamped safely on narrow viewports) so corner controls and status pills do not collide with window edges or mobile browser chrome.
- **Clear visual hierarchy**: Gold chevrons indicate outbound delivery legs, lavender dotted lines show the return trip, and rider dock cards display live load (`0/1`, `1/2`), status, and estimated arrival margin before the player commits a dispatch.

## 2. Three Interaction Modes + WebGL Mobile Touch

Campus Rush supports three desktop dispatch workflows plus a dedicated mobile WebGL companion layer, all routing into the same `DispatchSimulation` state:

1. **Point-and-click selection**: Players click an Urgent Orders row or open a gold pickup badge, pick up to two orders, compare rider cards, and click **Send** (or click a crossing/staging control in Level 3).
2. **Drag / slingshot batching (`DispatchGesture.cs`)**: Dragging from an order bubble or idle rider sweeps across up to two pending bubbles and target roofs (`Slingshot.Collect` / `Visit`), showing a live ETA preview pill above the cursor and launching on release. Right-click cancels an active stroke.
3. **Full 12-order keyboard dispatch (`DispatchKeys.cs`, `Dispatch.cs`)**: Every core shift action is reachable without touching the mouse, including 12-order Endless Rush waves:
   - `1-9`, `0`, `-`, `+` (and Numpad equivalents): Toggle pending orders #1–#12
   - `Q`: Cycle active pickup hubs
   - `Tab`: Cycle active courier
   - `R`: Swap drop-off stop order for paired deliveries
   - `Space`: Start shift or send selected dispatch
   - `Left Shift`: Trigger courier dash boost
   - `F`: Toggle Focus slow-motion (`0.35x`)
   - `M`: Toggle sector / campus overview camera
   - `?` (`/`): Open or close the Field Guide
   - `Esc`: Pause shift or step back in menus
   - `Z` / `X` / `C`: Select Endless / Arcade perk draft cards
4. **WebGL mobile touch controls (`DispatchTouch.cs`)**: On mobile browsers, `DispatchTouch` serializes the active screen state (`TouchFrame`) to the HTML overlay via `CampusTouchShow` and polls revision-guarded commands (`CampusTouchPoll` / `CampusTouchPoint`), ensuring touch taps never leak across menu transitions.

## 3. EN / ZH Dual-Mirror Localization Pipeline

All user-facing text is stored in a single JSON catalog with parallel `en` and `zh` arrays:

- **Source of truth**: `Assets/Data/Localization_EN_ZH.json`
- **Runtime mirror**: `Assets/Resources/Localization_EN_ZH.json`
- **Automatic sync**: `Assets/Scripts/Editor/LocalizationBake.cs` (`AssetPostprocessor`) copies the source file to `Assets/Resources/` whenever `Assets/Data/Localization_EN_ZH.json` is reimported in Unity.
- **Runtime lookup**: `Assets/Scripts/UI/Localization.cs` loads the `Resources` `TextAsset` once, indexes both tables into ordinal dictionaries, persists the active language via `PlayerPrefs` (`dispatch.language`), and formats interpolated strings through `Localization.Format(FormattableString)`.

Because `string.Format` uses indexed placeholders such as `{0}`, `{1:0.0}`, and `{2:+0.0;-0.0;0}`, any mismatch in placeholder indices or unbalanced braces between English and Chinese will throw a `FormatException` at runtime.

## 4. WCAG 2.1 Contrast Standards & Audit Workflow

`Assets/Scripts/UI/DispatchAccessibility.cs` implements the WCAG 2.1 relative luminance and contrast ratio formulas:

- Linearized sRGB channel: `c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055)^2.4`
- Relative luminance: `L = 0.2126 R + 0.7152 G + 0.0722 B`
- Contrast ratio: `(L_lighter + 0.05) / (L_darker + 0.05)`
- Thresholds: `>= 4.5:1` for normal body text (`AA`) and `>= 3.0:1` for large text.

`DispatchAccessibility.GetStatusColor(tone, highContrast: true)` provides a colorblind-friendly status palette (`OnTime`, `Tight`, `Late`, `BridgeWarning`) tuned so every tone exceeds `4.5:1` contrast against the dark glass HUD background `(18, 25, 34, 255)`.

### Running the Audit Tools

- **Inside Unity Editor**: Select **Campus Rush > Audit Localization & UI Contrast** (`Assets/Scripts/Editor/LocalizationAuditTool.cs`). It checks byte-identical EN/ZH mirrors, key parity, placeholder index parity, all four high-contrast status tones against WCAG AA, shortcut table integrity, and safe HUD rect computation.
- **From the command line / CI**:

```bash
python3 Tools/check_localization_placeholders.py --strict
python3 Tools/check_localization_placeholders.py --markdown
```

The CLI script validates the mirror, keys, brace balance, and placeholder index sets, and prints ZH/EN length-ratio statistics (flagging long Chinese translations as informational warnings without breaking `--strict` unless structural errors exist).
