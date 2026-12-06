using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Menyambungkan animasi kapur dari aset Guru: kapur terbang dan kapur pecah.
    public static class SetupEffectAnimators
    {
        const string ClipFolder = "Assets/Prefabs/AnimatedSprites/Clips";
        const string ControllerFolder = "Assets/Prefabs/AnimatedSprites";
        const string ChalkPrefabPath = "Assets/Asset/Placeholder/Chalk.prefab";

        [MenuItem("Tools/School the Teach/Setup Effect Animators")]
        public static void Setup()
        {
            SetupChalk();
            AssetDatabase.SaveAssets();
            Debug.Log("[Effect] Selesai: animasi kapur sudah tersambung.");
        }

        // ------------------------------------------------------------------
        // Kapur: Idle berulang selama terbang, Collide sekali saat kena
        // ------------------------------------------------------------------

        static void SetupChalk()
        {
            var controller = BuildController("Chalk_Animator", new[]
            {
                new StateSpec("Idle", "Guru_Chalk_Idle"),
                new StateSpec("Collide", "Guru_Chalk_Collide"),
            }, "Idle");

            if (controller == null) return;

            AnimatorState idle = FindState(controller, "Idle");
            AnimatorState collide = FindState(controller, "Collide");
            if (idle != null && collide != null)
            {
                EnsureTrigger(controller, "Collide");
                Trigger(idle, collide, "Collide");
                // Collide sengaja tanpa transisi keluar: projectile dihapus script setelah animasinya habis
            }

            EditPrefab(ChalkPrefabPath, root =>
            {
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                // warna aslinya kuning placeholder, animasinya sudah punya warna sendiri
                var renderer = root.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null)
                {
                    renderer.color = Color.white;
                    renderer.sprite = FirstSprite("Guru_Chalk_Idle");
                }
            });

            Debug.Log("[Effect] Chalk.prefab dapat Animator Chalk_Animator");
        }

        // ------------------------------------------------------------------
        // Bantuan controller dan prefab
        // ------------------------------------------------------------------

        struct StateSpec
        {
            public readonly string Name;
            public readonly string Clip;

            public StateSpec(string name, string clip)
            {
                Name = name;
                Clip = clip;
            }
        }

        static AnimatorController BuildController(string controllerName, StateSpec[] specs, string defaultState)
        {
            string path = $"{ControllerFolder}/{controllerName}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            for (int i = 0; i < specs.Length; i++)
            {
                AnimatorState state = FindState(controller, specs[i].Name);
                if (state == null) state = machine.AddState(specs[i].Name, new Vector3(300f, i * 70f, 0f));

                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{specs[i].Clip}.anim");
                if (clip == null)
                {
                    Debug.LogWarning("[Effect] clip tidak ada: " + specs[i].Clip);
                    continue;
                }

                state.motion = clip;
            }

            AnimatorState fallback = FindState(controller, defaultState);
            if (fallback != null) machine.defaultState = fallback;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        static AnimatorState FindState(AnimatorController controller, string name)
        {
            foreach (var child in controller.layers[0].stateMachine.states)
                if (child.state != null && child.state.name == name) return child.state;

            return null;
        }

        static void EnsureTrigger(AnimatorController controller, string name)
        {
            foreach (var parameter in controller.parameters)
                if (parameter.name == name) return;

            controller.AddParameter(name, AnimatorControllerParameterType.Trigger);
        }

        static void Trigger(AnimatorState from, AnimatorState to, string trigger)
        {
            foreach (var existing in from.transitions)
                if (existing.destinationState == to) return;

            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0f;
            transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        static Sprite FirstSprite(string clipName)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{clipName}.anim");
            if (clip == null) return null;

            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (keys != null && keys.Length > 0) return keys[0].value as Sprite;
            }

            return null;
        }

        static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                Debug.LogWarning("[Effect] prefab tidak ada: " + path);
                return;
            }

            edit(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
