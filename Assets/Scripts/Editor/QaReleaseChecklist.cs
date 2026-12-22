#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class QaReleaseChecklist
{
    private const int ExpectedAudioCount = 24;
    private const int ExpectedEnabledSceneCount = 5;
    private const string ExpectedFirstScene = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Campus Rush/Run Pre-Submission QA Checklist")]
    public static void Run()
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine("[QaReleaseChecklist] Campus Rush Pre-Submission QA Audit");

        if (AudioMixDiagnostics.CueRegistry == null || AudioMixDiagnostics.CueRegistry.Length != ExpectedAudioCount)
        {
            throw new InvalidOperationException(
                "CueRegistry must contain exactly " + ExpectedAudioCount + " audio entries.");
        }

        int duckingCount = 0;
        int loopCount = 0;
        for (int i = 0; i < AudioMixDiagnostics.CueRegistry.Length; i++)
        {
            AudioMixDiagnostics.AudioCueSpec spec = AudioMixDiagnostics.CueRegistry[i];
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + spec.ClipName);
            if (clip == null)
            {
                throw new InvalidOperationException("Failed to load AudioClip: Resources/Audio/" + spec.ClipName);
            }

            if (clip.samples <= 0 || clip.length <= 0f)
            {
                throw new InvalidOperationException("AudioClip has invalid sample/length data: " + spec.ClipName);
            }

            if (spec.TriggersDucking)
            {
                duckingCount++;
            }

            if (spec.Looping)
            {
                loopCount++;
            }
        }
        report.AppendLine("  Audio clips loaded: " + ExpectedAudioCount + " (" + loopCount + " loops, " + duckingCount + " ducking cues)");

        List<string> enabledScenes = new List<string>();
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i].enabled)
            {
                enabledScenes.Add(scenes[i].path);
            }
        }

        if (enabledScenes.Count != ExpectedEnabledSceneCount)
        {
            throw new InvalidOperationException(
                "Expected " + ExpectedEnabledSceneCount + " enabled build scenes, found " + enabledScenes.Count);
        }

        if (!string.Equals(enabledScenes[0], ExpectedFirstScene, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "First enabled build scene must be " + ExpectedFirstScene + ", got " + enabledScenes[0]);
        }
        report.AppendLine("  Build scenes verified: " + enabledScenes.Count + " enabled (start: " + enabledScenes[0] + ")");

        string repoRoot = Directory.GetParent(Application.dataPath).FullName;
        string manifestPath = Path.Combine(repoRoot, "Tools", "shift_audio.sha256");
        if (!File.Exists(manifestPath))
        {
            throw new InvalidOperationException("Missing audio manifest at: " + manifestPath);
        }

        int manifestLines = 0;
        string[] rawLines = File.ReadAllLines(manifestPath, Encoding.UTF8);
        for (int i = 0; i < rawLines.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(rawLines[i]))
            {
                manifestLines++;
            }
        }

        if (manifestLines != ExpectedAudioCount)
        {
            throw new InvalidOperationException(
                "Expected " + ExpectedAudioCount + " entries in Tools/shift_audio.sha256, found " + manifestLines);
        }
        report.AppendLine("  Audio SHA-256 manifest entries: " + manifestLines + " OK");

        float previousPitch = 0f;
        for (int streak = 1; streak <= 6; streak++)
        {
            float pitch = AudioMixDiagnostics.ComputeComboPitch(streak);
            if (pitch <= previousPitch)
            {
                throw new InvalidOperationException(
                    "Combo pitch is not strictly increasing at streak " + streak + " (" + pitch + " <= " + previousPitch + ")");
            }
            previousPitch = pitch;
        }

        float openCutoff = AudioMixDiagnostics.ComputeFocusCutoffHz(0f);
        float focusedCutoff = AudioMixDiagnostics.ComputeFocusCutoffHz(1f);
        if (Mathf.Abs(openCutoff - 22000f) > 0.01f || Mathf.Abs(focusedCutoff - 1350f) > 0.01f)
        {
            throw new InvalidOperationException(
                "Unexpected focus low-pass bounds: open=" + openCutoff + "Hz, focused=" + focusedCutoff + "Hz");
        }

        AudioMixDiagnostics.MixSnapshot sample = AudioMixDiagnostics.CreateSnapshot(0.22f, 0.55f, false, 0.5f, 0.25f, 4);
        report.AppendLine("  Adaptive mix math: PASS | " + AudioMixDiagnostics.FormatTelemetryLine(sample));
        Debug.Log(report.ToString());
    }
}
#endif
