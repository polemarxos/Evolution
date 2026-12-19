using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Evolution.EditorTools
{
    /// <summary>One-click Windows build, plus the entry point used by the GitHub build.</summary>
    [InitializeOnLoad]
    public static class BuildTools
    {
        const string ScenePath = "Assets/Evolution/Scenes/Main.unity";

        static BuildTools()
        {
            // First time the project opens: make the main scene so pressing Play just works.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                if (!File.Exists(ScenePath)) { EnsureScene(); EditorSceneManager.OpenScene(ScenePath); }
            };
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Evolution").AddComponent<Evolution.Game.EvolutionGame>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EnsureRenderingAssets();
            AnimRetarget.Ensure();
            PlayerSettings.companyName = "polemarxos";
            PlayerSettings.productName = "Evolution";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            // the game's icon (window, taskbar, the .exe): a cave mouth open on the night sky, a fire, two couples
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Evolution/Icon/icon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            // The release number from CI, so the game can tell whether a newer release exists.
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildVersion") PlayerSettings.bundleVersion = args[i + 1];
            // Update access: the token comes from a CI secret, is scrambled into a resource for this build only,
            // and is never written into the repository.
            string token = null;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-updateToken") token = args[i + 1];
            string tokenFile = "Assets/Evolution/Resources/u.bytes";
            if (!string.IsNullOrEmpty(token) && !token.StartsWith("-"))
            {
                File.WriteAllBytes(tokenFile, Evolution.Game.Updater.Scramble(System.Text.Encoding.UTF8.GetBytes(token.Trim())));
                AssetDatabase.ImportAsset(tokenFile);
            }
        }

        /// <summary>
        /// The game makes its materials in code, so Unity cannot see which shader variants are needed and strips them from
        /// the build (that is what made all plants invisible in 0.1.x). These saved materials and settings keep them.
        /// </summary>
        public static void EnsureRenderingAssets()
        {
            const string dir = "Assets/Evolution/Resources/Materials";
            Directory.CreateDirectory(dir);
            void Mat(string name, string shader, bool instancing, params string[] keywords)
            {
                string path = $"{dir}/{name}.mat";
                var sh = Shader.Find(shader);
                if (sh == null) { Debug.LogWarning("Missing shader " + shader); return; }
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                m.shader = sh;
                m.enableInstancing = instancing;
                foreach (var k in keywords) m.EnableKeyword(k);
                EditorUtility.SetDirty(m);
            }
            Mat("Keep_Lit", "Evolution/Lit", true);
            Mat("Keep_Foliage", "Evolution/Foliage", true);
            Mat("Keep_Textured", "Evolution/Textured", true);
            Mat("Keep_Terrain", "Evolution/Terrain", false);
            Mat("Keep_Water", "Evolution/Water", false);
            Mat("Keep_Sky", "Evolution/Sky", false);
            Mat("Keep_Particle", "Evolution/Particle", false);
            Mat("Keep_Triplanar", "Evolution/Triplanar", true);
            Mat("Keep_Post", "Hidden/Evolution/Post", false);
            Mat("Keep_Standard", "Standard", true, "_NORMALMAP");
            Mat("Keep_StandardCutout", "Standard", false, "_NORMALMAP", "_ALPHATEST_ON");
            Mat("Keep_StandardCutoutPlain", "Standard", false, "_ALPHATEST_ON");
            Mat("Keep_StandardFade", "Standard", false, "_NORMALMAP", "_ALPHABLEND_ON");     // people fading in and out
            Mat("Keep_StandardFadePlain", "Standard", false, "_ALPHABLEND_ON");
            Mat("Keep_StandardEmission", "Standard", false, "_NORMALMAP", "_EMISSION");      // cave rock with sky fill
            AssetDatabase.SaveAssets();

            // Keep every instancing variant and the linear fog variant.
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs != null && gs.Length > 0)
            {
                var so = new SerializedObject(gs[0]);
                var inst = so.FindProperty("m_InstancingStripping"); if (inst != null) inst.intValue = 2;   // Keep all
                var fog = so.FindProperty("m_FogStripping"); if (fog != null) fog.intValue = 1;             // Custom
                var lin = so.FindProperty("m_FogKeepLinear"); if (lin != null) lin.boolValue = true;
                var exp = so.FindProperty("m_FogKeepExp"); if (exp != null) exp.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            QualitySettings.shadowDistance = 400f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.lodBias = 2f;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.antiAliasing = 4;
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        [MenuItem("Evolution/Build Windows EXE")]
        public static void BuildWindowsMenu()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "Evolution.exe"));
            if (Build(path)) EditorUtility.RevealInFinder(path);
        }

        [MenuItem("Evolution/Open Main Scene")]
        public static void OpenMain() { EnsureScene(); EditorSceneManager.OpenScene(ScenePath); }

        /// <summary>Called by the GitHub Actions build (game-ci) with -customBuildPath.</summary>
        public static void BuildWindowsCI()
        {
            string path = null;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-customBuildPath") path = args[i + 1];
            if (string.IsNullOrEmpty(path)) path = "Build/StandaloneWindows64/Evolution.exe";
            if (!path.EndsWith(".exe")) path = Path.Combine(path, "Evolution.exe");
            bool ok = Build(path);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Linux player used only by the screenshot test in CI (runs on a virtual screen).</summary>
        public static void BuildLinuxCI()
        {
            string path = null;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-customBuildPath") path = args[i + 1];
            if (string.IsNullOrEmpty(path)) path = "Build/StandaloneLinux64/Evolution.x86_64";
            if (!path.EndsWith(".x86_64")) path = Path.Combine(path, "Evolution.x86_64");
            bool ok = Build(path, BuildTarget.StandaloneLinux64);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(string exePath, BuildTarget target = BuildTarget.StandaloneWindows64)
        {
            EnsureScene();
            Directory.CreateDirectory(Path.GetDirectoryName(exePath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = target,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok ? $"Evolution built: {exePath} ({report.summary.totalSize / 1e6:0} MB)" : $"Build failed: {report.summary.result}");
            return ok;
        }
    }
}
