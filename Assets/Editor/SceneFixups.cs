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

        [InitializeOnLoadMethod]
        static void RunOnceAfterCompile()
        {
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
    }
}
