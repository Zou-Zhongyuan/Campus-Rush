# Audio Engineering and QA Verification

This document covers the procedural CC0 audio pipeline, adaptive mixing behavior, and pre-submission QA checks for **Campus Rush**.

## 1. Procedural CC0 Audio Pipeline

All 24 audio clips in `Assets/Resources/Audio/` are generated deterministically by `Tools/generate_shift_audio.py` as uncompressed PCM `.wav` files with no third-party licensing restrictions:

- **4 Music Loops**: `MorningDormLoop`, `LunchRushLoop`, `DinnerPeakLoop`, and `FeverRushOverlay`.
- **20 One-Shot Cues**:
  - Gameplay cues (11): `deliver`, `star`, `win`, `send`, `slingshot_send`, `dash_boost`, `clutch_save`, `coin_pop`, `contract_earned`, `fever_trigger`, `perk_pick`.
  - Alert cues (5): `incoming`, `hazard_alert`, `countdown_tick`, `late`, `bell_scatter`.
  - UI cues (4): `click`, `select`, `focus_on`, `focus_off`.
- **Integrity Manifest**: `Tools/shift_audio.sha256` locks the exact SHA-256 digest of every `.wav` file so accidental re-exports or corrupted clips fail verification immediately.

## 2. Adaptive Mixing Behavior

`Assets/Scripts/Audio/DispatchAudio.cs` drives the runtime mix, and `Assets/Scripts/Audio/AudioMixDiagnostics.cs` mirrors the exact formulas and 24-clip registry in a public, testable API:

- **Pentatonic Combo Pitch Climb**: Consecutive on-time deliveries raise the `deliver` pitch along the six-step pentatonic semitone sequence `{0, 2, 4, 7, 9, 12}` via `2^(semitone / 12)` (`1.000x` at streak 1 up to `2.000x` at streak 6+).
- **Focus Low-Pass Filtering**: Holding Focus smoothly sweeps the music `AudioLowPassFilter` cutoff from **22,000 Hz** down to **1,350 Hz** using `SmoothStep(0, 1, focusMix)` while lowering music pitch toward `0.94x`.
- **Fever Overlay Crossfade**: Activating Fever fades `FeverRushOverlay` in while ducking the base shift track proportionally (`1 - feverMix`).
- **Cue Ducking**: Five high-priority cues (`incoming`, `deliver`, `star`, `win`, `send`) temporarily duck background music gain to `0.55x` so dispatch feedback stays clear during busy waves.

## 3. Assignment 2 QA Test Matrix

| Layer | Command / Entry Point | What It Verifies |
| --- | --- | --- |
| CI Asset Contract | `python3 Tools/verify_assets.py -v` | 5 build scenes & GUIDs, EN/ZH localization key parity, 24 audio SHA-256 hashes, 5 shift data contracts |
| Audio Quality CLI | `python3 Tools/verify_audio_quality.py --strict` | 24-clip manifest completeness, SHA-256 match, PCM WAV headers, peak/RMS dBFS loudness above `-60 dBFS` |
| Unity Editor QA | `Campus Rush -> Run Pre-Submission QA Checklist` | `Resources.Load<AudioClip>` for all 24 cues, 5 enabled build scenes starting with `MainMenu.unity`, manifest line count, pentatonic pitch and low-pass bounds |
| Desktop Smoke Test | Standalone macOS / Windows build | Boot to `MainMenu`, audio mute/slider persistence, L1–L3 shift completion, Focus filter & Fever overlay transitions |
| WebGL Smoke Test | Local HTTP server + Chrome/Safari | Async Web Audio preloading on first gesture, zero missing-clip warnings, stable framerate during Fever & crowd events |

Run the audio CLI from any directory:

```bash
python3 Tools/verify_audio_quality.py --strict
python3 Tools/verify_audio_quality.py --markdown
```
