# Level Design, Pacing, and Dynamic Events

This note documents the shift progression, dynamic campus hazards, Endless wave scaling, and balance verification tools for **Campus Rush**.

## 1. Main Campaign Shifts

The three main shifts are defined in `Assets/Data/ShiftsConfig.json` and `Assets/Data/OrderSchedule.csv`. Each shift introduces a new routing pressure while keeping the three-star threshold reachable without relying on hidden bonuses.

| Shift | Name | Orders | Time Limit | Total Fee | Star Thresholds (1 / 2 / 3) | Release Waves |
| --- | --- | ---: | ---: | ---: | --- | --- |
| 1 | Dormitory Run | 8 | 92 s | RM 50 | 30 / 42 / 50 | 0 s (3), 22 s (2), 44 s (3) |
| 2 | Lunch Rush | 7 | 96 s | RM 76 | 46 / 62 / 74 | 0 s (3), 24 s (2), 52 s (2) |
| 3 | Dinner Peak | 10 | 150 s | RM 80 | 48 / 64 / 76 | Staggered from 0 s to 90 s |

- **Level 1 (Dormitory Run)**: Serves as the onboarding shift around D6 Dining, D1 Hostel, and D5 Hostel. No traffic hazard is active, so players focus on pairing deliveries and respecting deadlines (21 s to 38 s windows).
- **Level 2 (Lunch Rush)**: Moves to the academic zone (Academic Conference Centre to A1, A2, A3). Higher fees raise the earning rate to 47.5 RM/min, and the mid-shift class-change crowd punishes late dispatches along the academic road.
- **Level 3 (Dinner Peak)**: Expands across both campus zones (LY3 Dining, B1 Canteen, LY2/LY5 Hostels, A1/A2, and Academic Conference Centre) with 10 staggered orders. Players must decide when to cross the lake bridge versus taking the south bypass road.

## 2. Special Dispatch Challenges

Two shorter challenge shifts reuse the dormitory and academic maps with tighter delivery windows and no main-shift traffic hazards:

- **S1 (Hostel move-in)**: 6 orders in 86 s (RM 44 total, stars 26 / 35 / 44) across two waves at 0 s and 44 s. The opening three orders all expire at 16 s, requiring immediate courier splitting.
- **S2 (Exam lunch)**: 6 orders in 88 s (RM 44 total, stars 26 / 35 / 44) across two waves at 0 s and 48 s. The urgent academic block shifts between waves (A2 in wave 1, A1 in wave 2), rewarding route comparison before dispatch.

## 3. Dynamic Campus Events

`Assets/Scripts/Levels/ShiftHazardForecast.cs` mirrors the simulation hazard schedule in a public, read-only forecast API (`TryGetHazard` and `Evaluate`) so HUD previews, tutorials, and editor checks share the same timings:

- **Class-Change Crowd (Level 2, `level == 1 && !isChallenge`)**: Active from **28 s to 48 s** along the academic corridor. Standard couriers slow to **0.55x**, while **Naiwa** retains **0.78x** speed through crowds. Four orders (#1, #2, #4, and #5) overlap this window.
- **Lake Bridge Congestion (Level 3, `level == 2`)**: Active from **56 s to 78 s** on the lake bridge. Standard couriers drop to **0.35x**, while **Feidudu** retains **0.45x** speed; alternatively, couriers can detour via the south road. Six orders (#3 through #8) overlap this window.

`ShiftHazardForecast.Evaluate(level, isChallenge, clock, warnLeadSec = 10f)` classifies any timestamp into `Inactive`, `Approaching`, `Active`, or `Cleared`, and returns countdown seconds plus normalized active progress (`0..1`).

## 4. Endless Mode Seeded Curve

`EndlessController` generates deterministic waves from an integer seed:

- **Wave size**: `min(12, wave + 2)` orders per wave (3 orders on Wave 1, capping at 12 by Wave 10).
- **Release spacing**: `5 * (i / 2)` seconds, releasing orders in pairs every 5 seconds.
- **Deadline window**: `max(30, 77 - 3 * wave) + random(0..8)` seconds, tightening gradually until reaching a 30-second floor around Wave 16.

`ShiftHazardForecast.SeedPresets` provides four reproducible seeds (`305`, `2026`, `4096`, `8848`) for repeatable playtesting, and `SummarizeOrders` computes wave order count, total fee, minimum/average window, and pressure tier (`Relaxed`, `Moderate`, `High`).

## 5. Pacing Audit Tools

Two verification tools validate the shift tables and hazard transitions without modifying runtime data:

1. **Unity Editor Menu**: Run `Campus Rush -> Audit Level Balance & Pacing` (`Assets/Scripts/Editor/LevelBalanceAuditor.cs`). It checks all five shifts (`1`, `2`, `3`, `S1`, `S2`) against `ShiftsConfig.json` and `OrderSchedule.csv`, verifies `ShiftHazardForecast.Evaluate` at `0 / 25 / 35 / 50 / 65 / 80 s`, and prints a console report.
2. **Python CLI**: Run from any directory:
   ```bash
   python3 Tools/analyze_level_pacing.py --strict
   python3 Tools/analyze_level_pacing.py --markdown
   ```
   The `--strict` flag asserts order counts, sequential numbering, valid release/deadline windows, star threshold legality, L1 -> L2 -> L3 progression, and non-zero hazard overlaps on Levels 2 and 3.
