using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Menjalankan alat editor dari file penanda di Temp/, tanpa perlu klik menu.
    // Setiap perintah menunggu flag-nya sendiri, satu flag diproses per frame.
    // Dicek lewat update, jadi tidak butuh compile ulang setiap kali ada perintah baru.
    [InitializeOnLoad]
    public static class FlagRunner
    {
        static readonly Dictionary<string, Action> Commands = new Dictionary<string, Action>
        {
            { "Temp/run-copy-player.flag", CopyPlayerToScene.CopyFromMenu },
            { "Temp/run-scientia.flag", SetupScientia.Setup },
            { "Temp/run-fix-build.flag", SceneFixups.FixBuildSettings },
            { "Temp/run-open-camera.flag", OpenCameraTest },
            { "Temp/run-open-ui.flag", OpenUiIntegrated },
            { "Temp/run-build-ui.flag", UseUiInBuild },
            { "Temp/run-ui-block.flag", AddUiAttackBlocker },
            { "Temp/run-blocks.flag", SetupBlocks.Setup },
            { "Temp/run-floor.flag", FixDepthArea },
            { "Temp/run-throwpoint.flag", CenterThrowPoint },
            { "Temp/run-anim.flag", SetupCharacterAnimators.Setup },
            { "Temp/run-effects.flag", SetupEffectAnimators.Setup },
            { "Temp/run-enemyfix.flag", FixEnemyPrefabs.Fix },
            { "Temp/run-play.flag", () => UnityEditor.EditorApplication.isPlaying = true },
            { "Temp/run-stop.flag", () => UnityEditor.EditorApplication.isPlaying = false },
            { "Temp/run-state.flag", () => Debug.Log($"[State] paused={UnityEditor.EditorApplication.isPaused} playing={UnityEditor.EditorApplication.isPlaying} " +
                $"scene={UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path}") },
            { "Temp/run-osis-static.flag", SetBlock3OsisStatic },
            { "Temp/run-dash-gdd.flag", ApplyDashGdd },
            { "Temp/run-integrate-hud.flag", IntegrateHud.Integrate },
            { "Temp/run-block-bg.flag", BlockBackground.Apply },
        };

        static FlagRunner()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void OpenCameraTest()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Vierza's Scene/CameraTest.unity");
            Debug.Log("[FlagRunner] CameraTest dibuka.");
        }

        // Osis di block 3 saja yang diam di areanya, Osis block lain tetap berkeliaran.
        static void SetBlock3OsisStatic()
        {
            const string path = "Assets/Asset/Placeholder/Block_3.prefab";
            var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
            int changed = 0;

            foreach (var marker in root.GetComponentsInChildren<SchoolTheTeach.Encounter.EnemySpawnPoint>(true))
            {
                var prefab = marker.EnemyPrefab;
                if (prefab == null || !prefab.name.Contains("Osis")) continue;

                var so = new SerializedObject(marker);
                so.FindProperty("holdRoamArea").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed++;
            }

            UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEditor.PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[Osis] marker diubah: " + changed);
        }

        // Angka dash disamakan dengan GDD: durasi 0.2 detik, cooldown 2 detik.
        static void ApplyDashGdd()
        {
            int changed = 0;

            foreach (var dash in UnityEngine.Object.FindObjectsOfType<CharacterDash2D>(true))
            {
                var so = new SerializedObject(dash);
                so.FindProperty("dashDuration").floatValue = 0.2f;
                so.FindProperty("cooldown").floatValue = 2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed++;
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log("[Dash] komponen diubah: " + changed);
        }

        static void OpenUiIntegrated()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Vierza's Scene/UI Integrated.unity");
            Debug.Log("[FlagRunner] UI Integrated dibuka.");
        }

        // Scene uji HUD jadi scene build, karena CameraTest masih memakai HUD lama.
        static void UseUiInBuild()
        {
            UnityEditor.EditorBuildSettings.scenes = new[]
            {
                new UnityEditor.EditorBuildSettingsScene("Assets/Scenes/Vierza's Scene/UI Integrated.unity", true)
            };
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log("[FlagRunner] build settings memakai UI Integrated.");
        }

        // Klik di kertas catatan jangan ikut melempar pesawat kertas.
        static void AddUiAttackBlocker()
        {
            var player = UnityEngine.Object.FindObjectOfType<CharacterMovement2D>();
            var cheatsheet = UnityEngine.Object.FindObjectOfType<CheatsheetUI>(true);
            if (player == null || cheatsheet == null)
            {
                Debug.LogError("[UiBlock] player atau cheatsheet tidak ditemukan");
                return;
            }

            var blocker = player.GetComponent<SchoolTheTeach.Test.UiAttackBlocker>();
            if (blocker == null) blocker = player.gameObject.AddComponent<SchoolTheTeach.Test.UiAttackBlocker>();

            var so = new SerializedObject(blocker);
            so.FindProperty("attack").objectReferenceValue = player.GetComponent<PlayerAttackInput>();
            so.FindProperty("cheatsheet").objectReferenceValue = cheatsheet;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log("[UiBlock] terpasang di " + player.name);
        }

        // Area lantai disamakan dengan lantai gambar: tengah di y -2.92, tinggi 2.71.
        static void FixDepthArea()
        {
            var area = UnityEngine.Object.FindObjectOfType<DepthArea>();
            if (area == null) { Debug.LogError("[Floor] DepthArea tidak ada"); return; }

            var so = new SerializedObject(area);
            so.FindProperty("offset").vector2Value = new Vector2(0f, -2.92f);
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(area.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            // Player juga ditaruh di tengah band, kalau tidak dia langsung terlempar ke tepi area
            var player = UnityEngine.Object.FindObjectOfType<CharacterMovement2D>();
            if (player != null)
            {
                Rect band = area.Bounds;
                var p = player.transform.position;
                player.transform.position = new Vector3(p.x, band.center.y, p.z);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            }

            Rect b = area.Bounds;
            Debug.Log($"[Floor] offset diset, band y {b.yMin:0.00}..{b.yMax:0.00}, player y={(player != null ? player.transform.position.y : 0f):0.00}");
        }

        // Titik lempar dipindah dari kepala ke tengah badan player.
        static void CenterThrowPoint()
        {
            var attack = UnityEngine.Object.FindObjectOfType<ProjectileAttack>();
            if (attack == null) { Debug.LogError("[ThrowPoint] ProjectileAttack tidak ada"); return; }

            var so = new SerializedObject(attack);
            var throwPoint = so.FindProperty("throwPoint").objectReferenceValue as Transform;
            if (throwPoint == null) { Debug.LogError("[ThrowPoint] field throwPoint kosong"); return; }

            var local = throwPoint.localPosition;
            throwPoint.localPosition = new Vector3(local.x, 0f, local.z);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(throwPoint.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[ThrowPoint] {throwPoint.name} y {local.y:0.00} -> 0.00");
        }

        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            // perintah yang mengubah scene tidak boleh jalan saat Play Mode,
            // tapi kontrol Play Mode sendiri tetap harus bisa dipakai
            bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
            bool isPlayControl = false;

            foreach (var pair in Commands)
            {
                if (!File.Exists(pair.Key)) continue;

                isPlayControl = pair.Key == "Temp/run-play.flag"
                    || pair.Key == "Temp/run-stop.flag"
                    || pair.Key == "Temp/run-state.flag";

                if (playing && !isPlayControl) continue;

                File.Delete(pair.Key);
                Debug.Log("[FlagRunner] " + pair.Key);

                try
                {
                    pair.Value();
                }
                catch (Exception e)
                {
                    Debug.LogError("[FlagRunner] gagal di " + pair.Key + ": " + e);
                }

                return;
            }
        }
    }
}
