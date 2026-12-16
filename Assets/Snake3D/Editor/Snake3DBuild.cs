using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace Snake3D.EditorTools
{
    /// <summary>
    /// Project setup + the Android build entry point used by GitHub Actions (GameCI).
    /// Menu: Meadow Snake > Configure Project (creates the scene, sets Android player settings and the icon).
    /// </summary>
    public static class Snake3DBuild
    {
        const string ScenePath = "Assets/Snake3D/Scenes/Main.unity";
        const string IconPath = "Assets/Snake3D/Icon/icon.png";
        const string IconBgPath = "Assets/Snake3D/Icon/icon_bg.png";
        const string IconFgPath = "Assets/Snake3D/Icon/icon_fg.png";

        [MenuItem("Meadow Snake/Configure Project")]
        public static void Configure()
        {
            EnsureScene();

            PlayerSettings.productName = "Meadow Snake";
            PlayerSettings.companyName = "polemarxos";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.polemarxos.meadowsnake");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.forceInternetPermission = true; // online play (MQTT over TCP)

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.36f, 0.66f, 0.25f);
            PlayerSettings.runInBackground = false;

            ApplyIcons();
            KeepInstancing();
            AssetDatabase.SaveAssets();
            Debug.Log("[MeadowSnake] Project configured.");
        }

        /// <summary>
        /// Devour draws its thousands of objects with GPU instancing. The game's material is made at runtime, so Unity
        /// would strip the shader's instancing variants from the build and nothing would show. Keep them: a material asset
        /// with instancing on (in Resources, so it ships) plus "keep all" instancing variants.
        /// </summary>
        static void KeepInstancing()
        {
            InstancedMat("LowPoly", "LowPolyInstanced");
            InstancedMat("LowPolyFade", "LowPolyFadeInstanced");
            try
            {
                var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
                if (all == null || all.Length == 0) return;
                var gs = new SerializedObject(all[0]);
                var p = gs.FindProperty("m_InstancingStripping");
                if (p != null) { p.intValue = 2; gs.ApplyModifiedPropertiesWithoutUndo(); } // 2 = Keep All
            }
            catch (Exception ex) { Debug.LogWarning("[MeadowSnake] Could not set instancing stripping: " + ex.Message); }
        }

        static void InstancedMat(string shader, string mat)
        {
            string matPath = "Assets/Snake3D/Resources/" + mat + ".mat";
            var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Snake3D/Resources/" + shader + ".shader");
            if (sh == null) { Debug.LogWarning("[MeadowSnake] " + shader + " shader not found for the instanced material"); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = sh;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        static Texture2D LoadTex(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && (imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled || !imp.alphaIsTransparency))
            {
                imp.textureType = TextureImporterType.Default;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ApplyIcons()
        {
            var icon = LoadTex(IconPath);
            if (icon == null) { Debug.LogWarning("[MeadowSnake] icon missing: " + IconPath); return; }
            var bg = LoadTex(IconBgPath);
            var fg = LoadTex(IconFgPath);

            // Default icon (used by every platform unless overridden)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

#if UNITY_ANDROID
            // Android: legacy, round and adaptive (background + foreground layers) icons
            SetKind(AndroidPlatformIconKind.Legacy, icon, null);
            SetKind(AndroidPlatformIconKind.Round, icon, null);
            if (bg != null && fg != null) SetKind(AndroidPlatformIconKind.Adaptive, bg, fg);
#endif
        }

        static void SetKind(PlatformIconKind kind, Texture2D layer0, Texture2D layer1)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var pi in icons)
            {
                if (layer1 != null && pi.maxLayerCount >= 2) pi.SetTextures(layer0, layer1);
                else pi.SetTexture(layer0);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Entry point for CI: -executeMethod Snake3D.EditorTools.Snake3DBuild.BuildAndroid</summary>
        public static void BuildAndroid()
        {
            Configure();

            string path = Arg("-customBuildPath") ?? "Builds/Android/MeadowSnake.apk";
            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path = Path.Combine(path, "MeadowSnake.apk");
            if (int.TryParse(Arg("-androidVersionCode"), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            // Signing: CI must use the permanent key (a throwaway debug key would block updates on phones)
            string ks = Arg("-androidKeystoreName"), ksPass = Arg("-androidKeystorePass");
            string alias = Arg("-androidKeyaliasName"), aliasPass = Arg("-androidKeyaliasPass");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = aliasPass;
                Debug.Log("[MeadowSnake] Signing with the release key");
            }
            else if (Arg("-customBuildPath") != null)
            {
                Debug.LogError("[MeadowSnake] No release signing key (secrets ANDROID_KEYSTORE_BASE64 / ANDROID_KEYSTORE_PASS). Build stopped so no wrongly signed APK is published.");
                EditorApplication.Exit(1);
                return;
            }
            string ver = Arg("-versionName");
            if (!string.IsNullOrEmpty(ver)) PlayerSettings.bundleVersion = ver;
            EditorUserBuildSettings.buildAppBundle = path.EndsWith(".aab");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Debug.Log("[MeadowSnake] Build " + report.summary.result + " -> " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Desktop copy for the store-screenshot workflow (run with -shots &lt;dir&gt;).</summary>
        public static void BuildLinux()
        {
            Configure();
            string path = Arg("-customBuildPath") ?? "Builds/Linux/MeadowSnake.x86_64";
            if (!path.EndsWith(".x86_64")) path = Path.Combine(path, "MeadowSnake.x86_64");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 2340;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            });
            Debug.Log("[MeadowSnake] Linux build " + report.summary.result + " -> " + path);
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
