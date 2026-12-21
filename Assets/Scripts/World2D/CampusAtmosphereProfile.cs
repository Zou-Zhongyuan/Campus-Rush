using System;
using UnityEngine;

public static class CampusAtmosphereProfile
{
    public enum ShiftLightingMood
    {
        MorningDaylight,
        MiddayClear,
        DuskLantern
    }

    public readonly struct LightingPreset
    {
        public readonly ShiftLightingMood Mood;
        public readonly Color32 SkyTint;
        public readonly Color32 AmbientTint;
        public readonly Color32 RouteGlowColor;
        public readonly Color32 ReturnLaneColor;
        public readonly float LanternIntensity;
        public readonly float RippleSpeedMultiplier;

        public LightingPreset(
            ShiftLightingMood mood,
            Color32 skyTint,
            Color32 ambientTint,
            Color32 routeGlowColor,
            Color32 returnLaneColor,
            float lanternIntensity,
            float rippleSpeedMultiplier)
        {
            Mood = mood;
            SkyTint = skyTint;
            AmbientTint = ambientTint;
            RouteGlowColor = routeGlowColor;
            ReturnLaneColor = returnLaneColor;
            LanternIntensity = lanternIntensity;
            RippleSpeedMultiplier = rippleSpeedMultiplier;
        }
    }

    public readonly struct LandmarkEntry
    {
        public readonly string Code;
        public readonly string DisplayName;
        public readonly string Zone;
        public readonly string Category;

        public LandmarkEntry(string code, string displayName, string zone, string category)
        {
            Code = code;
            DisplayName = displayName;
            Zone = zone;
            Category = category;
        }
    }

    private static readonly LandmarkEntry[] CampusLandmarks = new LandmarkEntry[]
    {
        new LandmarkEntry("D1", "D1 Hostel", "Dormitory North-East", "Hostel"),
        new LandmarkEntry("D2", "D2 Hostel", "Dormitory North-East", "Hostel"),
        new LandmarkEntry("D3", "D3 Hostel", "Dormitory North-East", "Hostel"),
        new LandmarkEntry("D4", "D4 Hostel", "Dormitory North-East", "Hostel"),
        new LandmarkEntry("D5", "D5 Hostel", "Dormitory North-East", "Hostel"),
        new LandmarkEntry("D6", "D6 Dining", "Dormitory North-East", "Dining"),
        new LandmarkEntry("LY1", "LY1 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY2", "LY2 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY3", "LY3 Dining", "LY Residential North-West", "Dining"),
        new LandmarkEntry("LY4", "LY4 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY5", "LY5 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY6", "LY6 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY7", "LY7 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY8", "LY8 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("LY9", "LY9 Hostel", "LY Residential North-West", "Hostel"),
        new LandmarkEntry("A1", "A1 Block", "Academic South", "Academic"),
        new LandmarkEntry("A2", "A2 Block", "Academic South", "Academic"),
        new LandmarkEntry("A3", "A3 Block", "Academic South", "Academic"),
        new LandmarkEntry("A4", "A4 Block", "Academic South", "Academic"),
        new LandmarkEntry("A5", "A5 Block", "Academic South", "Academic"),
        new LandmarkEntry("B1", "B1 Canteen", "Central East", "Dining"),
        new LandmarkEntry("ACC", "Academic Conference Centre", "Academic South-West", "Academic"),
        new LandmarkEntry("BRIDGE", "Crimson Bridge", "Furong Lake Corridor", "Bridge"),
        new LandmarkEntry("LAKE", "Furong Lake", "Furong Lake Corridor", "Waterway"),
        new LandmarkEntry("CAFE", "Lakeside Cafe", "Furong Lake Corridor", "Landmark"),
        new LandmarkEntry("PAVILION", "Red Pavilion", "Furong Lake Corridor", "Landmark")
    };

    public static LandmarkEntry[] Landmarks
    {
        get
        {
            var copy = new LandmarkEntry[CampusLandmarks.Length];
            Array.Copy(CampusLandmarks, copy, CampusLandmarks.Length);
            return copy;
        }
    }

    public static LightingPreset GetPreset(int level, bool reducedMotion)
    {
        if (level >= 2)
        {
            return new LightingPreset(
                ShiftLightingMood.DuskLantern,
                new Color32(48, 62, 102, 255),
                new Color32(198, 178, 162, 255),
                new Color32(255, 206, 92, 255),
                new Color32(174, 132, 245, 255),
                0.85f,
                reducedMotion ? 0f : 0.75f
            );
        }

        if (level == 1)
        {
            return new LightingPreset(
                ShiftLightingMood.MiddayClear,
                new Color32(138, 198, 242, 255),
                new Color32(255, 252, 244, 255),
                new Color32(248, 186, 62, 255),
                new Color32(146, 106, 224, 255),
                0.05f,
                reducedMotion ? 0f : 1.0f
            );
        }

        return new LightingPreset(
            ShiftLightingMood.MorningDaylight,
            new Color32(168, 214, 246, 255),
            new Color32(255, 246, 232, 255),
            new Color32(246, 194, 74, 255),
            new Color32(154, 118, 232, 255),
            0.15f,
            reducedMotion ? 0f : 0.9f
        );
    }

    public static float EvaluateBuildingBounce(float normalizedTime, bool reducedMotion)
    {
        if (reducedMotion)
        {
            return 1f;
        }

        float t = Mathf.Clamp01(normalizedTime);
        float easeOutDecay = 1f - (t * 0.45f);
        return 1f + (0.14f * Mathf.Sin(t * Mathf.PI) * easeOutDecay);
    }
}
