using System;
using System.IO;
using System.Reflection;
using NutCrown.Audio;
using NutCrown.Core;
using NutCrown.Data;
using NutCrown.Monetization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if NUTCROWN_URP
using UnityEngine.Rendering.Universal;
#endif
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

namespace NutCrown.EditorTools
{
    /// <summary>
    /// One-click project configuration (runs automatically the first time the project is
    /// opened, and from the menu Nut Crown > Run Project Setup):
    ///  1. Android player settings: portrait, IL2CPP, ARM64+ARMv7, package id, min SDK 24
    ///  2. Input handling compatible with the classic Input Manager
    ///  3. URP asset created and assigned (if the URP package is installed)
    ///  4. TextMeshPro Essential Resources imported
    ///  5. Base materials and ScriptableObject configs under Assets/Resources/NutCrown
    ///  6. Assets/Scenes/Main.unity with the GameBootstrapper, added to Build Settings
    /// Every step is idempotent and never overwrites assets that already exist.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string MarkerPath = "ProjectSettings/NutCrownSetup.txt";
        private const int SetupVersion = 2;
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ResourcesDir = "Assets/Resources/NutCrown";
        private const string SettingsDir = "Assets/Settings";

        public const string DefaultPackageId = "com.nutcrownstudio.nutcrown3d";

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoRun;
        }

        private static void AutoRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath) && File.ReadAllText(MarkerPath).Trim() == SetupVersion.ToString())
            {
                // TMP's importer is asynchronous, so a batch-mode run can quit before it lands:
                // keep retrying on later editor launches until the essentials exist.
                if (!TmpEssentialsPresent()) ImportTmpEssentials();
                return;
            }
            Run();
        }

        [MenuItem("Nut Crown/Run Project Setup", priority = 0)]
        public static void Run()
        {
            Debug.Log("[NutCrown] Running project setup...");
            ConfigurePlayer();
            EnsureInputHandling();
            EnsureRenderPipeline();
            ImportTmpEssentials();
            CreateResourceAssets();
            CreateMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.WriteAllText(MarkerPath, SetupVersion.ToString());
            Debug.Log("[NutCrown] Project setup complete. Open Assets/Scenes/Main.unity and press Play.");
        }

        // ------------------------------------------------------------------ 1. Player
        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "NutCrown Studio";
            PlayerSettings.productName = "Nut Crown 3D";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "1.0.0";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;

#if UNITY_2021_2_OR_NEWER
            NamedBuildTarget android = NamedBuildTarget.Android;
            if (IsPlaceholderPackageId(PlayerSettings.GetApplicationIdentifier(android)))
                PlayerSettings.SetApplicationIdentifier(android, DefaultPackageId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
#else
            if (IsPlaceholderPackageId(PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)))
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, DefaultPackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            // Unity 6.3 itself requires API 25+, so this only raises older defaults.
            if ((int)PlayerSettings.Android.minSdkVersion < 24) PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);
            PlayerSettings.runInBackground = false;
        }

        /// <summary>
        /// True for an id the user has not chosen: empty, Unity's "com.DefaultCompany..." template,
        /// or the id Unity derives from company + product name (e.g. com.NutCrownStudio.NutCrown3D).
        /// A custom id set by the user is never replaced.
        /// </summary>
        private static bool IsPlaceholderPackageId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany")) return true;
            string derived = "com." + PlayerSettings.companyName.Replace(" ", "") + "." + PlayerSettings.productName.Replace(" ", "");
            return string.Equals(id, derived, StringComparison.OrdinalIgnoreCase) && id != DefaultPackageId;
        }

        // ------------------------------------------------------------------ 2. Input
        /// <summary>
        /// The game reads touches through the classic Input Manager. If the project is set to
        /// "Input System Package (New)" only, switch to "Both" (an editor restart is needed).
        /// </summary>
        private static void EnsureInputHandling()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            SerializedProperty prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue == 1)
            {
                prop.intValue = 2; // Both
                so.ApplyModifiedProperties();
                Debug.LogWarning("[NutCrown] Active Input Handling set to 'Both'. Please restart the Unity editor.");
            }
        }

        // ------------------------------------------------------------------ 3. URP
        private static void EnsureRenderPipeline()
        {
#if NUTCROWN_URP
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            EnsureFolder(SettingsDir);
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, SettingsDir + "/NutCrown_UniversalRenderer.asset");
            UniversalRenderPipelineAsset urp = UniversalRenderPipelineAsset.Create(rendererData);
            urp.msaaSampleCount = 4;
            urp.shadowDistance = 25f;
            urp.supportsHDR = false;
            AssetDatabase.CreateAsset(urp, SettingsDir + "/NutCrown_URP.asset");
            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log("[NutCrown] Created and assigned URP asset (Assets/Settings/NutCrown_URP.asset).");
#else
            Debug.Log("[NutCrown] URP package not installed: using the Built-in render pipeline (the game supports both).");
#endif
        }

        // ------------------------------------------------------------------ 4. TMP
        /// <summary>Imports TMP Essential Resources without the interactive dialog (via reflection, version-safe).</summary>
        private static void ImportTmpEssentials()
        {
            if (TmpEssentialsPresent()) return;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("TMPro.TMP_PackageResourceImporter");
                if (t == null) continue;
                MethodInfo m = t.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static);
                if (m != null && m.GetParameters().Length == 3)
                {
                    m.Invoke(null, new object[] { true, false, false });
                    Debug.Log("[NutCrown] Imported TextMeshPro Essential Resources.");
                    return;
                }
            }
            Debug.LogWarning("[NutCrown] Please import TMP Essentials: Window > TextMeshPro > Import TMP Essential Resources.");
        }

        private static bool TmpEssentialsPresent() =>
            File.Exists(TmpSettingsPath) || Resources.Load("TMP Settings") != null;

        // ------------------------------------------------------------------ 5. Assets
        private static void CreateResourceAssets()
        {
            EnsureFolder(ResourcesDir);
            bool urp = GraphicsSettings.defaultRenderPipeline != null;
            string litShader = urp ? "Universal Render Pipeline/Lit" : "Standard";
            CreateMaterial(ResourcesDir + "/LitBase.mat", litShader);
            CreateMaterial(ResourcesDir + "/UnlitTransparent.mat", "Sprites/Default");

            CreateAsset<GameConfig>(ResourcesDir + "/GameConfig.asset");
            CreateAsset<LevelCatalog>(ResourcesDir + "/LevelCatalog.asset");
            CreateAsset<NutColorPalette>(ResourcesDir + "/NutColorPalette.asset");
            CreateAsset<AdsConfig>(ResourcesDir + "/AdsConfig.asset");
            CreateAsset<SoundSettings>(ResourcesDir + "/SoundSettings.asset");
        }

        private static void CreateMaterial(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[NutCrown] Shader '{shaderName}' not found for {path}");
                return;
            }
            if (existing != null)
            {
                if (existing.shader != shader)
                {
                    existing.shader = shader; // pipeline changed: keep material in sync
                    EditorUtility.SetDirty(existing);
                }
                return;
            }
            AssetDatabase.CreateAsset(new Material(shader), path);
        }

        private static void CreateAsset<T>(string path) where T : ScriptableObject
        {
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
        }

        // ------------------------------------------------------------------ 6. Scene
        private static void CreateMainScene()
        {
            if (!File.Exists(ScenePath))
            {
                EnsureFolder("Assets/Scenes");
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("NutCrown Bootstrapper");
                go.AddComponent<GameBootstrapper>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[NutCrown] Created " + ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
