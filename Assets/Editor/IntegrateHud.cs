using System.IO;
using SchoolTheTeach.Test;
using SchoolTheTeach.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SchoolTheTeach.EditorTools
{
    // Menyalin HUD gameplay dari scene Darith ke scene yang sedang terbuka, lalu menyambungkannya ke gameplay.
    // Scene sumber dibuka additive dan ditutup tanpa disimpan.
    public static class IntegrateHud
    {
        const string SourcePath = "Assets/Scenes/Darith's Scene/UI Gameplay.unity";
        const string FlagPath = "Temp/run-integrate-hud.flag";
        const string CanvasName = "GameplayHudCanvas";
        const string OldCanvasName = "TestHudCanvas";
        const string TestGroupName = "buat test";

        [MenuItem("Tools/School the Teach/Integrate HUD")]
        public static void Integrate()
        {
            var target = EditorSceneManager.GetActiveScene();
            if (!target.IsValid() || string.IsNullOrEmpty(target.path))
            {
                Debug.LogError("[Hud] Scene aktif belum disimpan.");
                return;
            }

            var source = SceneManager.GetSceneByPath(SourcePath);
            bool openedHere = false;

            if (!source.isLoaded)
            {
                source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
                openedHere = true;
            }

            Canvas sourceCanvas = null;
            foreach (var root in source.GetRootGameObjects())
            {
                var canvas = root.GetComponent<Canvas>();
                if (canvas != null && root.transform.Find("HUD Health Bar") != null)
                {
                    sourceCanvas = canvas;
                    break;
                }
            }

            if (sourceCanvas == null)
            {
                Debug.LogError("[Hud] Canvas HUD tidak ditemukan di scene sumber.");
                if (openedHere) EditorSceneManager.CloseScene(source, true);
                return;
            }

            foreach (var old in target.GetRootGameObjects())
                if (old.name == CanvasName) Object.DestroyImmediate(old);

            var copy = Object.Instantiate(sourceCanvas.gameObject);
            SceneManager.MoveGameObjectToScene(copy, target);
            copy.name = CanvasName;
            copy.GetComponent<Canvas>().sortingOrder = 10;

            // grup uji milik Darith tidak ikut dipakai
            foreach (Transform child in copy.transform)
            {
                if (child.name != TestGroupName) continue;
                Object.DestroyImmediate(child.gameObject);
                break;
            }

            if (openedHere) EditorSceneManager.CloseScene(source, true);

            DisableOldHud(target);
            WireBridges(copy);

            EditorSceneManager.MarkSceneDirty(target);
            EditorSceneManager.SaveScene(target);

            Debug.Log("[Hud] Selesai. canvas=" + CanvasName + ", sortingOrder=10, jembatan terpasang.");
        }

        static void DisableOldHud(Scene target)
        {
            foreach (var root in target.GetRootGameObjects())
                if (root.name == OldCanvasName) root.SetActive(false);
        }

        static void WireBridges(GameObject canvas)
        {
            var healthBar = canvas.GetComponentInChildren<HealthBarUI>(true);
            var skillset = canvas.GetComponentInChildren<SkillsetUI>(true);
            var bar = canvas.GetComponentInChildren<BrainstormBarUI>(true);

            var player = Object.FindObjectOfType<CharacterMovement2D>();
            var health = player != null ? player.GetComponent<Health>() : null;

            if (health != null && healthBar != null)
            {
                var link = health.GetComponent<PlayerHealthLink>();
                if (link == null) link = health.gameObject.AddComponent<PlayerHealthLink>();

                var so = new SerializedObject(link);
                so.FindProperty("health").objectReferenceValue = health;
                so.FindProperty("bar").objectReferenceValue = healthBar;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (player != null && skillset != null)
            {
                var link = player.GetComponent<SkillsetLink>();
                if (link == null) link = player.gameObject.AddComponent<SkillsetLink>();

                var so = new SerializedObject(link);
                so.FindProperty("dash").objectReferenceValue = player.GetComponent<CharacterDash2D>();
                so.FindProperty("attack").objectReferenceValue = player.GetComponent<ProjectileAttack>();
                so.FindProperty("skillset").objectReferenceValue = skillset;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var ability = Object.FindObjectOfType<SchoolTheTeach.Scientia.ScientiaAbility>();
            if (ability != null && bar != null)
            {
                var link = Object.FindObjectOfType<ScientiaBarLink>();
                if (link == null) link = bar.gameObject.AddComponent<ScientiaBarLink>();

                var so = new SerializedObject(link);
                so.FindProperty("ability").objectReferenceValue = ability;
                so.FindProperty("bar").objectReferenceValue = bar;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var gameUi = Object.FindObjectOfType<GameUi>(true);
            var cheatsheet = canvas.GetComponentInChildren<CheatsheetUI>(true);
            if (gameUi != null && cheatsheet != null)
            {
                var so = new SerializedObject(gameUi);
                so.FindProperty("cheatsheet").objectReferenceValue = cheatsheet;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
