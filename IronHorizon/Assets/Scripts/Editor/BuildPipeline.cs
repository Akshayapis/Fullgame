using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.EditorTools
{
    /// <summary>Automated Android APK / AAB build pipeline for CI and command-line Unity 6.</summary>
    public static class BuildPipeline
    {
        private const string ApplicationId = "com.pro.game.BattlegroundSurvival";

        [MenuItem("IronHorizon/Build/Android APK")]
        public static void BuildAPK() { Build(false); }

        [MenuItem("IronHorizon/Build/Android AAB")]
        public static void BuildAAB() { Build(true); }

        [MenuItem("IronHorizon/Build/Build APK + AAB")]
        public static void BuildAll()
        {
            Build(false);
            Build(true);
        }

        [MenuItem("IronHorizon/Setup/Configure Android Player Settings")]
        public static void ConfigureProject()
        {
            PlayerSettings.companyName = GameConstants.StudioName;
            PlayerSettings.productName = "Iron Horizon: Battle Royale";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, ApplicationId);
            PlayerSettings.defaultScreenOrientation = ScreenOrientation.SensorLandscape;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.sustainedPerformanceMode = true;
            PlayerSettings.Android.resizableWindow = false;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_1);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Master);
            PlayerSettings.bundleVersion = GetEnv("IH_VERSION_NAME", "1.0.0");

            int code;
            if (int.TryParse(GetEnv("IH_VERSION_CODE", "1"), out code))
                PlayerSettings.Android.bundleVersionCode = code;

            string keystore = GetEnv("IH_KEYSTORE_PATH", "");
            if (!string.IsNullOrEmpty(keystore) && File.Exists(keystore))
            {
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = GetEnv("IH_KEYSTORE_PASS", "");
                PlayerSettings.Android.keyaliasName = GetEnv("IH_KEYALIAS_NAME", "");
                PlayerSettings.Android.keyaliasPass = GetEnv("IH_KEYALIAS_PASS", "");
            }

            ConfigureTextureImportSettings();
            if (SceneSetupMissing()) SceneSetup.CreateAllScenes();
            AssetDatabase.SaveAssets();
        }

        private static bool SceneSetupMissing()
        {
            return !File.Exists("Assets/Scenes/Boot.unity") || !File.Exists("Assets/Scenes/Lobby.unity");
        }

        private static void ConfigureTextureImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool isUi = path.Contains("/UI/");
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = isUi ? 2048 : 256;
                importer.mipmapEnabled = !isUi;
                importer.wrapMode = isUi ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.textureCompression = isUi ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static void Build(bool appBundle)
        {
            ConfigureProject();
            string outputDir = GetEnv("IH_OUTPUT_DIR", Path.Combine(Directory.GetCurrentDirectory(), "Builds"));
            Directory.CreateDirectory(outputDir);
            string baseName = "IronHorizon_v" + PlayerSettings.bundleVersion + "_" + PlayerSettings.Android.bundleVersionCode;
            string fileName = appBundle ? baseName + ".aab" : baseName + ".apk";
            string outputPath = Path.Combine(outputDir, fileName);

            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.development = GetEnv("IH_DEVELOPMENT", "0") == "1";
            BuildOptions options = BuildOptions.None;
            if (EditorUserBuildSettings.development) options |= BuildOptions.Development;

            string[] scenes = GetEnabledScenes();
            BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(scenes, outputPath, BuildTarget.Android, options);
            BuildSummary summary = report.summary;
            Debug.Log("[IronHorizon] " + (appBundle ? "AAB" : "APK") + " build " + summary.result +
                      " -> " + outputPath + " (" + summary.totalSize + " bytes, " + summary.totalTime + ")");

            if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static string[] GetEnabledScenes()
        {
            List<string> result = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.enabled && File.Exists(s.path)) result.Add(s.path);
            if (result.Count == 0)
            {
                SceneSetup.CreateAllScenes();
                foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                    if (s.enabled) result.Add(s.path);
            }
            return result.ToArray();
        }

        private static string GetEnv(string key, string fallback)
        {
            string val = Environment.GetEnvironmentVariable(key);
            return string.IsNullOrEmpty(val) ? fallback : val;
        }
    }
}
