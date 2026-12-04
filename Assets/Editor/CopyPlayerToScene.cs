using System.IO;
using SchoolTheTeach.Encounter;
using SchoolTheTeach.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SchoolTheTeach.EditorTools
{
    // Menyalin Player dari scene Dzakir ke scene yang sedang terbuka, tanpa menyimpan apa pun ke scene Dzakir.
    public static class CopyPlayerToScene
    {
        const string SourcePath = "Assets/Scenes/Dzakir's Scene/Dzakir's Scene.unity";
        const string FlagPath = "Temp/copy-player.flag";
        const string PlayerCopyName = "ManagePlayer (Copy)";
        const string DepthAreaCopyName = "DepthArea (Copy)";

        // Dipakai sekali lewat file penanda, supaya bisa dijalankan tanpa klik menu.
        [InitializeOnLoadMethod]
        static void RunOnceAfterCompile()
        {
            if (!File.Exists(FlagPath)) return;
            File.Delete(FlagPath);
            EditorApplication.delayCall += () => Copy(false);
        }

        [MenuItem("Tools/School the Teach/Copy Player To This Scene")]
        static void CopyFromMenu() => Copy(false);

        static void Copy(bool unused)
        {
            var target = EditorSceneManager.GetActiveScene();
            if (!target.IsValid() || string.IsNullOrEmpty(target.path))
            {
                Debug.LogError("[CopyPlayer] Scene aktif belum disimpan. Buka CameraTest dulu.");
                return;
            }

            var source = SceneManager.GetSceneByPath(SourcePath);
            bool openedHere = false;

            if (!source.isLoaded)
            {
                source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
                openedHere = true;
            }

            GameObject playerRoot = null;
            DepthArea depthArea = null;

            foreach (var root in source.GetRootGameObjects())
            {
                if (playerRoot == null && root.GetComponentInChildren<ProjectileAttack>(true) != null)
                    playerRoot = root;

                if (depthArea == null) depthArea = root.GetComponentInChildren<DepthArea>(true);
            }

            if (playerRoot == null)
            {
                Debug.LogError("[CopyPlayer] Player dengan ProjectileAttack tidak ditemukan di scene sumber.");
                if (openedHere) EditorSceneManager.CloseScene(source, true);
                return;
            }

            // Jalankan ulang tanpa menumpuk objek: buang hasil copy sebelumnya.
            foreach (var old in target.GetRootGameObjects())
            {
                if (old.name == PlayerCopyName || old.name == DepthAreaCopyName || old.name == "DepthArea")
                    Object.DestroyImmediate(old);
            }

            var placeholder = Object.FindObjectOfType<PlaceholderWalker>(true);
            Vector3 spawnAt = placeholder != null ? placeholder.transform.position : Vector3.zero;

            var playerCopy = Object.Instantiate(playerRoot);
            SceneManager.MoveGameObjectToScene(playerCopy, target);
            playerCopy.name = PlayerCopyName;
            playerCopy.transform.position = spawnAt;

            DepthArea areaCopy = null;
            if (depthArea != null)
            {
                areaCopy = Object.Instantiate(depthArea);
                SceneManager.MoveGameObjectToScene(areaCopy.gameObject, target);
                areaCopy.name = DepthAreaCopyName;
                areaCopy.transform.position = spawnAt;

                // shortcut: lebar 240 menutup 3 block placeholder, ganti ke panjang level kalau levelnya lebih panjang
                var areaSo = new SerializedObject(areaCopy);
                areaSo.FindProperty("size").vector2Value = new Vector2(240f, 4f);
                areaSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var health = playerCopy.GetComponentInChildren<Health>(true);
            var playerObject = health != null ? health.gameObject : playerCopy;

            if (health != null && health.GetComponent<HealthBridge>() == null)
                health.gameObject.AddComponent<HealthBridge>();

            // penahan player di dalam block aktif
            if (playerObject.GetComponent<PlayerBoundsGate>() == null)
                playerObject.AddComponent<PlayerBoundsGate>();

            if (areaCopy != null)
            {
                foreach (var scaler in playerCopy.GetComponentsInChildren<DepthScaler>(true))
                {
                    var so = new SerializedObject(scaler);
                    so.FindProperty("depthArea").objectReferenceValue = areaCopy;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var runner = Object.FindObjectOfType<BlockRunner>(true);
            if (runner != null)
            {
                var so = new SerializedObject(runner);
                so.FindProperty("player").objectReferenceValue = playerObject.transform;
                so.FindProperty("playerGate").objectReferenceValue = playerObject.GetComponent<PlayerBoundsGate>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var hud = Object.FindObjectOfType<TestHud>(true);
            if (hud != null && health != null)
            {
                var so = new SerializedObject(hud);
                so.FindProperty("playerTarget").objectReferenceValue = health;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var follow = Object.FindObjectOfType<CameraFollow>(true);
            if (follow != null)
            {
                var so = new SerializedObject(follow);
                so.FindProperty("target").objectReferenceValue = playerObject.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (placeholder != null)
                placeholder.gameObject.SetActive(false);

            if (openedHere)
                EditorSceneManager.CloseScene(source, true);

            EditorSceneManager.MarkSceneDirty(target);
            EditorSceneManager.SaveScene(target);

            Debug.Log($"[CopyPlayer] Selesai. player={playerObject.name}, HealthBridge={(health != null ? "ada" : "TIDAK ADA")}, " +
                      $"DepthArea={(areaCopy != null ? "ikut" : "tidak ada di scene sumber")}, BlockRunner={(runner != null ? "terhubung" : "tidak ditemukan")}, " +
                      $"CameraFollow={(follow != null ? "ikut player baru" : "tidak ditemukan")}, " +
                      $"PlaceholderWalker={(placeholder != null ? "dimatikan" : "tidak ada")}.");
        }
    }
}
