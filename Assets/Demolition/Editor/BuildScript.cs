using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Demolition.EditorTools
{
    public static class BuildScript
    {
        /// <summary>Development player for the scripted play-through (see DemoDriver).</summary>
        [MenuItem("Demolition/Build/Windows test build")]
        public static void BuildWindows()
        {
            bool bg = PlayerSettings.runInBackground;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.runInBackground = true;
            Build("Build/Win/Demolition.exe", ProfileSetup.WindowsTest);
            PlayerSettings.runInBackground = bg;
        }

        /// <summary>Release build signed with the debug key: install it on a phone to test.</summary>
        [MenuItem("Demolition/Build/Android APK (test on a phone)")]
        public static void BuildAndroid() => Build("Build/Android/Demolition.apk", ProfileSetup.AndroidTest);

        /// <summary>Google Play bundle. Set your own keystore first: Project Settings > Player > Publishing Settings.</summary>
        [MenuItem("Demolition/Build/Android bundle (Google Play)")]
        public static void BuildBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore) Debug.LogWarning("No release keystore is set. Google Play will reject this bundle until you sign it with your own key.");
            var ads = Resources.Load<AdSettings>("AdSettings");
            if (ads != null && ads.openTestSuite)
            {
                Debug.LogError("Turn off Open Test Suite in Assets/Demolition/Resources/AdSettings before building for Google Play.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Build("Build/Android/Demolition.aab", ProfileSetup.AndroidPlay);
        }

        static void Build(string path, string profileName)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions { buildProfile = ProfileSetup.Load(profileName), locationPathName = path });
            Debug.Log($"{profileName} build: {r.summary.result}, {r.summary.totalErrors} errors, {r.summary.totalTime.TotalSeconds:0} s");
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>App icon, splash and Android release settings. Safe to run again.</summary>
        [MenuItem("Demolition/Setup/Release Settings")]
        public static void ReleaseSettings()
        {
            const string dir = "Assets/Demolition/Icon";
            Directory.CreateDirectory(dir);
            var icon = IconArt.Save(dir + "/Icon.png", true, true);
            var fore = IconArt.Save(dir + "/IconForeground.png", false, true);
            var back = IconArt.Save(dir + "/IconBackground.png", true, false);

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var i in icons) { if (i.maxLayerCount >= 2) i.SetTextures(back, fore); else i.SetTexture(icon); }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }

            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(.114f, .082f, .251f);
            PlayerSettings.bundleVersion = "1.0.2"; PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
            Debug.Log("Release settings applied.");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
