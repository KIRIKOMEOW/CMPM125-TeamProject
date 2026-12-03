using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class NightShiftRelease
{
    public static void Configure()
    {
        PlayerSettings.companyName = "Night Shift Team";
        PlayerSettings.productName = "Night Shift";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/AppIcons" }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed) continue;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        AssignIcons(NamedBuildTarget.Unknown);
        AssignIcons(NamedBuildTarget.Standalone);
        PlayerSettings.WebGL.template = "PROJECT:Itch";
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 540;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        AssetDatabase.SaveAssets();
        Debug.Log($"RELEASE_SETTINGS company={PlayerSettings.companyName} product={PlayerSettings.productName} splash={PlayerSettings.SplashScreen.show}");
    }

    private static void AssignIcons(NamedBuildTarget target)
    {
        var sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
        if (sizes.Length == 0) return;
        var icons = new Texture2D[sizes.Length];
        for (int i = 0; i < sizes.Length; i++)
        {
            string path = $"Assets/Art/AppIcons/Kestrel-{Mathf.Min(sizes[i], 256)}.png";
            icons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icons[i] == null) throw new FileNotFoundException("Missing player icon", path);
        }
        PlayerSettings.SetIcons(target, icons, IconKind.Application);
        Debug.Log($"RELEASE_ICONS {target.TargetName} {string.Join(",", sizes)}");
    }

    public static void Windows() => Build(BuildTarget.StandaloneWindows64);
    public static void Web() => Build(BuildTarget.WebGL);

    private static void Build(BuildTarget target)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use the batch release build.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
            throw new NotSupportedException($"Install {target} support for this Unity version.");
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-releaseOut");
        string path = at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException("Expected an absolute player output path after -releaseOut.");
        if (PlayerSettings.productName != "Night Shift" || PlayerSettings.companyName != "Night Shift Team")
            throw new InvalidOperationException("Run NightShiftRelease.Configure first.");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/NightShift.unity" },
            target = target,
            locationPathName = path,
            options = BuildOptions.StrictMode
        });
        var result = report.summary;
        Debug.Log($"RELEASE_BUILD {target} {result.result} errors={result.totalErrors} warnings={result.totalWarnings} bytes={result.totalSize} options={result.options}");
        if (result.result != BuildResult.Succeeded || (result.options & BuildOptions.Development) != 0)
            throw new InvalidOperationException("Release player build failed.");
    }
}
