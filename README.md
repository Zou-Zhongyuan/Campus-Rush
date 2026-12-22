# Campus Rush v3.3 · XMUM Campus Edition

A real-time 2D campus food delivery dispatch game set across Xiamen University Malaysia (XMUM), pairing route-planning strategy with an arcade Dash, Coffee, Fever, and Perk layer.

**English** | [简体中文](README.zh-CN.md)

| Property | Details |
| --- | --- |
| **Version** | `v3.3.0` |
| **Engine** | `Unity 2022.3.62f3` |
| **Release Platforms** | `macOS` / `Windows x64` (plus `WebGL` build target) |
| **Languages** | `English` / `简体中文` |
| **Course** | `SWE305 · Xiamen University Malaysia (XMUM)` |

---

## Overview & What's New in v3.3

In **Campus Rush**, you act as the campus dispatcher—not an individual rider. You read incoming canteen orders, match capacities and speeds across your courier crew, plan single or multi-stop routes around campus bottlenecks, and commit before deadlines erode your margin.

**Highlights in v3.3 · XMUM Campus Edition:**
- **Modular XMUM campus** — All five scenes share the team’s original `full-campus.png` illustration, separated into transparent sprites and assembled as five layers of linked Unity prefabs.
- **Daytime & Dusk Lighting:** Daytime shifts open in bright sunlight, while **Dinner Peak** and **Endless Rush** shift to dusk with warm entrance lights and glowing bridge lanterns.
- **Bilingual UGUI / TMP HUD:** Full runtime English and Simplified Chinese interface powered by local OS fonts and dynamic TextMesh Pro atlases.
- **Slingshot & Drag Batch Planning:** Dispatch with click-to-select orders and explicit Send confirmation, drag-and-sweep multi-order batch routes, or full keyboard shortcuts with live ETA and deadline-margin previews.
- **Arcade Dispatch Layer:** Adds **Dash**, **Coffee**, **Golden Fever**, and a **Perk Draft** system with piecewise-exact speed integration shared between live movement and route previews.
- **Procedural CC0 Audio Bank:** 4 music tracks and 20 sound cues synthesized deterministically in Python with SHA-256 build verification.
- **Automated Verification & Capture QA Pipeline:** Editor regression verification and a graphical capture player that audits layout bounds, text overflow, gestures, traffic collisions, and bilingual results at 16:10 and 16:9.

---

## Play Now

### Local desktop builds (`v3.3.0`)

- **macOS** — Open `Builds/Mac/CampusRush_v3.app`.
- **Windows x64** — Extract the complete Windows folder and launch `CampusRush.exe`. Keep the data folder, Mono runtime and DLLs alongside the executable.

### Run in Unity Editor

1. Open this project in **Unity `2022.3.62f3`**.
2. Load [`Assets/Scenes/MainMenu.unity`](Assets/Scenes/MainMenu.unity) and enter **Play Mode**.
3. Select **Start campaign**, open **Dormitory Run**, and start the shift.
4. The clock waits for your first dispatch in the introductory shift. Try sending **Naiwa** to **D5** first, then drag **Lulu** through both **D1** bubbles.

---

## Explore the XMUM Campus

All five scenes share one XMUM campus layout. **Dormitory Run** opens at the **D6** dining hall rotunda, and **Lunch Rush** follows the south academic crescent from **ACC** (Academic Conference Centre) to **A3**. **Dinner Peak** and **Endless Rush** open at dusk with warm entrance lights and bridge lanterns.

- **South Avenue & Academic Crescent:** The **south entrance** faces **A3** across the south avenue, with **A1**, **A2**, **A4**, and **A5** curving along either side and **ACC** anchoring the west end.
- **Furong Lake** — The lakeside café terrace extends into the bay below LY3. Follow the path west to the red pavilion in the woods.
- **Crimson Bridge & East Campus:** The **crimson bridge** spans the narrow waist of Furong Lake. East of the bridge, the **D1–D5** dormitories surround the round **D6** dining hall, while **B1** sits north of the **sports courts and running track** beside the tree-lined boulevard.
- **Map & HUD Overlays:**
  - **Gold shift pads** mark the active delivery stops available in your current shift.
  - Press **`M`** to toggle between your sector view and the **full-campus map** overview.
  - On the full map, **order cards** line the margin nearest their pickup district, and **warm canteen badges** show how many orders are waiting at each hub.
  - Hovering over an order card highlights its **pickup in mint** and its **destination in gold**.

