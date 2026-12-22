using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the downloadable versions into the Build folder, which Git ignores.</summary>
public static class KotobaBuild
{
    private const string Menu = "Kotoba Quest/Xuất bản tải/";

    [MenuItem(Menu + "Kiểm tra mô-đun")]
    private static void Check()
    {
        Report("Android", BuildTargetGroup.Android, BuildTarget.Android);
        Report("Mac", BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
        Report("Windows", BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
    }

    [MenuItem(Menu + "Android")]
    private static void Android()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTargetGroup.Android, BuildTarget.Android, "Build/Android/KotobaQuest.apk");
    }

    [MenuItem(Menu + "Mac")]
    private static void Mac()
    {
        // Runs on both Apple silicon and Intel Macs.
        EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");
        Build(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX, "Build/Mac/KotobaQuest.app");
    }

    [MenuItem(Menu + "Windows")]
    private static void Windows() =>
        Build(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "Build/Windows/KotobaQuest.exe");

    private static void Report(string name, BuildTargetGroup group, BuildTarget target) =>
        Debug.Log($"[KotobaBuild] {name}: {(BuildPipeline.IsBuildTargetSupported(group, target) ? "OK" : "MISSING")}");

    private static void Build(BuildTargetGroup group, BuildTarget target, string path)
    {
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
        {
            Debug.LogError($"[KotobaBuild] {target}: module is not installed in Unity Hub");
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        // The public name is used for the build alone: the Editor keeps saved progress
        // under the project's own name, so changing that for good would lose it.
        var named = NamedBuildTarget.FromBuildTargetGroup(group);
        var product = PlayerSettings.productName;
        var company = PlayerSettings.companyName;
        var id = PlayerSettings.GetApplicationIdentifier(named);
        var icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        var width = PlayerSettings.defaultScreenWidth;
        var height = PlayerSettings.defaultScreenHeight;
        var resizable = PlayerSettings.resizableWindow;
        try
        {
            PlayerSettings.productName = "Kotoba Quest";
            PlayerSettings.companyName = "Team Dev Group 5";
            PlayerSettings.SetApplicationIdentifier(named, "com.teamdevgroup5.kotobaquest");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,
                new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/AppIcon.png") }, IconKind.Any);
            // Counted in pixels, which are half as large on a Retina Mac.
            bool mac = target == BuildTarget.StandaloneOSX;
            PlayerSettings.defaultScreenWidth = mac ? 1920 : 1280;
            PlayerSettings.defaultScreenHeight = mac ? 1116 : 744;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/KotobaQuest.unity" },
                locationPathName = path,
                targetGroup = group,
                target = target,
            });
            Debug.Log($"[KotobaBuild] {target}: {report.summary.result}, errors {report.summary.totalErrors}, {report.summary.totalSize} bytes");
        }
        finally
        {
            PlayerSettings.productName = product;
            PlayerSettings.companyName = company;
            PlayerSettings.SetApplicationIdentifier(named, id);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, icons, IconKind.Any);
            PlayerSettings.defaultScreenWidth = width;
            PlayerSettings.defaultScreenHeight = height;
            PlayerSettings.resizableWindow = resizable;
            AssetDatabase.SaveAssets();
        }
    }
}
