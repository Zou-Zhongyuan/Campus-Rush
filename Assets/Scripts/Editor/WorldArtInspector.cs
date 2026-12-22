#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class WorldArtInspector
{
    private static readonly string[] RequiredPrefabs = new string[]
    {
        "Assets/Prefabs/RiderUnit.prefab",
        "Assets/Prefabs/RouteLine.prefab",
        "Assets/Prefabs/DeliveryBurstFX.prefab"
    };

    private static readonly string[] RequiredControllers = new string[]
    {
        "Assets/Animations/RiderUnit.controller",
        "Assets/Animations/Pedestrian.controller"
    };

    private static readonly string[] RequiredStates = new string[]
    {
        "Idle",
        "Move",
        "Dash"
    };

    [MenuItem("Campus Rush/Inspect 2D World & Sprite Budgets")]
    public static void Inspect()
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine("[WorldArtInspector] Campus Rush 2D World & Sprite Audit");

        for (int i = 0; i < RequiredPrefabs.Length; i++)
        {
            string prefabPath = RequiredPrefabs[i];
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Missing required prefab: " + prefabPath);
            }

            int missingScripts = CountMissingScriptsRecursive(prefab);
            if (missingScripts > 0)
            {
                throw new InvalidOperationException(
                    "Prefab " + prefabPath + " contains " + missingScripts + " missing script component(s).");
            }
        }
        report.AppendLine("  Prefabs verified (0 missing scripts): " + RequiredPrefabs.Length);

        for (int i = 0; i < RequiredControllers.Length; i++)
        {
            string controllerPath = RequiredControllers[i];
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                throw new InvalidOperationException("Missing required AnimatorController: " + controllerPath);
            }

            HashSet<string> stateNames = CollectStateNames(controller);
            for (int s = 0; s < RequiredStates.Length; s++)
            {
                if (!stateNames.Contains(RequiredStates[s]))
                {
                    throw new InvalidOperationException(
                        "Controller " + controllerPath + " is missing required state: " + RequiredStates[s]);
                }
            }
        }
        report.AppendLine("  Animator controllers verified (Idle/Move/Dash): " + RequiredControllers.Length);

        string tilemapPath = "Assets/Sprites/KenneyTinyCity/tilemap_packed.png";
        Texture2D tilemap = AssetDatabase.LoadAssetAtPath<Texture2D>(tilemapPath);
        if (tilemap == null)
        {
            throw new InvalidOperationException("Missing Tiny City tilemap sprite sheet: " + tilemapPath);
        }

        string uiArtDir = Path.Combine(Application.dataPath, "Resources", "UiArt");
        if (!Directory.Exists(uiArtDir))
        {
            throw new InvalidOperationException("Missing UiArt directory: " + uiArtDir);
        }

        string[] uiArtPngs = Directory.GetFiles(uiArtDir, "*.png", SearchOption.TopDirectoryOnly);
        if (uiArtPngs.Length == 0)
        {
            throw new InvalidOperationException("No PNG sprites found inside Assets/Resources/UiArt.");
        }
        report.AppendLine("  Sprite sheets: tilemap_packed.png OK | UiArt PNG count: " + uiArtPngs.Length);

        VerifyAtmosphereProfiles(report);
        Debug.Log(report.ToString());
    }

    private static void VerifyAtmosphereProfiles(StringBuilder report)
    {
        for (int level = 0; level <= 2; level++)
        {
            CampusAtmosphereProfile.LightingPreset normal = CampusAtmosphereProfile.GetPreset(level, false);
            CampusAtmosphereProfile.LightingPreset reduced = CampusAtmosphereProfile.GetPreset(level, true);

            if (level >= 2 && normal.Mood != CampusAtmosphereProfile.ShiftLightingMood.DuskLantern)
            {
                throw new InvalidOperationException("Level " + level + " must use DuskLantern mood.");
            }

            if (normal.RippleSpeedMultiplier <= 0f)
            {
                throw new InvalidOperationException("Normal motion preset must have positive ripple speed.");
            }

            if (reduced.RippleSpeedMultiplier != 0f)
            {
                throw new InvalidOperationException("Reduced-motion preset must set RippleSpeedMultiplier to 0.");
            }
        }

        float reducedScale = CampusAtmosphereProfile.EvaluateBuildingBounce(0.35f, true);
        if (Mathf.Abs(reducedScale - 1f) > 0.0001f)
        {
            throw new InvalidOperationException("Reduced-motion building bounce must stay at 1.0.");
        }

        float peakScale = CampusAtmosphereProfile.EvaluateBuildingBounce(0.4f, false);
        float endScale = CampusAtmosphereProfile.EvaluateBuildingBounce(1f, false);
        if (peakScale <= 1f || Mathf.Abs(endScale - 1f) > 0.001f)
        {
            throw new InvalidOperationException("Building bounce curve did not peak and settle cleanly.");
        }

        CampusAtmosphereProfile.LandmarkEntry[] landmarks = CampusAtmosphereProfile.Landmarks;
        if (landmarks == null || landmarks.Length < 25)
        {
            throw new InvalidOperationException("CampusAtmosphereProfile landmark registry is incomplete.");
        }

        report.AppendLine("  Atmosphere & reduced-motion checks: PASS | Registered XMUM landmarks: " + landmarks.Length);
    }

    private static int CountMissingScriptsRecursive(GameObject root)
    {
        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
        Transform t = root.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            count += CountMissingScriptsRecursive(t.GetChild(i).gameObject);
        }
        return count;
    }

    private static HashSet<string> CollectStateNames(AnimatorController controller)
    {
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        AnimatorControllerLayer[] layers = controller.layers;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].stateMachine != null)
            {
                CollectFromStateMachine(layers[i].stateMachine, names);
            }
        }
        return names;
    }

    private static void CollectFromStateMachine(AnimatorStateMachine sm, HashSet<string> names)
    {
        ChildAnimatorState[] states = sm.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state != null)
            {
                names.Add(states[i].state.name);
            }
        }

        ChildAnimatorStateMachine[] children = sm.stateMachines;
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].stateMachine != null)
            {
                CollectFromStateMachine(children[i].stateMachine, names);
            }
        }
    }
}
#endif
