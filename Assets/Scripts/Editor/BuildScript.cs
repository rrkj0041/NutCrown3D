using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NutCrown.EditorTools
{
    /// <summary>
    /// Android build entry points, usable from the menu or the command line:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod NutCrown.EditorTools.BuildScript.BuildAndroidApk
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod NutCrown.EditorTools.BuildScript.BuildAndroidAab
    /// Release signing is read from environment variables (never stored in the project):
    ///   NUTCROWN_KEYSTORE, NUTCROWN_KEYSTORE_PASS, NUTCROWN_KEY_ALIAS, NUTCROWN_KEY_PASS
    /// Without them, the debug keystore is used (fine for testing, not for Google Play).
    /// </summary>
    public static class BuildScript
    {
        private const string OutputDir = "Builds/Android";

        [MenuItem("Nut Crown/Build Android APK (test)", priority = 20)]
        public static void BuildAndroidApk() => Build(false);

        [MenuItem("Nut Crown/Build Android App Bundle (AAB, release)", priority = 21)]
        public static void BuildAndroidAab() => Build(true);

        /// <summary>
        /// Windows desktop build: a portrait 540x960 resizable window, mouse acts as touch.
        /// Output: Builds/Windows/NutCrown3D.exe (ship the whole folder, not just the .exe).
        /// </summary>
        [MenuItem("Nut Crown/Build Windows (PC)", priority = 30)]
        public static void BuildWindows()
        {
            ProjectSetup.ConfigurePlayer();
            if (!File.Exists(ProjectSetup.ScenePath)) ProjectSetup.Run();

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            const string dir = "Builds/Windows";
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Path.Combine(dir, "NutCrown3D.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NutCrown] Windows build succeeded: {options.locationPathName}");
            }
            else
            {
                Debug.LogError($"[NutCrown] Windows build {report.summary.result} with {report.summary.totalErrors} error(s).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void Build(bool appBundle)
        {
            ProjectSetup.ConfigurePlayer();
            if (!File.Exists(ProjectSetup.ScenePath)) ProjectSetup.Run();

            EditorUserBuildSettings.buildAppBundle = appBundle;
            ApplySigningFromEnvironment();

            Directory.CreateDirectory(OutputDir);
            string file = Path.Combine(OutputDir, appBundle ? "NutCrown3D.aab" : "NutCrown3D.apk");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = file,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NutCrown] Build succeeded: {file} ({summary.totalSize / (1024f * 1024f):F1} MB) in {summary.totalTime}");
            }
            else
            {
                Debug.LogError($"[NutCrown] Build {summary.result} with {summary.totalErrors} error(s).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void ApplySigningFromEnvironment()
        {
            string keystore = Environment.GetEnvironmentVariable("NUTCROWN_KEYSTORE");
            if (string.IsNullOrEmpty(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.Log("[NutCrown] No NUTCROWN_KEYSTORE set: signing with the debug keystore.");
                return;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("NUTCROWN_KEYSTORE_PASS") ?? "";
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("NUTCROWN_KEY_ALIAS") ?? "";
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("NUTCROWN_KEY_PASS") ?? "";
        }
    }
}
