using System.Collections.Generic;
using SchoolTheTeach.Scientia;
using SchoolTheTeach.Test;
using SchoolTheTeach.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SchoolTheTeach.EditorTools
{
    // Memasang ulti Scientia ke scene yang sedang terbuka: panel soal, ring orb, dan ScientiaAbility di player.
    // Aman dijalankan ulang, komponen yang sudah ada dipakai lagi.
    public static class SetupScientia
    {
        const string CanvasName = "ScientiaCanvas";
        const string PanelName = "TriviaPanel";
        const string OrbRingName = "OrbRing";
        const string OrbPrefabPath = "Assets/Prefabs/Projectile/WonderOrb.prefab";
        const string BankPath = "Assets/Script/SOScript/Scientia/QuestionBank_Default.asset";

        [MenuItem("Tools/School the Teach/Setup Scientia")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[Scientia] Scene aktif belum disimpan.");
                return;
            }

            var player = FindPlayer();
            if (player == null)
            {
                Debug.LogError("[Scientia] Player dengan CharacterMovement2D tidak ditemukan di scene ini.");
                return;
            }

            var canvas = EnsureCanvas();
            EnsureEventSystem();

            var panel = EnsurePanel(canvas);
            var ring = EnsureOrbRing(player);
            EnsureAbility(player, panel, ring);
            EnsureDashImmunity(player);
            WireGameUi(panel);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[Scientia] Selesai. player={player.name}, panel={(panel != null ? panel.name : "GAGAL")}, " +
                      $"ring={ring.name}, bank={BankPath}.");
        }

        static GameObject FindPlayer()
        {
            foreach (var movement in Object.FindObjectsByType<CharacterMovement2D>(FindObjectsSortMode.None))
                return movement.gameObject;

            return null;
        }

        static Canvas EnsureCanvas()
        {
            var existing = GameObject.Find(CanvasName);
            if (existing != null) return existing.GetComponent<Canvas>();

            var go = new GameObject(CanvasName);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        static TriviaPanel EnsurePanel(Canvas canvas)
        {
            var existing = Object.FindObjectOfType<TriviaPanel>(true);
            if (existing != null)
            {
                if (existing.transform.parent != canvas.transform)
                    existing.transform.SetParent(canvas.transform, false);

                return existing;
            }

            ScientiaBuilder.CreateTriviaPanel();

            var created = Object.FindObjectOfType<TriviaPanel>(true);
            if (created == null)
            {
                Debug.LogError("[Scientia] TriviaPanel gagal dibuat.");
                return null;
            }

            created.name = PanelName;
            created.transform.SetParent(canvas.transform, false);
            return created;
        }

        static GameObject EnsureOrbRing(GameObject player)
        {
            var ring = player.GetComponentInChildren<WonderOrbRing>(true);
            if (ring == null)
            {
                var go = new GameObject(OrbRingName);
                go.transform.SetParent(player.transform, false);
                go.transform.localPosition = Vector3.zero;
                ring = go.AddComponent<WonderOrbRing>();
            }

            // angka dari scene Ulti milik Dzakir
            Set(ring, "orbPrefab", AssetDatabase.LoadAssetAtPath<WonderOrb>(OrbPrefabPath));
            Set(ring, "radius", 1.2f);
            Set(ring, "verticalScale", 0.45f);
            Set(ring, "spinSpeed", 160f);
            Set(ring, "followSharpness", 10f);
            Set(ring, "targetRange", 10f);
            Set(ring, "fireInterval", 0.12f);

            return ring.gameObject;
        }

        static ScientiaAbility EnsureAbility(GameObject player, TriviaPanel panel, GameObject ring)
        {
            var ability = player.GetComponent<ScientiaAbility>();
            if (ability == null) ability = player.AddComponent<ScientiaAbility>();

            Set(ability, "activationKey", (int)KeyCode.Space);
            Set(ability, "duration", 10f);
            Set(ability, "cooldown", 8f);
            Set(ability, "slowMotionScale", 0.1f);
            Set(ability, "questionBank", AssetDatabase.LoadAssetAtPath<QuestionBankSO>(BankPath));
            Set(ability, "triviaPanel", panel);
            Set(ability, "orbRing", ring.GetComponent<WonderOrbRing>());

            var controls = new List<Object>();
            var move = player.GetComponent<PlayerMovementInput>();
            var attack = player.GetComponent<PlayerAttackInput>();
            if (move != null) controls.Add(move);
            if (attack != null) controls.Add(attack);

            var so = new SerializedObject(ability);
            var array = so.FindProperty("controlsToDisable");
            array.arraySize = controls.Count;
            for (int i = 0; i < controls.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = controls[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return ability;
        }

        static void EnsureDashImmunity(GameObject player)
        {
            var health = player.GetComponent<Health>();
            if (health == null) return;
            if (health.GetComponent<DashImmunity>() != null) return;

            health.gameObject.AddComponent<DashImmunity>();
        }

        static void WireGameUi(TriviaPanel panel)
        {
            var ui = Object.FindObjectOfType<GameUi>(true);
            if (ui == null) return;

            Set(ui, "triviaPanel", panel);
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[Scientia] field " + field + " tidak ada di " + target.name);
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[Scientia] field " + field + " tidak ada di " + target.name);
                return;
            }

            property.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[Scientia] field " + field + " tidak ada di " + target.name);
                return;
            }

            property.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
