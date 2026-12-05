using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildDrinkWhoApk
{
    [MenuItem("DrinkWho/Build APK (DrinkWho.apk)")]
    public static void BuildApk()
    {
        const string iconPath = "Assets/Aset-Game/UI/app_icon_drinkwho.png";
        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceUpdate);
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (iconTex == null)
        {
            Debug.LogError($"[BuildDrinkWhoApk] Gagal memuat icon di {iconPath}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        // Pastikan nama aplikasi, orientasi Landscape, & package name valid
        PlayerSettings.productName = "DrinkWho";
        PlayerSettings.companyName = "DrinkWhoStudio";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.DrinkWhoStudio.DrinkWho");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);

        // Pasang icon default & semua slot icon Android
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
        PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { iconTex }, IconKind.Any);

        var platformKinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
        foreach (var kind in platformKinds)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            for (int i = 0; i < icons.Length; i++)
            {
                int layerCount = Mathf.Max(1, icons[i].minLayerCount);
                var textures = Enumerable.Repeat(iconTex, layerCount).ToArray();
                icons[i].SetTextures(textures);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        EditorUserBuildSettings.buildAppBundle = false;
        AssetDatabase.SaveAssets();

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        System.IO.Directory.CreateDirectory("Builds");
        string outPath = "Builds/DrinkWho.apk";

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildDrinkWhoApk] SUKSES! APK tersimpan di {outPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError($"[BuildDrinkWhoApk] GAGAL! Result={summary.result}, Errors={summary.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
