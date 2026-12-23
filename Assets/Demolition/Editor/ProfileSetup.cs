using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace Demolition.EditorTools
{
    /// <summary>Creates the build profiles shown in File > Build Profiles. Existing ones are kept and get the same settings again.</summary>
    public static class ProfileSetup
    {
        public const string AndroidTest = "Android - Phone test", AndroidPlay = "Android - Google Play", WindowsTest = "Windows - Test";

        public static BuildProfile Load(string name) => BuildProfile.GetBuildProfileAtPath($"Assets/Settings/Build Profiles/{name}.asset");

        [MenuItem("Demolition/Setup/Build Profiles")]
        public static void Create()
        {
            bool ok = Make(AndroidTest, "Android", false, false) & Make(AndroidPlay, "Android", false, true) & Make(WindowsTest, "Windows", true, false);
            AssetDatabase.SaveAssets();
            Debug.Log(ok ? "Build profiles ready." : "Some build profiles could not be set up; see the messages above.");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Demolition/Setup/Ad Settings")]
        public static void AdSettingsAsset()
        {
            const string p = "Assets/Demolition/Resources/AdSettings.asset";
            var a = AssetDatabase.LoadAssetAtPath<AdSettings>(p);
            if (a == null) { System.IO.Directory.CreateDirectory("Assets/Demolition/Resources"); AssetDatabase.CreateAsset(a = ScriptableObject.CreateInstance<AdSettings>(), p); AssetDatabase.SaveAssets(); }
            Selection.activeObject = a;
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static bool Make(string name, string platform, bool development, bool appBundle)
        {
            var p = Load(name);
            if (p == null)
            {
                var all = BuildProfile.GetInstalledPlatformModules();
                var info = all.FirstOrDefault(i => i.displayName.StartsWith(platform));   // Unity shows "Android" with a trademark sign
                if (string.IsNullOrEmpty(info.displayName))
                {
                    Debug.LogWarning($"No installed platform called {platform}. Installed: {string.Join(", ", all.Select(i => i.displayName))}");
                    return false;
                }
                BuildProfile.CreateBuildProfile(info.platformGuid, name, null);
                p = Load(name);
                if (p == null) { Debug.LogWarning("Could not create " + name); return false; }
            }
            var so = new SerializedObject(p);
            bool ok = Set(so, "m_Development", development);
            if (platform == "Android") ok &= Set(so, "m_BuildAppBundle", appBundle);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(p);
            return ok;
        }

        static bool Set(SerializedObject so, string field, bool value)
        {
            for (var it = so.GetIterator(); it.Next(true);)
                if (it.name == field && it.propertyType == SerializedPropertyType.Boolean) { it.boolValue = value; return true; }
            Debug.LogWarning($"{so.targetObject.name} has no setting {field}");
            return false;
        }
    }
}