---

## Controls & Dispatch Mechanics

### Mouse & Keyboard Controls

| Action | Mouse or Keyboard |
| --- | --- |
| **Select and send** | Click a bubble to select or deselect it. Choose a rider, add a second order if capacity allows, then click **Send** or press `Space`. |
| **Plan a batch** | Drag from a rider, a dock card, or a food bubble. Sweep through orders, then visit their buildings in delivery order. Release to send. **Right-click** cancels. |
| **Keyboard dispatch** | `1–9` select/deselect orders 1–9, `0` selects order 10, `Q` cycles the next pickup stop, `Tab` cycles riders, `R` swaps stop order, `Space` sends. |
| **Dash boost** | Click a moving rider, click the **Dash** button, or press `Left Shift` (the selected rider takes priority). |
| **Focus, map & menus** | `F` toggles **Focus** (35% game speed), `M` toggles full-campus map view, `?` opens help, `Esc` pauses. |
| **Perk draft** | Click a supply card or press `Z`, `X`, or `C`. Time slows to **8%** speed while drafting. |

### Route Preview & Tactical Decisions

- **Live Route Preview:** Before you commit, the route preview displays delivery order, remaining travel time, tightest deadline margin, and projected base fees.
- **Payout & Late Orders:** On-time deliveries pay full base fees; **late orders pay half**; undelivered orders pay RM0. Consecutive on-time deliveries build a streak (+RM1 per drop from the second consecutive on-time delivery), while late or missed orders break the streak.
- **Automatic Return & Redirects:** Empty couriers return automatically to the nearest canteen and can be redirected cleanly at the next road junction without losing progress.
- **Focus Mode:** Pressing `F` slows shift time to **35%** (12 s budget, recharging gradually while off and gaining +2 s per on-time delivery).
- **Dinner Peak Strategy:** Stage an idle rider ahead of time at another hub (**B1** or **LY3**), and compare the **crimson bridge** (slowed to 35% speed during the 56–78 s rush) against the **south road** when dispatching the solo **LY3 → ACC** order.

---

## Shifts, Couriers & Arcade Systems

### Shifts & Reference Totals

| Mode | Shift | Time Limit | Orders | 1 / 2 / 3 Star Base Revenue | Reference Full Payout | Primary Tactical Focus |
| --- | --- | --- | --- | --- | --- | --- |
| Campaign | **1 · Dormitory Run** | 92 s | 8 | RM30 / 42 / 50 | RM50 | Batch same-hostel orders with Lulu. |
| Campaign | **2 · Lunch Rush** | 96 s | 7 | RM46 / 62 / 74 | RM76 | Sequence A1 and A2 stops around class dismissal (28–48 s). |
| Campaign | **3 · Dinner Peak** | 150 s | 10 | RM48 / 64 / 76 | RM80 | Coordinate three couriers around bridge traffic (56–78 s). |
| Special | **S1 · Hostel move-in** | 86 s | 6 | RM26 / 35 / 44 | RM44 | Pair D1 orders while reserving Naiwa for longer D5 runs. |
| Special | **S2 · Exam lunch** | 88 s | 6 | RM26 / 35 / 44 | RM44 | Compare stop sequences as urgent academic blocks shift between waves. |
| Endless | **Endless Rush** | Wave-scaled | Dynamic | Seeded run (3-strike limit) | — | Survive escalating seeded waves; ends on the 3rd late or missed order. |

- **Special Dispatches** keep records separate from the campaign.
- **Endless Rush** generates deterministic waves from your chosen seed. Total revenue spans the entire run, while delivery counts and the results timeline cover the final wave.

### Couriers

