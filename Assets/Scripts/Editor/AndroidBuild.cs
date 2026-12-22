using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Voidstrike.Editor
{
    /// <summary>
    /// CI / command-line Android builder used by .github/workflows/build-android.yml.
    ///
    ///   Unity -batchmode -executeMethod Voidstrike.Editor.AndroidBuild.BuildAndroid
    ///         -buildFormat apk|aab -androidVersionCode 1
    ///
    /// Generates all scenes first, applies player settings, then builds an
    /// IL2CPP ARM64 APK or an App Bundle (AAB) for Google Play.
    /// </summary>
    public static class AndroidBuild
    {
        [MenuItem("Voidstrike/Build Android APK")]
        public static void BuildApkMenu()
        {
            BuildAndroidInternal("apk", 1);
        }

        [MenuItem("Voidstrike/Build Android AAB")]
        public static void BuildAabMenu()
        {
            BuildAndroidInternal("aab", 1);
        }

        public static void BuildAndroid()
        {
            string format = "apk";
            int versionCode = 1;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildFormat") format = args[i + 1].ToLowerInvariant();
                if (args[i] == "-androidVersionCode") int.TryParse(args[i + 1], out versionCode);
            }
            BuildAndroidInternal(format, versionCode);
        }

        private static void BuildAndroidInternal(string format, int versionCode)
        {
            bool isAab = format == "aab";
            Debug.Log("[Voidstrike] Building Android " + (isAab ? "AAB" : "APK") + " versionCode=" + versionCode);

            SceneBuilder.BuildAllScenes();
            ProjectSetup.ApplyAll(versionCode);

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = isAab;

            string outDir = "Builds/Android";
            System.IO.Directory.CreateDirectory(outDir);
            string location = outDir + "/VoidstrikeRoyale" + (isAab ? ".aab" : ".apk");

            var options = new BuildPlayerOptions
            {
                scenes = GetScenePaths(),
                locationPathName = location,
                target = BuildTarget.Android,
                subtarget = (int)BuildSubtarget.Player,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                string msg = "[Voidstrike] Android build FAILED: " + report.summary.result + " totalErrors=" + report.summary.totalErrors;
                Debug.LogError(msg);
                throw new Exception(msg);
            }
            Debug.Log("[Voidstrike] Android build succeeded: " + location);
        }

        private static string[] GetScenePaths()
        {
            var scenes = EditorBuildSettings.scenes;
            var paths = new string[scenes.Length];
            for (int i = 0; i < scenes.Length; i++) paths[i] = scenes[i].path;
            return paths;
        }
    }
}
