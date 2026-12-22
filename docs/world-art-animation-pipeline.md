# 2D World, Art, and Animation Pipeline

This document summarizes the 2D campus layout, sprite asset pipeline, character animation controllers, shift lighting presets, and automated visual asset checks for **Campus Rush**.

## 1. XMUM 2D Campus Zones and Landmarks

The 2D campus diorama maps real Xiamen University Malaysia (XMUM) buildings onto the tile grid defined in `Assets/Scripts/World2D/CampusGridMapper.cs`. `CampusAtmosphereProfile.Landmarks` maintains a structured registry of 26 named locations aligned with `Assets/Data/Localization_EN_ZH.json`:

| Zone | Landmarks | Role in Gameplay |
| --- | --- | --- |
| Dormitory North-East | D1–D5 Hostel, D6 Dining | Level 1 and Challenge S1 delivery loop |
| LY Residential North-West | LY1–LY2 Hostel, LY3 Dining, LY4–LY9 Hostel | Level 3 northern dining and drop-off cluster |
| Central East | B1 Canteen | Level 3 eastern pickup hub connected to the south road |
| Academic South & South-West | A1–A5 Block, Academic Conference Centre (ACC) | Level 2, Challenge S2, and Level 3 southern drop-offs |
| Furong Lake Corridor | Crimson Bridge, Furong Lake, Lakeside Cafe, Red Pavilion | Visual landmark belt and Level 3 bridge bottleneck |

## 2. Sprite and Prefab Pipeline

Visual assets are split across four folders so tilemaps, UI badges, and runtime prefabs remain easy to inspect and credit:

- **`Assets/Sprites/KenneyTinyCity/`**: Contains `tilemap_packed.png` and `License.txt`, supplying the base tilemap sheet for roads and campus blocks.
- **`Assets/Resources/UiArt/`**: Stores HUD and order-card PNG icons (`Xmum.png`, `boba.png`, `bolt.png`, `burger.png`, `card.png`, `coffee.png`, `coin.png`, `glow.png`, `pill.png`, `rice.png`, `rim.png`, `ring.png`, `star.png`).
- **`Assets/Resources/CampusArt/`**: Holds lightweight world VFX sprites and materials (`particle-dot.png`, `ParticleDot.mat`).
- **`Assets/Prefabs/`**: Contains the three core world prefabs (`RiderUnit.prefab`, `RouteLine.prefab`, `DeliveryBurstFX.prefab`).
- **`Assets/ASSET_CREDITS.md`**: Tracks third-party attributions and licenses for the project.

## 3. Character Animation State Machines

Both `Assets/Animations/RiderUnit.controller` and `Assets/Animations/Pedestrian.controller` drive 2D motion with the same three states and two parameters (`Speed` and `Dashing`):

- **`Idle`** (`Idle.anim`): Default resting state when a courier waits at a pickup/staging node or a pedestrian pauses.
- **`Move`** (`Move.anim`): Standard travel cycle triggered when `Speed` rises above zero along campus roads.
- **`Dash`** (`Dash.anim`): High-tempo sprint animation activated when `Dashing` is true during active boosts or urgent dispatch legs.

## 4. Shift Lighting Moods and Reduced Motion

`Assets/Scripts/World2D/CampusAtmosphereProfile.cs` provides read-only lighting presets and building bounce curves across shifts:

- **MorningDaylight (`level <= 0`)**: Soft morning sky and warm ambient tint for Level 1 (Dormitory Run), with gold route lines and purple return lanes.
- **MiddayClear (`level == 1`)**: Bright midday contrast for Level 2 (Lunch Rush), minimal lantern glow (`0.05f`), and full water ripple speed (`1.0f`).
- **DuskLantern (`level >= 2`)**: Cooler dusk sky with warm lantern illumination (`0.85f`) for Level 3 (Dinner Peak) so gold routes and bridge congestion remain readable across Furong Lake.
- **Reduced Motion Support**: Passing `reducedMotion = true` forces `RippleSpeedMultiplier` to `0f` in `GetPreset` and returns a constant `1f` scale from `EvaluateBuildingBounce`, disabling lake ripples and building pop animations for accessibility.

## 5. Visual Asset Audit Workflow

Two checks verify prefab integrity, animation states, PNG headers, and `.meta` GUID hygiene:

1. **Unity Editor Menu**: Run `Campus Rush -> Inspect 2D World & Sprite Budgets` (`Assets/Scripts/Editor/WorldArtInspector.cs`). It checks all three required prefabs for missing scripts, verifies `Idle`/`Move`/`Dash` on both controllers, checks `tilemap_packed.png` and `UiArt` counts, and validates `CampusAtmosphereProfile` normal vs. reduced-motion outputs.
2. **Python CLI**: Run from any directory:
   ```bash
   python3 Tools/audit_visual_assets.py --strict
   python3 Tools/audit_visual_assets.py --markdown
   ```
   The CLI parses PNG `IHDR` headers using Python's `struct` module (no external dependencies), ensures every `.png`, `.prefab`, `.anim`, and `.controller` has a matching `.meta` with a unique 32-character lowercase hex GUID, and confirms `Assets/ASSET_CREDITS.md` is present.
