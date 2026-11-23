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
            PlayerSettings.companyName = "polemarxos";
            PlayerSettings.productName = "Evolution";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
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

        static bool Build(string exePath)
        {
            EnsureScene();
            Directory.CreateDirectory(Path.GetDirectoryName(exePath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok ? $"Evolution built: {exePath} ({report.summary.totalSize / 1e6:0} MB)" : $"Build failed: {report.summary.result}");
            return ok;
        }
    }
}
