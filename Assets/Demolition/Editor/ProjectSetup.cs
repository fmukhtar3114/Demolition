using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Demolition.EditorTools
{
    /// <summary>One-time project setup: job assets, catalog, main scene, build settings. Safe to run again (keeps tuned assets).</summary>
    public static class ProjectSetup
    {
        const string JobsDir = "Assets/Demolition/Jobs";
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Demolition/Setup/Create Job Assets")]
        public static void CreateJobAssets()
        {
            Directory.CreateDirectory(JobsDir);
            var cat = AssetDatabase.LoadAssetAtPath<JobCatalog>(JobHarness.CatalogPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<JobCatalog>();
                AssetDatabase.CreateAsset(cat, JobHarness.CatalogPath);
            }
            cat.jobs.Clear();
            foreach (var j in JobLibrary.CreateAll())
            {
                string p = $"{JobsDir}/{j.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<JobData>(p);
                if (existing == null) { AssetDatabase.CreateAsset(j, p); existing = j; }
                cat.jobs.Add(existing);
            }
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            Debug.Log($"Job catalog has {cat.jobs.Count} jobs.");
        }

        [MenuItem("Demolition/Setup/Create Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.12f);
            camGo.transform.position = new Vector3(3.6f, 3.6f, -10f);
            camGo.AddComponent<AudioListener>();
            var game = new GameObject("Game");
            var gc = game.AddComponent<GameController>();
            gc.catalog = AssetDatabase.LoadAssetAtPath<JobCatalog>(JobHarness.CatalogPath);
            gc.mainCamera = cam;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Main scene created.");
        }

        const string AudioDir = "Assets/Demolition/Audio";

        /// <summary>Import settings for the clips, the SoundSet asset, and its link in the main scene. Keeps clips you swapped in.</summary>
        [MenuItem("Demolition/Setup/Sounds")]
        public static void SetupSounds()
        {
            string p = AudioDir + "/SoundSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<View.SoundSet>(p);
            if (set == null) { set = ScriptableObject.CreateInstance<View.SoundSet>(); AssetDatabase.CreateAsset(set, p); }
            foreach (var f in typeof(View.SoundSet).GetFields())
            {
                bool music = f.Name.StartsWith("music");
                string clip = $"{AudioDir}/{(music ? "music_" + f.Name.Substring(5).ToLowerInvariant() : f.Name)}.wav";
                if (!(AssetImporter.GetAtPath(clip) is AudioImporter ai)) continue;
                var s = ai.defaultSampleSettings;
                s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                s.quality = .7f; s.preloadAudioData = true;
                ai.defaultSampleSettings = s; ai.SaveAndReimport();
                if (!(f.GetValue(set) as AudioClip)) f.SetValue(set, AssetDatabase.LoadAssetAtPath<AudioClip>(clip));
            }
            EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // load again: opening a scene can unload the asset
            Object.FindAnyObjectByType<GameController>().soundSet = AssetDatabase.LoadAssetAtPath<View.SoundSet>(p);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Sounds ready.");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static void BatchSetup()
        {
            CreateJobAssets();
            CreateMainScene();
            var old = "Assets/Scenes/SampleScene.unity";
            if (File.Exists(old)) AssetDatabase.DeleteAsset(old);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }
    }
}
