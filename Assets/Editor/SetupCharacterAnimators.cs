using System.Collections.Generic;
using SchoolTheTeach.Actor;
using SchoolTheTeach.Character;
using SchoolTheTeach.Enemy;
using SchoolTheTeach.Scientia;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Menyambungkan Animator ke prefab musuh dan player, memakai clip yang sudah ada.
    // Menambah parameter dan transisi Idle/Walk ke controller, lalu memasang ActorAnimator.
    public static class SetupCharacterAnimators
    {
        const string ControllerFolder = "Assets/Prefabs/AnimatedSprites";
        const string ClipFolder = "Assets/Prefabs/AnimatedSprites/Clips";
        const string PlayerPrefabFolder = "Assets/Prefabs/Character";
        const string DissolveShaderName = "SchoolTheTeach/SpriteDissolve2D";
        const string DissolveMaterialPath = "Assets/Materials/Mat_EnemyDissolve.mat";
        // Rasio piksel 1:1 terhadap Background_v4 (32 PPU karakter / 27 PPU efektif latar = 1.185) dibagi faktor tengah DepthArea (0.9) = 1.32.
        const float CharacterWorldScale = 1.32f;

        static readonly Dictionary<string, string> EnemyControllers = new Dictionary<string, string>
        {
            { "Enemy_Guru", "Guru_Animator" },
            { "Enemy_Satpam", "Satpam_Animator" },
            { "Enemy_Osis", "Osis_Animator" },
        };

        [MenuItem("Tools/School the Teach/Setup Character Animators")]
        public static void Setup()
        {
            AsepriteSetupBuilder.RefreshArizalAndSatpamClips();
            SetupEnemiesInternal();

            // Point dimainkan sekali lalu berhenti di pose menunjuk selama tombol ditahan.
            // Dua frame terakhir clip-nya bikin pose goyang, jadi dipotong supaya berhenti di Frame_28.
            SetClipLoop("Arizal_Point", false);
            TrimClip("Arizal_Point", 1.175f);

            SetupController("Arizal_Animator");
            CreatePlayerPrefab();
            SetupEffectAnimators.Setup();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Anim] selesai. Musuh dan player sudah punya Animator.");
        }

        // Aman dipanggil dari batchmode tanpa scene terbuka untuk setup musuh & efek.
        public static void SetupEnemiesAndEffects()
        {
            SetupEnemiesInternal();
            SetupEffectAnimators.Setup();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Anim] selesai: setup musuh, dissolve material, dan Chalk selesai.");
        }

        static void SetupEnemiesInternal()
        {
            AsepriteSetupBuilder.RefreshGuruClips();
            EnsureDissolveMaterial();

            foreach (var pair in EnemyControllers)
                SetupEnemy(pair.Key, pair.Value);

            SetupController("Guru_Animator");
            SetupController("Satpam_Animator");
            SetupController("Osis_Animator");
        }

        // ------------------------------------------------------------------
        // Controller: parameter dan transisi Idle <-> Walk
        // ------------------------------------------------------------------

        static void SetupController(string controllerName)
        {
            string path = $"{ControllerFolder}/{controllerName}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                Debug.LogWarning("[Anim] controller tidak ada: " + path);
                return;
            }

            EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Dash", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Throw", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Think", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Attack", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Point", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            // Osis memakai trigger Support, controller lain tidak punya state itu
            if (FindState(machine, "Support") != null)
                EnsureParameter(controller, "Support", AnimatorControllerParameterType.Trigger);

            // mulai dari nol supaya transisi lama tidak tertinggal
            int before = CountTransitions(machine);
            ClearAllTransitions(machine);
            Debug.Log($"[Anim] {controllerName}: transisi {before} -> {CountTransitions(machine)}");

            AnimatorState idle = FindState(machine, "Idle");
            AnimatorState walk = FindState(machine, "Walk");

            if (idle != null && walk != null)
            {
                Transition(idle, walk, AnimatorConditionMode.Greater, 0.1f, "Speed");
                Transition(walk, idle, AnimatorConditionMode.Less, 0.1f, "Speed");
            }

            // state satu kali (Dash, Throw, Think, Attack) dipicu dari luar
            TriggerFrom(machine, idle, "Dash", "Dash");
            TriggerFrom(machine, idle, "Throw", "Throw");
            TriggerFrom(machine, idle, "ThrowChalk", "Throw");
            TriggerFrom(machine, idle, "Think", "Think");
            TriggerFrom(machine, walk, "Think", "Think");
            TriggerFrom(machine, FindState(machine, "Point"), "Think", "Think");
            TriggerFrom(machine, idle, "Attack", "Attack");
            TriggerFrom(machine, walk, "Dash", "Dash");
            TriggerFrom(machine, idle, "Point", "Point");
            TriggerFrom(machine, walk, "Point", "Point");

            // Point diputar sekali saat bubble mengunci target lalu kembali ke Idle.
            BackToIdle(machine, "Throw");
            BackToIdle(machine, "Dash");
            BackToIdle(machine, "Point");
            ExitTo(machine, "Think", "ThinkIdle");

            // ThinkIdle berulang selama ulti masih jalan, baru lepas ke Idle setelah selesai.
            // Bisa langsung masuk ke Point tepat saat Scientia berakhir dan bubble mengunci target.
            EnsureParameter(controller, "Thinking", AnimatorControllerParameterType.Bool);
            WhenFalse(machine, "ThinkIdle", "Idle", "Thinking");
            TriggerFrom(machine, FindState(machine, "ThinkIdle"), "Point", "Point");

            // Serangan musuh bisa dipicu sambil berjalan, dan harus lepas lagi setelah animasinya habis.
            // Tanpa transisi keluar, musuh yang sekali menyerang akan diam di frame terakhir selamanya.
            TriggerFrom(machine, walk, "ThrowChalk", "Throw");
            TriggerFrom(machine, walk, "Attack", "Attack");
            BackToIdle(machine, "ThrowChalk");
            BackToIdle(machine, "Attack");

            // Osis tidak punya state Attack, buff-nya memakai Support lalu SupportIdle.
            TriggerFrom(machine, idle, "Support", "Support");
            TriggerFrom(machine, walk, "Support", "Support");
            ExitTo(machine, "Support", "SupportIdle");
            ExitTo(machine, "SupportIdle", "Idle");

            // Guru memakai shader dissolve saat mati; state Buff usang dihapus agar controller bersih.
            if (controllerName == "Guru_Animator")
            {
                AnimatorState buff = FindState(machine, "Buff");
                if (buff != null) machine.RemoveState(buff);
                RemoveParameter(controller, "Buff");
            }

            // Kena hit dan mati hanya ada di controller player.
            // Mati sengaja tanpa transisi keluar, jadi pose terakhirnya bertahan.
            if (FindState(machine, "TakeHit") != null)
            {
                EnsureParameter(controller, "TakeHit", AnimatorControllerParameterType.Trigger);
                EnsureParameter(controller, "Deadahh1", AnimatorControllerParameterType.Trigger);
                EnsureParameter(controller, "Deadahh2", AnimatorControllerParameterType.Trigger);

                AnimatorState point = FindState(machine, "Point");
                AnimatorState takeHit = FindState(machine, "TakeHit");

                TriggerFrom(machine, idle, "TakeHit", "TakeHit");
                TriggerFrom(machine, walk, "TakeHit", "TakeHit");
                TriggerFrom(machine, point, "TakeHit", "TakeHit");
                BackToIdle(machine, "TakeHit");

                TriggerFrom(machine, idle, "Deadahh1", "Deadahh1");
                TriggerFrom(machine, walk, "Deadahh1", "Deadahh1");
                TriggerFrom(machine, point, "Deadahh1", "Deadahh1");
                TriggerFrom(machine, takeHit, "Deadahh1", "Deadahh1");

                TriggerFrom(machine, idle, "Deadahh2", "Deadahh2");
                TriggerFrom(machine, walk, "Deadahh2", "Deadahh2");
                TriggerFrom(machine, point, "Deadahh2", "Deadahh2");
                TriggerFrom(machine, takeHit, "Deadahh2", "Deadahh2");
            }

            // Siklus walk Satpam dua kali lebih lambat dari musuh lain, dipercepat supaya seragam.
            if (controllerName == "Satpam_Animator" && walk != null) walk.speed = 2f;

            if (controllerName == "Guru_Animator")
            {
                AnimatorState throwChalk = FindState(machine, "ThrowChalk");
                if (throwChalk != null) throwChalk.speed = 1.6f;

                var guruClips = new (string State, string Clip)[]
                {
                    ("Idle", "Guru_Idle"),
                    ("Walk", "Guru_Walk"),
                    ("ThrowChalk", "Guru_ThrowChalk"),
                };
                foreach (var pair in guruClips)
                {
                    AnimatorState st = FindState(machine, pair.State);
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{pair.Clip}.anim");
                    if (st != null && clip != null) st.motion = clip;
                }
            }

            EditorUtility.SetDirty(controller);
        }

        // Potong keyframe setelah waktu tertentu, supaya animasi berhenti di pose yang diinginkan.
        static void TrimClip(string clipName, float cutTime)
        {
            string path = $"{ClipFolder}/{clipName}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[Anim] clip tidak ada: " + path);
                return;
            }

            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                var keys = new System.Collections.Generic.List<Keyframe>();
                foreach (var key in curve.keys)
                    if (key.time <= cutTime) keys.Add(key);

                if (keys.Count != curve.keys.Length) curve.keys = keys.ToArray();
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var keys = new System.Collections.Generic.List<ObjectReferenceKeyframe>();
                foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                    if (key.time <= cutTime) keys.Add(key);

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            }

            var so = new SerializedObject(clip);
            var stop = so.FindProperty("m_AnimationClipSettings.m_StopTime");
            if (stop != null) stop.floatValue = cutTime;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(clip);
            Debug.Log($"[Anim] {clipName} dipotong sampai {cutTime}s");
        }

        // Loop Time di clip menentukan apakah animasi mengulang atau berhenti di frame terakhir.
        static void SetClipLoop(string clipName, bool loop)
        {
            string path = $"{ClipFolder}/{clipName}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[Anim] clip tidak ada: " + path);
                return;
            }

            var so = new SerializedObject(clip);
            var property = so.FindProperty("m_AnimationClipSettings.m_LoopTime");
            if (property == null)
            {
                Debug.LogWarning("[Anim] LoopTime tidak bisa diakses di " + path);
                return;
            }

            property.boolValue = loop;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(clip);
            Debug.Log($"[Anim] {clipName} loop={loop}");
        }

        static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            foreach (var parameter in controller.parameters)
                if (parameter.name == name) return;

            controller.AddParameter(name, type);
        }

        static void RemoveParameter(AnimatorController controller, string name)
        {
            var parameters = controller.parameters;
            for (int i = parameters.Length - 1; i >= 0; i--)
                if (parameters[i].name == name) controller.RemoveParameter(i);
        }

        static AnimatorState FindState(AnimatorStateMachine machine, string name)
        {
            foreach (var child in machine.states)
                if (child.state != null && child.state.name == name) return child.state;

            return null;
        }

        static void Transition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float value, string parameter)
        {
            foreach (var existing in from.transitions)
                if (existing.destinationState == to && existing.conditions.Length == 1 &&
                    existing.conditions[0].parameter == parameter) return;

            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(mode, value, parameter);
        }

        // State satu kali kembali ke Idle setelah animasinya habis.
        static void BackToIdle(AnimatorStateMachine machine, string stateName)
        {
            AnimatorState from = FindState(machine, stateName);
            AnimatorState idle = FindState(machine, "Idle");
            if (from == null || idle == null) return;

            foreach (var existing in from.transitions)
                if (existing.destinationState == idle && existing.hasExitTime) return;

            AnimatorStateTransition transition = from.AddTransition(idle);
            transition.hasExitTime = true;
            transition.exitTime = 1f;
            transition.duration = 0f;
        }

        static int CountTransitions(AnimatorStateMachine machine)
        {
            int total = 0;
            foreach (var child in machine.states)
                if (child.state != null) total += child.state.transitions.Length;

            return total;
        }

        static void ClearAllTransitions(AnimatorStateMachine machine)
        {
            foreach (var child in machine.states)
            {
                AnimatorState state = child.state;
                if (state == null) continue;

                while (state.transitions.Length > 0)
                    state.RemoveTransition(state.transitions[0]);
            }
        }

        // Buang transisi keluar yang memakai exit time, supaya state bertahan sampai ada trigger lain.
        // Transisi keluar memakai exit time, jadi state selesai sendiri lalu pindah.
        static void ExitTo(AnimatorStateMachine machine, string fromName, string toName)
        {
            AnimatorState from = FindState(machine, fromName);
            AnimatorState to = FindState(machine, toName);
            if (from == null || to == null) return;

            foreach (var existing in from.transitions)
                if (existing.destinationState == to && existing.hasExitTime) return;

            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = true;
            transition.exitTime = 1f;
            transition.duration = 0f;
        }

        // Transisi yang jalan saat parameter bool bernilai false.
        static void WhenFalse(AnimatorStateMachine machine, string fromName, string toName, string parameter)
        {
            AnimatorState from = FindState(machine, fromName);
            AnimatorState to = FindState(machine, toName);
            if (from == null || to == null) return;

            foreach (var existing in from.transitions)
                if (existing.destinationState == to) return;

            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);
        }

        static void RemoveExitTransition(AnimatorStateMachine machine, string stateName)
        {
            AnimatorState state = FindState(machine, stateName);
            if (state == null) return;

            // dihapus lewat SerializedObject, karena RemoveTransition kadang tidak ikut tersimpan
            var so = new SerializedObject(state);
            var list = so.FindProperty("m_Transitions");
            if (list == null || !list.isArray) return;

            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                var element = list.GetArrayElementAtIndex(i);
                var target = element.objectReferenceValue as AnimatorStateTransition;
                if (target == null || !target.hasExitTime) continue;

                list.DeleteArrayElementAtIndex(i);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void TriggerFrom(AnimatorStateMachine machine, AnimatorState from, string stateName, string trigger)
        {
            if (from == null) return;

            AnimatorState target = FindState(machine, stateName);
            if (target == null) return;

            foreach (var existing in from.transitions)
                if (existing.destinationState == target && existing.conditions.Length == 1 &&
                    existing.conditions[0].parameter == trigger) return;

            AnimatorStateTransition transition = from.AddTransition(target);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        // ------------------------------------------------------------------
        // Prefab musuh
        // ------------------------------------------------------------------

        static void SetupEnemy(string prefabName, string controllerName)
        {
            string prefabPath = $"Assets/Asset/Placeholder/{prefabName}.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogWarning("[Anim] prefab tidak ada: " + prefabPath);
                return;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{ControllerFolder}/{controllerName}.controller");
            var renderer = root.GetComponentInChildren<SpriteRenderer>(true);

            if (renderer != null)
            {
                renderer.sprite = FirstSprite(controllerName);
                root.transform.localScale = new Vector3(CharacterWorldScale, CharacterWorldScale, 1f);
            }

            var animator = root.GetComponent<Animator>();
            if (animator == null) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var actorAnimator = root.GetComponent<ActorAnimator>();
            if (actorAnimator == null) actorAnimator = root.AddComponent<ActorAnimator>();

            // Guru punya state ThrowChalk, Satpam dan Osis punya Attack. Kematian memakai EnemyDeathDissolve.
            var animSo = new SerializedObject(actorAnimator);
            animSo.FindProperty("attackTrigger").stringValue =
                prefabName == "Enemy_Guru" ? "Throw" : prefabName == "Enemy_Osis" ? "Support" : "Attack";
            animSo.FindProperty("deathTrigger").stringValue = "";
            animSo.ApplyModifiedPropertiesWithoutUndo();

            Material dissolveMaterial = EnsureDissolveMaterial();
            var dissolve = root.GetComponent<EnemyDeathDissolve>();
            if (dissolve == null) dissolve = root.AddComponent<EnemyDeathDissolve>();
            var dissolveSo = new SerializedObject(dissolve);
            dissolveSo.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            dissolveSo.FindProperty("animator").objectReferenceValue = animator;
            dissolveSo.FindProperty("dissolveMaterial").objectReferenceValue = dissolveMaterial;
            dissolveSo.FindProperty("dissolveDuration").floatValue = 0.6f;
            dissolveSo.ApplyModifiedPropertiesWithoutUndo();

            var brain = root.GetComponent<EnemyBrain>();
            if (brain != null)
            {
                var brainSo = new SerializedObject(brain);
                var delay = brainSo.FindProperty("deathDelay");
                if (delay != null)
                {
                    delay.floatValue = 0.65f;
                    brainSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (prefabName == "Enemy_Guru")
            {
                var chalkThrow = root.GetComponent<ChalkThrowBehaviour>();
                if (chalkThrow != null)
                {
                    var throwSo = new SerializedObject(chalkThrow);
                    throwSo.FindProperty("windup").floatValue = 0.50f;
                    throwSo.FindProperty("holdDuration").floatValue = 0.14f;
                    throwSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Anim] {prefabName} dapat Animator {controllerName}");
        }

        // Sprite pertama clip Idle dipakai sebagai tampilan awal sebelum Animator jalan.
        static Sprite FirstSprite(string controllerName)
        {
            string actor = controllerName.Replace("_Animator", "");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{actor}_Idle.anim");
            if (clip == null) return null;

            var binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (keys == null || keys.Length == 0) return null;

            return keys[0].value as Sprite;
        }

        // ------------------------------------------------------------------
        // Prefab player
        // ------------------------------------------------------------------

        static void CreatePlayerPrefab()
        {
            EnsureFolder(PlayerPrefabFolder);
            string path = $"{PlayerPrefabFolder}/Player_Arizal.prefab";

            // Prefab sudah ada: ubah langsung lewat PrefabUtility agar aman di batchmode tanpa menimpa referensi.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(path);
                if (prefabRoot != null)
                {
                    ConfigurePlayerComponents(prefabRoot);
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                    Debug.Log("[Anim] player prefab diperbarui: " + path);
                    return;
                }
            }

            var player = Object.FindObjectOfType<CharacterMovement2D>();
            if (player == null)
            {
                Debug.LogWarning("[Anim] player tidak ada di scene yang terbuka.");
                return;
            }

            var root = player.gameObject;
            ConfigurePlayerComponents(root);

            PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.AutomatedAction);

            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.MarkSceneDirty(root.scene);
                EditorSceneManager.SaveOpenScenes();
            }

            Debug.Log("[Anim] player jadi prefab: " + path);
        }

        static void ConfigurePlayerComponents(GameObject root)
        {
            root.transform.localScale = new Vector3(CharacterWorldScale, CharacterWorldScale, 1f);
            var renderer = root.GetComponentInChildren<SpriteRenderer>(true);

            if (renderer != null)
            {
                renderer.sprite = FirstSprite("Arizal_Animator");
                renderer.transform.localScale = Vector3.one;

                // Animator menempel di object yang punya SpriteRenderer, karena clip memakai path kosong.
                var animator = renderer.GetComponent<Animator>();
                if (animator == null) animator = renderer.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController =
                    AssetDatabase.LoadAssetAtPath<AnimatorController>($"{ControllerFolder}/Arizal_Animator.controller");
                animator.applyRootMotion = false;

                if (renderer.GetComponent<ActorAnimator>() == null)
                    renderer.gameObject.AddComponent<ActorAnimator>();
            }

            if (root.GetComponent<ScientiaPointFocus>() == null)
                root.AddComponent<ScientiaPointFocus>();

            Transform orbRing = root.transform.Find("OrbRing");
            if (orbRing != null)
                orbRing.localPosition = new Vector3(0f, 1.05f, 0f);
        }

        static Material EnsureDissolveMaterial()
        {
            EnsureFolder("Assets/Materials");
            var material = AssetDatabase.LoadAssetAtPath<Material>(DissolveMaterialPath);
            Shader shader = Shader.Find(DissolveShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[Anim] Shader tidak ditemukan: " + DissolveShaderName);
                return material;
            }

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, DissolveMaterialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
