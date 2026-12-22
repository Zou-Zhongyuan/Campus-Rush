using System;
using UnityEngine;

public static class ShiftHazardForecast
{
    public enum HazardPhase
    {
        Inactive,
        Approaching,
        Active,
        Cleared
    }

    public readonly struct HazardWindow
    {
        public readonly int Level;
        public readonly string Title;
        public readonly float StartSec;
        public readonly float EndSec;
        public readonly float SlowFactor;
        public readonly string MitigationTip;

        public HazardWindow(
            int level,
            string title,
            float startSec,
            float endSec,
            float slowFactor,
            string mitigationTip)
        {
            Level = level;
            Title = title;
            StartSec = startSec;
            EndSec = endSec;
            SlowFactor = slowFactor;
            MitigationTip = mitigationTip;
        }

        public float DurationSec
        {
            get { return Mathf.Max(0f, EndSec - StartSec); }
        }
    }

    public readonly struct HazardStatus
    {
        public readonly bool HasHazard;
        public readonly HazardPhase Phase;
        public readonly float SecondsUntilChange;
        public readonly float Progress;
        public readonly HazardWindow Window;

        public HazardStatus(
            bool hasHazard,
            HazardPhase phase,
            float secondsUntilChange,
            float progress,
            HazardWindow window)
        {
            HasHazard = hasHazard;
            Phase = phase;
            SecondsUntilChange = secondsUntilChange;
            Progress = progress;
            Window = window;
        }
    }

    public readonly struct EndlessSeedPreset
    {
        public readonly int Seed;
        public readonly string CodeName;
        public readonly string Description;

        public EndlessSeedPreset(int seed, string codeName, string description)
        {
            Seed = seed;
            CodeName = codeName;
            Description = description;
        }
    }

    public readonly struct WavePacingSummary
    {
        public readonly int Wave;
        public readonly int OrderCount;
        public readonly int TotalFee;
        public readonly int MinWindowSec;
        public readonly float AverageWindowSec;
        public readonly string PressureTier;

        public WavePacingSummary(
            int wave,
            int orderCount,
            int totalFee,
            int minWindowSec,
            float averageWindowSec,
            string pressureTier)
        {
            Wave = wave;
            OrderCount = orderCount;
            TotalFee = totalFee;
            MinWindowSec = minWindowSec;
            AverageWindowSec = averageWindowSec;
            PressureTier = pressureTier;
        }
    }

    private static readonly HazardWindow Level2CrowdHazard = new HazardWindow(
        1,
        "Class-Change Crowd",
        28f,
        48f,
        0.55f,
        "Academic corridor slows couriers to 0.55x; Naiwa keeps 0.78x speed through crowds."
    );

    private static readonly HazardWindow Level3BridgeHazard = new HazardWindow(
        2,
        "Lake Bridge Congestion",
        56f,
        78f,
        0.35f,
        "Lake bridge drops speed to 0.35x; Feidudu keeps 0.45x speed or detour via the south road."
    );

    private static readonly EndlessSeedPreset[] DefaultSeedPresets = new EndlessSeedPreset[]
    {
        new EndlessSeedPreset(305, "Course Standard", "Balanced canteen rotation for baseline pacing checks."),
        new EndlessSeedPreset(2026, "Semester Rush", "Early academic-block clustering with tighter mid-wave windows."),
        new EndlessSeedPreset(4096, "Cross-Lake Mix", "Frequent north-south splits that reward courier role pairing."),
        new EndlessSeedPreset(8848, "Peak Endurance", "High-tempo wave sequence suited for late-wave stress testing.")
    };

    public static EndlessSeedPreset[] SeedPresets
    {
        get
        {
            var copy = new EndlessSeedPreset[DefaultSeedPresets.Length];
            Array.Copy(DefaultSeedPresets, copy, DefaultSeedPresets.Length);
            return copy;
        }
    }

    public static bool TryGetHazard(int level, bool isChallenge, out HazardWindow window)
    {
        if (level == 1 && !isChallenge)
        {
            window = Level2CrowdHazard;
            return true;
        }

        if (level == 2)
        {
            window = Level3BridgeHazard;
            return true;
        }

        window = default(HazardWindow);
        return false;
    }

    public static HazardStatus Evaluate(int level, bool isChallenge, float clock, float warnLeadSec = 10f)
    {
        HazardWindow window;
        if (!TryGetHazard(level, isChallenge, out window))
        {
            return new HazardStatus(false, HazardPhase.Inactive, 0f, 0f, default(HazardWindow));
        }

        float lead = Mathf.Max(0f, warnLeadSec);
        if (clock < window.StartSec)
        {
            float untilStart = window.StartSec - clock;
            HazardPhase phase = untilStart <= lead ? HazardPhase.Approaching : HazardPhase.Inactive;
            return new HazardStatus(true, phase, untilStart, 0f, window);
        }

        if (clock < window.EndSec)
        {
            float duration = Mathf.Max(0.001f, window.EndSec - window.StartSec);
            float progress = Mathf.Clamp01((clock - window.StartSec) / duration);
            return new HazardStatus(true, HazardPhase.Active, window.EndSec - clock, progress, window);
        }

        return new HazardStatus(true, HazardPhase.Cleared, 0f, 1f, window);
    }

    public static WavePacingSummary SummarizeOrders(int wave, int[] releases, int[] dues, int[] fees)
    {
        if (releases == null || dues == null || fees == null)
        {
            throw new ArgumentNullException("Order arrays cannot be null.");
        }

        if (releases.Length != dues.Length || releases.Length != fees.Length)
        {
            throw new ArgumentException("Order arrays must have identical lengths.");
        }

        int count = releases.Length;
        if (count == 0)
        {
            return new WavePacingSummary(wave, 0, 0, 0, 0f, "Idle");
        }

        int totalFee = 0;
        int minWindow = int.MaxValue;
        int sumWindow = 0;

        for (int i = 0; i < count; i++)
        {
            int windowSec = dues[i] - releases[i];
            if (windowSec <= 0)
            {
                throw new ArgumentException("Order deadline must be strictly greater than release time.");
            }

            totalFee += fees[i];
            sumWindow += windowSec;
            if (windowSec < minWindow)
            {
                minWindow = windowSec;
            }
        }

        float avgWindow = (float)sumWindow / count;
        string tier;
        if (minWindow <= 20 || avgWindow <= 25f)
        {
            tier = "High";
        }
        else if (minWindow <= 30 || avgWindow <= 36f)
        {
            tier = "Moderate";
        }
        else
        {
            tier = "Relaxed";
        }

        return new WavePacingSummary(wave, count, totalFee, minWindow, avgWindow, tier);
    }
}
