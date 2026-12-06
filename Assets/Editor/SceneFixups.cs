using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Perbaikan kecil untuk scene yang sedang terbuka.
    public static class SceneFixups
    {
        const string FlagPath = "Temp/fix-audio.flag";
        const string BuildFlagPath = "Temp/fix-build.flag";

        [InitializeOnLoadMethod]
        static void RunOnceAfterCompile()
        {
            if (File.Exists(BuildFlagPath))
            {
                File.Delete(BuildFlagPath);
                EditorApplication.delayCall += FixBuildSettings;
            }

            if (!File.Exists(FlagPath)) return;
            File.Delete(FlagPath);
            EditorApplication.delayCall += FixAudioListener;
        }

        [MenuItem("Tools/School the Teach/Fix Audio Listener")]
        public static void FixAudioListener()
        {
            if (Object.FindObjectOfType<AudioListener>() != null)
            {
                Debug.Log("[FixAudio] scene ini sudah punya AudioListener.");
                return;
            }

            var cam = UnityEngine.Camera.main;
            if (cam == null)
            {
                Debug.LogError("[FixAudio] tidak ada camera bertag MainCamera di scene ini.");
                return;
            }

            cam.gameObject.AddComponent<AudioListener>();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[FixAudio] AudioListener ditambahkan ke " + cam.name + " dan scene disimpan.");
        }

        // Buang scene yang filenya sudah tidak ada, lalu masukkan scene aktif kalau daftarnya kosong.
        [MenuItem("Tools/School the Teach/Fix Build Settings")]
        public static void FixBuildSettings()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();

            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (System.IO.File.Exists(entry.path)) scenes.Add(entry);
                else Debug.Log("[FixBuild] dibuang, filenya tidak ada: " + entry.path);
            }

            if (scenes.Count == 0)
            {
                var active = EditorSceneManager.GetActiveScene();
                if (!string.IsNullOrEmpty(active.path))
                {
                    scenes.Add(new EditorBuildSettingsScene(active.path, true));
                    Debug.Log("[FixBuild] ditambahkan: " + active.path);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[FixBuild] daftar sekarang " + scenes.Count + " scene.");
        }
    }
}
