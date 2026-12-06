using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildGame
{
    public static void Build()
    {
        CreateScene.Verify();
        var target = EditorUserBuildSettings.activeBuildTarget;
        var windows = target == BuildTarget.StandaloneWindows64;
        var output = Environment.GetEnvironmentVariable("CAMPUS_BUILD_OUTPUT");
        if (string.IsNullOrEmpty(output)) output = "Builds";
        var options = new BuildPlayerOptions {
            scenes = new[] {"Assets/CampusRush.unity"},
            locationPathName = Path.Combine(output, windows ? "Windows/CampusRush.exe" : "Mac/Campus Rush Enhanced.app"),
            target = target,
            extraScriptingDefines = windows ? new string[0] : new[] {"CAMPUS_CAPTURE"}
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Campus Rush build failed: " + report.summary.result);
    }
}
