# Campus Rush v3.2.0 asset register

| Shipped content | Creator and source | Terms |
| --- | --- | --- |
| Courier sprites and portraits in `Assets/Resources/CampusArt/` — [Naiwa / 奶娃](Resources/CampusArt/swift.png), [Lulu / 噜噜](Resources/CampusArt/cargo.png), [Feidudu / 肥嘟嘟](Resources/CampusArt/cruise.png) | Original non-AI character art by the Campus Rush team, restored from `c973309` | First-party |
| Buildings, pedestrians, traffic vehicles, trees, roads and props in [tilemap_packed.png](Sprites/KenneyTinyCity/tilemap_packed.png) | Kenney, [Tiny City 1.0](https://kenney.nl/assets/tiny-city), copied from the local pack with [its licence](Sprites/KenneyTinyCity/License.txt) | CC0 1.0 |
| [UiArt](Resources/UiArt) light, badges, nine-slice shapes, food, bolt, star and coin | Campus Rush, [PixelAndUiAssetGenerator.cs](Scripts/Editor/PixelAndUiAssetGenerator.cs) | First-party |
| [XMUM atlas](Resources/UiArt/Xmum.png) and [Tile assets](Tiles/Xmum.asset), including Tan Kah Kee architecture, dormitories, D6, B1, Furong Lake, bridge, lakeside café and terrace, pavilion, duck, stadium, courts, south gate, woodland and streets | Campus Rush, deterministic C# pixel drawing in [XmumPixelArchitect](Scripts/Editor/XmumPixelArchitect.cs), [buildings](Scripts/Editor/XmumBuildings.cs), [landmarks](Scripts/Editor/XmumLandmarks.cs) and [grounds](Scripts/Editor/XmumGrounds.cs). Each unique 16 × 16 cut is stored once. | First-party |
| Rider and pedestrian motion, campus layouts and route effects | Campus Rush, [CourierAnimations](Scripts/Editor/CourierAnimations.cs), [World2D](Scripts/World2D), [CreateScenes](Scripts/Editor/CreateScenes.cs) and [RouteFlow](Resources/RouteFlow.shader) | First-party |
| [Particle dot, material](Resources/CampusArt) and [delivery burst](Prefabs/DeliveryBurstFX.prefab) | Campus Rush, [particle texture generator](Scripts/Editor/PixelAndUiAssetGenerator.cs) with the project particle material and [burst setup](Scripts/Editor/CreateScenes.cs) | First-party |
| MorningDormLoop, LunchRushLoop, DinnerPeakLoop, FeverRushOverlay and the 20 WAV cues listed in CUES | Campus Rush, [generate_shift_audio.py](../Tools/generate_shift_audio.py), synthesized without recordings or samples, [checksums](../Tools/shift_audio.sha256) | Dedicated to [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/) |
| Shift schedules, localization, layouts, scripts, prefabs and configuration | Campus Rush project, [Data](Data) and [Scripts](Scripts) | First-party |

The packed sheet has 132 grid positions. SHA-256 is `e4b371dd9077f8261f6dce40e6ee1a849e03eeabe030be6f12d3bda63e7ec2b9`.
The [XMUM accommodation guide](https://www.xmu.edu.my/campus-life/accommodation-services) informs building names and uses. Landmark centers, shoreline and road shapes were mapped by hand from the project’s v2 campus plan in [CampusGridMapper](Scripts/World2D/CampusGridMapper.cs). The generator draws the campus from geometric primitives. The original plan and university photographs are absent from the player.

The [UI text shader](Resources/CampusText.shader) and [TMP settings generator](Scripts/Editor/CampusTypography.cs) are original project code. Unity, its built-in materials and the packages in [manifest.json](../Packages/manifest.json) retain their own licences. Fonts are requested from the host OS at runtime. No font files or sample art are redistributed.
