# Campus Rush v3.1.1 · XMUM

[Play Campus Rush in your browser](https://zou-zhongyuan.github.io/Campus-Rush/) with WebGL 2 on a phone, tablet or computer. Choose English or 简体中文 on the touch panel or in Settings. Progress is stored in this browser.

<p align="center">
  <a href="https://zou-zhongyuan.github.io/watch/campus-rush/">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="./docs/film/poster.jpg">
      <img src="./docs/film/preview.webp" alt="Campus Rush · 26-second project film. Select to play with sound." width="800">
    </picture>
  </a>
  <br>
  <a href="https://zou-zhongyuan.github.io/watch/campus-rush/"><strong>▶ Watch Campus Rush · 00:26</strong></a> &nbsp;·&nbsp; <a href="https://raw.githubusercontent.com/Zou-Zhongyuan/Campus-Rush/main/docs/film/campus-rush.mp4">MP4 · 1080p</a>
</p>

[Download for Windows x64 or macOS](https://github.com/Zou-Zhongyuan/Campus-Rush/releases/latest). Extract the whole archive before launching the game.

Open this project in Unity **2022.3.62f3**, load [MainMenu](Assets/Scenes/MainMenu.unity) and enter Play Mode. Select **Start campaign**, open Dormitory Run and start the shift. The first dispatch in the introductory shift waits for your input. Try sending Naiwa to D5 first, then drag Lulu through both D1 bubbles.

## Explore the campus

All five scenes share one XMUM map. Dormitory Run opens at the D6 rotunda and Lunch Rush follows the south academic crescent from ACC to A3. Gold pads mark the stops available in your shift. Press **M** to see the entire campus and press it again to return to your shift. Dinner Peak and Endless open at dusk with lit windows and bridge lanterns.

On the full map, order cards sit along the margin nearest their pickup district. A warm canteen badge shows how many orders are waiting there. Hover over a card to highlight its pickup in mint and its destination in gold.

The main gate faces A3 across the south avenue. A1, A2, A4 and A5 follow the crescent on either side. Look for the yellow duck on the lawn between A3 and Furong Lake. The café’s round terrace extends into the west bay below LY3, with the red pavilion farther west in the woods. The crimson bridge crosses the narrow part of the lake. East of the bridge, the D residences surround the round D6 dining hall. The courts and running track lie south of B1 beside the palm-lined boulevard.

## Touch controls

Portrait puts the controls below the campus. Landscape moves them beside the map. Use the expand icon for a distraction-free view and tap it again to restore the page.

- Tap **Start campaign**, **Dormitory Run**, then **Start shift**. Time waits for your first dispatch. Tap the D5 bubble to send a rider immediately.
- For a batch, drag one finger from Lulu through both D1 bubbles and release. Lifting outside the map or interrupting the drag cancels it.
- For precise selection, tap up to two order cards in the panel. Swipe the order row sideways to reach more orders. Tap a selected card again to remove it. The game suggests a rider. You can choose another, swap the delivery order, then tap **Send**.
- Select a moving rider to use **Dash**. **Focus**, **Map**, **Pause** and upgrades work from the same panel.

## Dispatch controls

| Action | Mouse or keyboard |
| --- | --- |
| Quick send | Click a food bubble for automatic rider selection. |
| Plan a batch | Drag from a rider, a dock card or a food bubble. Sweep through orders, then visit their buildings in delivery order. Release to send. Right-click cancels. |
| Keyboard dispatch | 1–9 and 0 toggle orders 1–10. Use - and = for orders 11 and 12 in Endless. The numeric keypad also works, with - and + for the last two. Q highlights the next pickup, Tab cycles riders, R swaps stops and Space sends. |
| Boost | Click a moving rider or the Dash button, or press Left Shift. The selected rider takes priority. |
| Plan ahead | F toggles Focus at 35% speed, M changes the map view, / or ? toggles help and Esc pauses. |
| Perks | Click a supply card or press Z, X or C. Time runs at 8% during a draft. |

The preview shows delivery order, remaining travel time, tightest deadline margin and projected base fees. Late orders pay half. Empty couriers return automatically and can redirect at a junction. For Dinner Peak, stage an idle rider at another hub or compare the bridge with the south road when planning the single LY3 to ACC delivery. ACC is the Academic Conference Centre.

| Shift | Time | Base revenue for 1 / 2 / 3 stars | Main decision |
| --- | --- | --- | --- |
| Dormitory Run | 92 s | RM30 / 42 / 50 | Batch same-hostel orders with Lulu. |
| Lunch Rush | 96 s | RM46 / 62 / 74 | Order A1 and A2 stops around class dismissal at 28–48 s. |
| Dinner Peak | 150 s | RM48 / 64 / 76 | Coordinate three couriers around bridge traffic at 56–78 s. |

Naiwa carries one order and moves at 1.8×. Lulu carries two and earns a bonus for same-stop batches. Dinner Peak and Endless add Feidudu with two slots, faster empty returns and better bridge speed. The two special dispatches have separate records. Endless generates waves from your seed and ends on the third late or missed order. Revenue covers the whole run. Delivery counts and the timeline cover the final wave.

Dash gives 2.1× speed and traffic immunity for 1.8 seconds with a seven-second cooldown. Hit traffic while dashing to earn RM1 per clear. Coffee resets the cooldown and charges Fever by 25%. On-time deliveries charge 20%, or 30% and RM3 when less than three seconds remain. Late and missed orders break the streak. Full charge gives ten seconds of Golden Fever with 1.55× speed, half Dash cooldowns and double tips. Base fees alone determine stars. The first two stars and each completed Endless wave offer perks. After all permanent upgrades are acquired, repeatable supply cards grant immediate benefits.

Settings includes English and Simplified Chinese, separate volume sliders, reduced motion, demo unlocks and a confirmed career reset. Demo runs cannot overwrite career records. Click any row on the results timeline to inspect waiting, pickup and delivery time against the deadline and saved best split.

## Team walkthrough

| Area | Implementation |
| --- | --- |
| Simulation | [DispatchSimulation](Assets/Scripts/Core/DispatchSimulation.cs) calculates routes, arrivals, deadlines and receipts. Arcade mode defaults off for reference checks. [ArcadeDirector](Assets/Scripts/Core/ArcadeDirector.cs) integrates speed intervals for both preview and live movement. |
| Levels and progression | [ShiftData](Assets/Scripts/Core/ShiftData.cs) reads [shift definitions](Assets/Data/ShiftsConfig.json) and [orders](Assets/Data/OrderSchedule.csv). [EndlessController](Assets/Scripts/Levels/EndlessController.cs) generates the seeded waves. |
| World | Each scene contains a Grid with five pre-painted Tilemaps, visible in Scene view before Play. [CampusTerrain](Assets/Scripts/World2D/CampusTerrain.cs) indexes the existing facades and ripples on load and paints only if the ground is empty. [CampusGridMapper](Assets/Scripts/World2D/CampusGridMapper.cs) replaces display paths after the original graph has been priced. Riders and pedestrians use the [animation controllers](Assets/Animations). [RoadContact](Assets/Scripts/World2D/RoadContact.cs) handles physics triggers. |
| Input and UI | [DispatchGesture](Assets/Scripts/UI/DispatchGesture.cs) samples pointer segments. [Slingshot](Assets/Scripts/Core/Slingshot.cs) ranks drops. [CanvasKit](Assets/Scripts/UI/CanvasKit.cs) builds the UGUI pages and binds their live fields. [UiFontProvider](Assets/Scripts/UI/UiFontProvider.cs) uses dynamic TMP atlases. Desktop builds rely on local OS fonts for Chinese. The web build includes a font subset. |
| Audio and testing | [DispatchAudio](Assets/Scripts/Audio/DispatchAudio.cs) mixes the score and cues. [CreateScenes](Assets/Scripts/Editor/CreateScenes.cs) checks assets and regression suites. [DispatchCapture](Assets/Scripts/UI/DispatchCapture.cs) runs only in a capture build. |

## Assets and reproduction

See the [asset register](Assets/ASSET_CREDITS.md) and [local Kenney licence](Assets/Sprites/KenneyTinyCity/License.txt). The score and cues are synthesized without external samples. Run `python3 Tools/generate_shift_audio.py` with NumPy installed to regenerate all 24 WAVs and their [SHA-256 manifest](Tools/shift_audio.sha256). Every build verifies those checksums. The project supplies its own TMP settings, line-breaking rules and SDF shader. No TMP example resources or font files need importing.

[XmumPixelArchitect](Assets/Scripts/Editor/XmumPixelArchitect.cs) draws [architecture](Assets/Scripts/Editor/XmumBuildings.cs), [landmarks](Assets/Scripts/Editor/XmumLandmarks.cs) and [terrain](Assets/Scripts/Editor/XmumGrounds.cs) in C#. The generator slices the atlas into point-filtered 16 × 16 sprites at 16 pixels per unit, with two pixels of edge padding outside each slice. The [tile library](Assets/Tiles/Xmum.asset) holds reusable Tile sub-assets and stamp layouts for both daylight and evening.

[CampusGridMapper](Assets/Scripts/World2D/CampusGridMapper.cs) places buildings using landmarks measured on the original 1448 × 1086 Campus Rush v2 plan. The tile grid uses 18 reference pixels per column and 21 per row to leave room for labels. Each delivery entrance has its own coordinate, so changes to a roof do not move a stop. Routes follow sampled curves and retain the original simulation costs.

The committed scenes and sprites are ready to run. To rebuild generated art and scenes after editing the generators, use **Campus Rush > Create playable scenes** or run `CreateScenes.Run` in batchmode. This rewrites the five scene files. Edit the source localization JSON in Assets/Data. Unity mirrors it into Resources on import.

## Verify, capture and release

Close the project in the editor first. From this directory on macOS run the following commands.

```sh
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity
# Regenerate after edits to the pixel drawings, campus coordinates or road paths.
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Run -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Verify -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -campusCaptureBuild -logFile -
CAMPUS_SHOTS="$PWD/Builds/ReportScreenshots" \
  Builds/Capture/Mac/CampusRush_v3.app/Contents/MacOS/* -campusCapture \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$PWD/Builds/report-player.log"
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -executeMethod BuildGame.Build -campusTarget windows -logFile -
```

The capture player needs a graphical session and uses an isolated career prefix. It checks text overflow, card bounds, canteen counts and badge clearance, then exercises a swipe and a traffic collision. Desktop captures finish by clicking **Quit** and logging `CAMPUS_CAPTURE_COMPLETE` on shutdown.

The screenshots include both sector overviews, hover markers and bilingual Endless results. `campus-plan.png` shows the daytime map without overlays at one screen pixel per source pixel. `endless-layout-test.png` checks a seeded 12-order wave. For 16:9, repeat the player command with `-screen-height 720` and set `CAMPUS_SHOTS` to `$PWD/Builds/ReportScreenshots-16x9`.

The release app goes to `Builds/Mac/CampusRush_v3.app`. Successful release builds remove Unity’s debug and backup folders from the target directory. Capture builds keep their own output under `Builds/Capture`. Builds, screenshots and logs are local outputs excluded by Git.

The editor verifier checks the five scenes, prefab scripts, sliced sprites, animation graphs, font glyphs, bilingual key parity, career reset, 24 clips, five reference shifts, seeded waves, route timing and arcade behavior. It also validates persistent tiles on all 25 layers, building placements, edge costs, the bridge centerline and dry walking paths. The expected reference totals in RM are 50, 76 and 80 for the campaign, plus 44 for each special shift.

### WebGL and GitHub Pages

Use the same Unity editor with WebGL Build Support installed. Set `UNITY` as above. The build stages a browser font during compilation, restores the WebGL compression settings and removes the temporary asset afterwards.

```sh
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget WebGL -executeMethod BuildGame.Build -campusTarget webgl -logFile -
python3 Tools/WebGL/stage.py Builds/WebGL Builds/Pages
python3 -m http.server 8000 --bind 127.0.0.1 --directory Builds/Pages
```

Start with an empty staging directory. Open http://127.0.0.1:8000/ and test language selection, dispatch, audio and full screen. Publish the contents of `Builds/Pages`, including `.nojekyll` and `OFL.txt`, at the root of the `gh-pages` branch. The loader decompresses the hashed Unity files on static hosts.

To exercise the compiled game on an emulated touchscreen, install Chrome, Node.js and the optional `playwright-core` package. Run `node Tools/WebGL/test_touch.mjs` against the local server. Add `--full` to deliver all eight orders, choose upgrades and enter the next shift. Pass a different URL to test a published build.

After changing the game's character set, refresh [CampusWeb.ttf](Tools/WebGL/CampusWeb.ttf) with FontTools 4.69.1 and [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) (Git blob `fb0637bafbcd804fe32152370a1225990745b4bc`). Keep the [SIL Open Font License](Tools/WebGL/OFL.txt) with the font.

```sh
python3 Tools/WebGL/subset_font.py '/path/to/NotoSansSC[wght].ttf'
```

### GitHub Actions

Run `python3 Tools/verify_assets.py -v` to check scene references, shift data, audio checksums and localization. Run `dotnet run --project Tools/DispatchTests/DispatchTests.csproj` with the .NET 10 SDK to test seeded waves and dispatch keys. These tests compile the game's keyboard handler and wave generator with simulated keyboard input and minimal scene dependencies. They run outside Assets and are excluded from the player. Use the Unity editor commands above to verify the full simulation, rendering and player build.

### Test the Windows release

Run **Windows release smoke test** from the Actions tab to check the distributed player on a disposable Windows runner. The workflow verifies the pinned ZIP digest, starts the game with Direct3D 11 software rendering, opens the campaign and toggles the guide. It dispatches the D5 order, checks that the Fever meter increases, pauses, returns to the title and selects Quit. Download the `windows-player` artifact for the game frames and Unity log. The runner may have no audio device, so use a physical machine to check playback and hardware GPU performance.

When publishing a new Windows build, update both `VERSION` and `SHA256` in [Tools/windows_player.py](Tools/windows_player.py). The test does not run an unchecked latest download.

## Team

SWE305 Game Design and Development · Xiamen University Malaysia (2026)

| Member | Student ID | GitHub | Assigned Role |
| --- | --- | --- | --- |
| Zou Zhongyuan | SWE2409076 | [@Zou-Zhongyuan](https://github.com/Zou-Zhongyuan) | Lead · Architecture and dispatch simulation |
| Liu Bowen | SWE2409034 | [@swe2409034](https://github.com/swe2409034) | Level design and dynamic events |
| Li Hao | SWE2409023 | [@Polpo-SmartLi](https://github.com/Polpo-SmartLi) | 2D world, art and animation |
| Liu Tao | SWE2409036 | [@NewAmorend](https://github.com/NewAmorend) | UI, interaction and localization |
| Li Haoxuan | SWE2409024 | [@JADEBOI](https://github.com/JADEBOI) | Audio engineering and QA |