| Courier | Role | Capacity | Base Speed | Special Traits |
| --- | --- | --- | --- | --- |
| **Naiwa** | Express | 1 parcel | `1.8×` | Reduced crowd delay during Lunch Rush class dismissal (`0.78×` vs. `0.55×`). |
| **Lulu** | Cargo / Batch | 2 parcels | `1.0×` | Earns a **+RM2** bonus for paired on-time deliveries to the same stop. |
| **Feidudu** | Dinner Relief *(Dinner Peak & Endless)* | 2 parcels | `1.25×` | **+25%** faster empty returns and steadier lake bridge speed (`0.45×` vs. `0.35×`). |

### Arcade Systems

- **Dash:** Grants **2.1× speed** and **traffic immunity** for **1.8 s** on a **7 s cooldown**. Clearing traffic while dashing earns **RM1** per clear.
- **Coffee:** Immediately resets the rider's Dash cooldown and charges the Fever meter by **25%**.
- **Fever & Golden Fever:** On-time deliveries add **20%** charge, or **30% + RM3** for a **clutch delivery** (<3 s remaining). Late or missed orders reset Fever charge and break the streak. Reaching 100% triggers **10 s of Golden Fever** (**1.55× speed**, **half Dash cooldowns**, and **double tips**). Only base fees count toward star ratings.
- **Perks & Repeatable Supply Cards:** Earning the first two stars in a shift—and completing each Endless wave—opens a 3-card Perk draft (`Motor`, `Thermal`, `Airhorn`, `Espresso`, `Vip`, `Shortcut`). Once all permanent upgrades are acquired, repeatable supply cards grant immediate consumable benefits without infinitely stacking speed.
- **Settings, Accessibility & Review:** Includes **English / 简体中文** language switching, independent **Music** and **Effects** volume sliders, **Reduced Motion**, **Demo Mode** unlocks (which never overwrite personal career records), a **confirmed career reset**, and a **clickable results timeline** showing waiting, pickup, and delivery splits against deadlines and personal bests.

---

## Architecture & Project Structure

```text
CampusRush_v2/
├── Assets/
│   ├── Animations/          # RiderUnit & Pedestrian AnimatorControllers (Idle/Move/Dash)
│   ├── Data/                # ShiftsConfig.json, OrderSchedule.csv, Localization_EN_ZH.json
│   ├── Prefabs/             # Campus/, RiderUnit, RouteLine, DeliveryBurstFX
│   ├── Resources/           # Baked runtime audio (24 WAVs), UI and courier sprites, shaders, localization mirror
│   ├── Scenes/              # MainMenu, Level1_DormitoryRun, Level2_LunchRush, Level3_DinnerPeak, EndlessRush
│   ├── Scripts/
│   │   ├── Audio/           # Procedural music & SFX mixing
│   │   ├── Core/            # DispatchSimulation, ArcadeDirector, ShiftData, Slingshot
│   │   ├── Editor/          # BuildGame, CreateScenes, CampusPrefabs & art/verification tools
│   │   ├── Levels/          # EndlessController & wave generation
│   │   ├── UI/              # CanvasKit, DispatchGesture, DispatchKeys, DispatchCredits, DispatchCapture, UiFontProvider
│   │   └── World2D/         # CampusTerrain, CampusGridMapper, RoadContact
│   ├── Sprites/             # Kenney Tiny City tilemap_packed.png & License.txt
│   ├── Art/Campus/          # Buildings, Landmarks, Decor, Ground and Placement.json
│   └── ASSET_CREDITS.md     # Full asset & licence register
├── ProjectSettings/         # Unity 2022.3.62f3 project & player settings
├── Tools/                   # generate_shift_audio.py & shift_audio.sha256
├── README.md
└── README.zh-CN.md
```

### Module Implementation Walkthrough

