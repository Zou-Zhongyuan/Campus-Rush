using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildGame
{
    public static void Build()
    {
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, "-campusTarget");
        var requested = index < 0 ? Environment.GetEnvironmentVariable("CAMPUS_TARGET") : args.ElementAtOrDefault(index + 1);
        var target = EditorUserBuildSettings.activeBuildTarget;
        switch (requested?.ToLowerInvariant())
        {
            case null when index < 0: break;
            case "mac": target = BuildTarget.StandaloneOSX; break;
            case "windows": target = BuildTarget.StandaloneWindows64; break;
            case "webgl": target = BuildTarget.WebGL; break;
            default: throw new ArgumentException("Choose mac, windows or webgl for the Campus Rush build target.");
        }
        string relativePath, module;
        switch (target)
        {
            case BuildTarget.StandaloneOSX: relativePath = "Mac/CampusRush_v3.app"; module = "Mac Build Support"; break;
            case BuildTarget.StandaloneWindows64: relativePath = "Windows/CampusRush.exe"; module = "Windows Build Support (Mono)"; break;
            case BuildTarget.WebGL: relativePath = "WebGL"; module = "WebGL Build Support"; break;
            default: throw new ArgumentException("Unsupported Campus Rush target: " + target);
        }
        var group = BuildPipeline.GetBuildTargetGroup(target);
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
            throw new InvalidOperationException($"Install {module} via Unity Hub > Installs > Add modules for Unity {Application.unityVersion}.");
        bool capture = args.Contains("-campusCaptureBuild");
        if (PlayerSettings.GetScriptingDefineSymbolsForGroup(group).Split(';').Contains("CAMPUS_CAPTURE"))
            throw new InvalidOperationException("Remove CAMPUS_CAPTURE from Player Settings. Use -campusCaptureBuild for a capture player.");
        CreateScenes.Verify();
        var root = Environment.GetEnvironmentVariable("CAMPUS_BUILD_OUTPUT") ?? "Builds";
        var options = new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = Path.Combine(root, capture ? "Capture" : "", relativePath),
            target = target,
            extraScriptingDefines = capture ? new[] { "CAMPUS_CAPTURE" } : Array.Empty<string>()
        };
        var report = target == BuildTarget.WebGL ? BuildBrowser(options) : BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Campus Rush build failed: " + report.summary.result);
        if (!capture)
        {
            string folder = target == BuildTarget.WebGL ? options.locationPathName : Path.GetDirectoryName(options.locationPathName);
            foreach (string path in Directory.GetDirectories(folder))
            {
                if (!path.EndsWith("_BurstDebugInformation_DoNotShip", StringComparison.Ordinal) &&
                    !path.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame", StringComparison.Ordinal)) continue;
                Directory.Delete(path, true);
                Debug.Log("Removed release debug folder: " + path);
            }
        }
        Debug.Log($"Campus Rush {(capture ? "capture" : "release")} build succeeded: {options.locationPathName}");
    }

    static BuildReport BuildBrowser(BuildPlayerOptions options)
    {
        // Pages cannot set Content-Encoding for Unity assets. Use the loader's gzip fallback.
        var compression = PlayerSettings.WebGL.compressionFormat;
        var fallback = PlayerSettings.WebGL.decompressionFallback;
        var hashes = PlayerSettings.WebGL.nameFilesAsHashes;
        const string font = "Assets/Resources/CampusWeb.ttf";
        if (File.Exists(font) || File.Exists(font + ".meta"))
            throw new InvalidOperationException("Refusing to overwrite " + font);
        File.Copy("Tools/WebGL/CampusWeb.ttf", font);
        try
        {
            AssetDatabase.ImportAsset(font, ImportAssetOptions.ForceSynchronousImport);
            if (!Resources.Load<Font>("CampusWeb")) throw new InvalidOperationException("Web font import failed");
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            return BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.nameFilesAsHashes = hashes;
            AssetDatabase.DeleteAsset(font);
        }
    }
}
