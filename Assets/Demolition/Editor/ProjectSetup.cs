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