| Area | Implementation |
| --- | --- |
| **Simulation** | [`DispatchSimulation.cs`](Assets/Scripts/Core/DispatchSimulation.cs) computes road graphs, arrivals, deadlines, payouts, and receipts (with arcade mode defaulting off for deterministic reference checks). [`ArcadeDirector.cs`](Assets/Scripts/Core/ArcadeDirector.cs) integrates piecewise-constant speed intervals identically for route previews and live rider movement. |
| **Levels & Progression** | [`ShiftData.cs`](Assets/Scripts/Core/ShiftData.cs) loads [`ShiftsConfig.json`](Assets/Data/ShiftsConfig.json) and [`OrderSchedule.csv`](Assets/Data/OrderSchedule.csv). [`EndlessController.cs`](Assets/Scripts/Levels/EndlessController.cs) generates seeded Endless waves. |
| **2D world** | [CampusTerrain](Assets/Scripts/World2D/CampusTerrain.cs) holds references to scene objects. [CampusBuilding](Assets/Scripts/World2D/CampusBuilding.cs) uses renderer bounds for labels and gestures. Delivery feedback scales the building from its foundation. Reduced Motion freezes the two lake highlights. [RoadContact](Assets/Scripts/World2D/RoadContact.cs) handles traffic triggers. |
| **Input & UI** | [`DispatchGesture.cs`](Assets/Scripts/UI/DispatchGesture.cs) samples pointer drag segments, [`Slingshot.cs`](Assets/Scripts/Core/Slingshot.cs) ranks drop order, and [`DispatchKeys.cs`](Assets/Scripts/UI/DispatchKeys.cs) handles keyboard shortcuts. [`CanvasKit.cs`](Assets/Scripts/UI/CanvasKit.cs) builds UGUI screens and binds live HUD fields. [`UiFontProvider.cs`](Assets/Scripts/UI/UiFontProvider.cs) renders via local OS fonts and dynamic TMP atlases (install a Simplified Chinese OS font for Chinese glyphs). |
| **Audio, Build & QA** | [`DispatchAudio.cs`](Assets/Scripts/Audio/DispatchAudio.cs) mixes tracks and cues. [`CreateScenes.cs`](Assets/Scripts/Editor/CreateScenes.cs) builds scenes and runs editor regression suites. [`BuildGame.cs`](Assets/Scripts/Editor/BuildGame.cs) packages release and capture players, and [`DispatchCapture.cs`](Assets/Scripts/UI/DispatchCapture.cs) executes automated UI/gameplay capture checks only in capture builds. |

---

## Deterministic Art, Audio & Reproduction

- **Procedural Audio (`24 WAVs`):** All 4 music loops and 20 SFX cues are synthesized without external recordings. With NumPy installed, run:
  ```sh
  python3 Tools/generate_shift_audio.py
  ```
  This regenerates all 24 WAVs and updates [`Tools/shift_audio.sha256`](Tools/shift_audio.sha256). Every build verifies these SHA-256 checksums.
- **Inspect the campus before Play** — Open any scene and expand `Campus`. The five groups are `0_GroundAndLake`, `1_RoadsAndBridge`, `2_Buildings`, `3_DecorAndTrees` and `4_LightingAndAtmosphere`. Select or hide `Building_A3` to inspect the underlying lawn and plaza. Hide the bridge independently to see the restored lake. The [64 PNGs](Assets/Art/Campus) include the gold pad adapted from the earlier team asset. The [65 prefabs](Assets/Prefabs/Campus) also include a lantern using the existing UI glow.
- **Registration** — [Placement.json](Assets/Art/Campus/Placement.json) records half-open crop bounds in the 1448 × 1086 source, measured from the top left. A bottom-center pivot maps to `((ax - 720) / 18, (546 - ay) / 21)`. At 18 PPU the Y scale is `18/21`. The pad has its own 64 × 64 source and is centered on each active stop. [CampusGridMapper](Assets/Scripts/World2D/CampusGridMapper.cs) binds display paths after travel times are computed.
- **Editing and rebuilding** — Scenes are ready to play. [CampusPrefabs](Assets/Scripts/Editor/CampusPrefabs.cs) imports static PNGs, creates prefab assets and saves linked instances through **Campus Rush > Create playable scenes**. This rewrites the prefab library and all five scenes. Commit manual changes first and update placement data to carry layout changes through a rebuild. Edit [localization](Assets/Data/Localization_EN_ZH.json) in Data. Unity mirrors the text into Resources on import.

---

## Verify, Capture QA & Release Builds

Close the Unity Editor before running batchmode commands from the project root on macOS:

