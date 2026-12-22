using System.Globalization;
using UnityEngine;

public static class AudioMixDiagnostics
{
    public enum AudioCategory
    {
        MusicLoop,
        GameplayCue,
        UiCue,
        AlertCue
    }

    public readonly struct AudioCueSpec
    {
        public readonly string ClipName;
        public readonly AudioCategory Category;
        public readonly bool TriggersDucking;
        public readonly bool Looping;

        public AudioCueSpec(string clipName, AudioCategory category, bool triggersDucking, bool looping)
        {
            ClipName = clipName;
            Category = category;
            TriggersDucking = triggersDucking;
            Looping = looping;
        }
    }

    public readonly struct MixSnapshot
    {
        public readonly float MusicVolume;
        public readonly float EffectsVolume;
        public readonly bool Muted;
        public readonly float FocusCutoffHz;
        public readonly float FeverBlend;
        public readonly float ComboPitchMultiplier;

        public MixSnapshot(
            float musicVolume,
            float effectsVolume,
            bool muted,
            float focusCutoffHz,
            float feverBlend,
            float comboPitchMultiplier)
        {
            MusicVolume = musicVolume;
            EffectsVolume = effectsVolume;
            Muted = muted;
            FocusCutoffHz = focusCutoffHz;
            FeverBlend = feverBlend;
            ComboPitchMultiplier = comboPitchMultiplier;
        }
    }

    private static readonly int[] Pentatonic = new int[] { 0, 2, 4, 7, 9, 12 };

    public static readonly AudioCueSpec[] CueRegistry = new AudioCueSpec[]
    {
        // Music loops (4)
        new AudioCueSpec("MorningDormLoop", AudioCategory.MusicLoop, false, true),
        new AudioCueSpec("LunchRushLoop", AudioCategory.MusicLoop, false, true),
        new AudioCueSpec("DinnerPeakLoop", AudioCategory.MusicLoop, false, true),
        new AudioCueSpec("FeverRushOverlay", AudioCategory.MusicLoop, false, true),

        // Gameplay cues (11)
        new AudioCueSpec("deliver", AudioCategory.GameplayCue, true, false),
        new AudioCueSpec("star", AudioCategory.GameplayCue, true, false),
        new AudioCueSpec("win", AudioCategory.GameplayCue, true, false),
        new AudioCueSpec("send", AudioCategory.GameplayCue, true, false),
        new AudioCueSpec("slingshot_send", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("dash_boost", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("clutch_save", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("coin_pop", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("contract_earned", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("fever_trigger", AudioCategory.GameplayCue, false, false),
        new AudioCueSpec("perk_pick", AudioCategory.GameplayCue, false, false),

        // Alert cues (5)
        new AudioCueSpec("incoming", AudioCategory.AlertCue, true, false),
        new AudioCueSpec("hazard_alert", AudioCategory.AlertCue, false, false),
        new AudioCueSpec("countdown_tick", AudioCategory.AlertCue, false, false),
        new AudioCueSpec("late", AudioCategory.AlertCue, false, false),
        new AudioCueSpec("bell_scatter", AudioCategory.AlertCue, false, false),

        // UI cues (4)
        new AudioCueSpec("click", AudioCategory.UiCue, false, false),
        new AudioCueSpec("select", AudioCategory.UiCue, false, false),
        new AudioCueSpec("focus_on", AudioCategory.UiCue, false, false),
        new AudioCueSpec("focus_off", AudioCategory.UiCue, false, false)
    };

    public static float ComputeComboPitch(int streak)
    {
        int index = Mathf.Clamp(streak - 1, 0, Pentatonic.Length - 1);
        return Mathf.Pow(2f, Pentatonic[index] / 12f);
    }

    public static float ComputeFocusCutoffHz(float focusMix)
    {
        float clamped = Mathf.Clamp01(focusMix);
        return Mathf.Lerp(22000f, 1350f, Mathf.SmoothStep(0f, 1f, clamped));
    }

    public static MixSnapshot CreateSnapshot(
        float musicVol,
        float sfxVol,
        bool muted,
        float focusMix,
        float feverMix,
        int streak)
    {
        return new MixSnapshot(
            Mathf.Clamp01(musicVol),
            Mathf.Clamp01(sfxVol),
            muted,
            ComputeFocusCutoffHz(focusMix),
            Mathf.Clamp01(feverMix),
            ComputeComboPitch(streak)
        );
    }

    public static string FormatTelemetryLine(MixSnapshot snapshot)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "Mix[music={0:0.00}, sfx={1:0.00}, muted={2}, cutoff={3:0}Hz, fever={4:0.00}, pitch={5:0.000}x]",
            snapshot.MusicVolume,
            snapshot.EffectsVolume,
            snapshot.Muted,
            snapshot.FocusCutoffHz,
            snapshot.FeverBlend,
            snapshot.ComboPitchMultiplier
        );
    }
}
