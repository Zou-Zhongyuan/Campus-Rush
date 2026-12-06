# Campus Rush Enhanced

Open the CampusRush_v2 folder in Unity Hub with Unity 2022.3.62f3. Open
Assets/Scenes/MainMenu.unity, enter Play Mode, choose Start campaign on the title screen, then click Start shift on the board. Select orders
and a rider (or drag an order onto a rider card), compare the preview, and confirm. Click Swap stops to compare
delivery sequences or insertion alternatives. An earned star unlocks the next
shift across play sessions. On a running board, Q cycles pending pickups, 1–9 select orders by number (0 selects #10), Tab cycles riders, R changes stop order, and Space confirms the dispatch. The campaign logbook lets you open any unlocked shift and inspect contracts and personal bests.

Use Campus Rush > Verify reference shifts in the editor to reproduce the
full-order, three-star results. The reference dispatches earn RM50, RM76 and RM80,
and wait at least five seconds after each order appears. After the final delivery
in a batch, the rider automatically returns to the nearest canteen by road.
A returning rider can be redirected at the next road junction. Select an order
and the returning rider to preview the new route, then click Redirect.
Each shift has eight real seconds of Focus. Click Focus or press F to slow the shift clock and riders to 35% speed while assigning orders. Toggle it off to save the balance.
Use the Pause button or Escape to freeze the board, resume, restart or return to the title. Audio & display is available from the title and pause menus. It includes separate music and effects levels, a delivery sound preview, fullscreen and reduced motion. The shift ends when the last order is delivered or the timer expires.
The results panel shows on-time, late and undelivered counts, lost revenue
by order, and the amount needed for the next star. Click an order to inspect time spent waiting, collecting and delivering. Later runs compare arrival times against the best saved run.
Assets/Data/OrderSchedule.csv lists the release times, deadlines and fees. Shift lengths are
86, 88 and 135 seconds. All three shifts show the whole campus at a fixed scale.

Open Special dispatches from the title screen for Hostel move-in or Exam lunch. Each has six orders in two waves and its own best run. Full payout earns RM44.

## Dispatch strategy

naiwa carries one order at 1.8× base speed. lulu carries two at 1.0×.
Dinner Peak adds feidudu, who carries two at 1.25× and starts at LY3 instead of B1.

- Dormitory Run pairs two D1 orders with a time-sensitive D5 delivery. naiwa
  covers D5 while lulu batches D1. A later wave rewards using lulu for two D5 orders.
- Lunch Rush releases urgent A3 orders alongside shorter work. lulu needs 24
  seconds to reach A3, so both A3 orders miss their deadlines even with immediate
  lulu dispatch. At the second wave, a batch leaving at 28s reaches A2 at 37s
  if A2 is first, or at 43s if A1 is first. The A2 deadline is 41s.
- Dinner Peak overlaps orders from B1 and LY3. An early B1 order to LY5
  gives naiwa time to react. lulu has a four-second window.
  Later, reserve naiwa for the urgent B1 run while lulu returns from A1
  and Feidudu handles LY3 orders. The bridge to the Conference Centre runs at 35% speed from 55s to 75s. For a solo LY3-to-Conference dispatch on an empty rider, compare the bridge with the south road via B1 and A1 before sending.

The one-, two-, and three-star revenue targets are RM43/47/50, RM61/69/76,
and RM65/73/80. Full payout is required for three stars.

The live game uses the illustrated campus map, an optional guided first dispatch, event sounds and three shift soundtracks. “Morning Dorm Loop” and “Lunch Rush Loop” accompany the first two shifts. The Suno instrumental “Grimy Luxury Boom Bap” (88 BPM) plays during Dinner Peak and Endless. See [asset credits](Assets/ASSET_CREDITS.md) for sources and licences. The campaign restores stars and shift access from personal best revenue. Each shift also has an optional dispatch contract. In Dinner Peak, select an idle rider to see the next pickup forecast and stage that rider at the other dining hub. Personal best revenue is saved between sessions.

The project opens in Unity 2022.3.62f3. To create a Windows build, install Windows Build Support (Mono), select Windows x86-64 in Build Settings and build all five enabled scenes, with MainMenu first. Keep the executable beside CampusRush_Data, UnityPlayer.dll and MonoBleedingEdge. Assets/Scripts/Editor/BuildGame.cs also provides a command-line build entry point which verifies all reference shifts first. A macOS review build can use the capture-only define in that script; the Windows release excludes the replay driver.

## Campus art and references

CampusArt contains original raster sprites made for this prototype.
Building names and uses reference the XMUM campus map and accommodation guide:
https://www.xmu.edu.my/campus-life/accommodation-services
The road topology and travel times are adapted for gameplay.
Mini Motorways informed road legibility and route highlighting:
https://dinopoloclub.com/games/mini-motorways/
Kenney Tiny Town was reviewed as a CC0 asset option. The download did not
complete and its artwork is not included:
https://kenney.nl/assets/tiny-town
