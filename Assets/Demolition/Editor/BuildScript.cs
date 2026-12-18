using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Demolition.EditorTools
{
    public static class BuildScript
    {
        static readonly string[] Scenes = { "Assets/Scenes/Main.unity" };

        [MenuItem("Demolition/Build/Windows test build")]
        public static void BuildWindows()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;   // the -demoshots driver must keep going without focus
            var r = BuildPipeline.BuildPlayer(Scenes, "Build/Win/Demolition.exe", BuildTarget.StandaloneWindows64, BuildOptions.Development);
            Debug.Log($"Windows build: {r.summary.result}, {r.summary.totalErrors} errors");
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Android test APK (debug-signed). The store build needs a release keystore and an .aab.</summary>
        [MenuItem("Demolition/Build/Android test APK")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(Scenes, "Build/Android/Demolition.apk", BuildTarget.Android, BuildOptions.Development);
            Debug.Log($"Android build: {r.summary.result}, {r.summary.totalErrors} errors");
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