```sh
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity

# 1. Reassemble the five scenes from static sprites and prefab placements
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Run -logFile -

# 2. Run the full Editor verification suite
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Verify -logFile -

# 3. Build the macOS Capture QA player
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -campusCaptureBuild -logFile -

# 4. Run graphical Capture QA at 1280x800 (16:10)
CAMPUS_SHOTS="$PWD/Builds/ReportScreenshots" \
  Builds/Capture/Mac/CampusRush_v3.app/Contents/MacOS/* -campusCapture \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$PWD/Builds/report-player.log"

# 5. Optional: repeat Capture QA at 1280x720 (16:9)
CAMPUS_SHOTS="$PWD/Builds/ReportScreenshots-16x9" \
  Builds/Capture/Mac/CampusRush_v3.app/Contents/MacOS/* -campusCapture \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$PWD/Builds/report-player-16x9.log"

# 6. Build release players (mac, windows, or webgl)
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget windows -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget webgl -logFile -
```

### QA Invariants & Output Folders

- **Editor Verification (`CreateScenes.Verify`):** Validates all 5 enabled scenes, zero missing prefab scripts, 132 sliced Tiny City sprites, Rider/Pedestrian `Idle/Move/Dash` animation graphs, font glyphs, bilingual key parity, demo/career reset isolation, SHA-256 checksums for all 24 audio clips, RGBA imports, prefab links, colliders, pad counts, sprite registration and water/deck alpha, edge costs, bridge centerline, dry walking paths, seeded Endless waves, arcade timing, and exact reference shift totals (**RM50**, **RM76**, **RM80** for campaign; **RM44** each for S1 and S2).
- **Capture Player (`-campusCapture`):** Requires a graphical session and runs under an isolated career prefix. It audits text overflow, card bounds, canteen counts, and badge clearance, exercises a swipe dispatch and a traffic collision, and exits cleanly via **Quit** while logging `CAMPUS_CAPTURE_COMPLETE`. Generated screenshots cover both sector overviews, hover highlights, bilingual Endless results, `campus-plan.png` (clean daytime map at 1:1 source-to-screen pixels), and `endless-layout-test.png` (seeded 12-order wave).
- **Build Outputs (gitignored):** Release builds write to `Builds/Mac/CampusRush_v3.app`, `Builds/Windows/CampusRush.exe`, and `Builds/WebGL` (automatically stripping Unity's debug and backup folders). Capture builds write to `Builds/Capture`.

---

## Credits, Licences & Course Context

Developed for **SWE305 Game Design and Development · Xiamen University Malaysia (2026)**.

### Team Contributions

| Role | Member | Student ID | GitHub | Assigned Scope |
| --- | --- | --- | --- | --- |
| **1** | **Zou Zhongyuan** | SWE2409076 | [@Zou-Zhongyuan](https://github.com/Zou-Zhongyuan) | Lead · Architecture and dispatch simulation |
| **2** | **Liu Bowen** | SWE2409034 | [@swe2409034](https://github.com/swe2409034) | Level design and dynamic events |
| **3** | **Li Hao** | SWE2409023 | [@Polpo-SmartLi](https://github.com/Polpo-SmartLi) | 2D world, art and animation |
| **4** | **Liu Tao** | SWE2409036 | [@NewAmorend](https://github.com/NewAmorend) | UI, interaction and localization |
| **5** | **Li Haoxuan** | SWE2409024 | [@JADEBOI](https://github.com/JADEBOI) | Audio engineering and QA |

### Assets & Licences

- Full attribution register: [`Assets/ASSET_CREDITS.md`](Assets/ASSET_CREDITS.md)
- Third-party sprite pack: Kenney *Tiny City 1.0* (`CC0 1.0`) — see [`Assets/Sprites/KenneyTinyCity/License.txt`](Assets/Sprites/KenneyTinyCity/License.txt)
- Procedural music & SFX (`Tools/generate_shift_audio.py`): Dedicated to [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/)
- Campus geography and building naming reference the [XMUM Accommodation Services Guide](https://www.xmu.edu.my/campus-life/accommodation-services)
