using System.IO;
using System.Linq;
using SchoolTheTeach.Combat;
using SchoolTheTeach.Enemy;
using SchoolTheTeach.Scientia;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Menyambungkan animasi efek proyektil (kapur, pesawat, orb), glow serangan, dan debu dash.
    public static class SetupEffectAnimators
    {
        const string ClipFolder = "Assets/Prefabs/AnimatedSprites/Clips";
        const string ControllerFolder = "Assets/Prefabs/AnimatedSprites";
        const string VfxPrefabFolder = "Assets/Prefabs/VFX";
        const string ChalkPrefabPath = "Assets/Asset/Placeholder/Chalk.prefab";
        const string PlanePrefabPath = "Assets/Prefabs/Projectile/PaperAirPlane.prefab";
        const string OrbPrefabPath = "Assets/Prefabs/Projectile/WonderOrb.prefab";
        const string PlayerPrefabPath = "Assets/Prefabs/Character/Player_Arizal.prefab";
        const string GuruPrefabPath = "Assets/Asset/Placeholder/Enemy_Guru.prefab";
        const string SatpamPrefabPath = "Assets/Asset/Placeholder/Enemy_Satpam.prefab";
        const string DashDustTexturePath = "Assets/Asset/Sprite/VFX/Arizal_DashDust.png";
        const string DashDustClipPath = "Assets/Prefabs/AnimatedSprites/Clips/Arizal_DashDust.anim";
        // Rasio piksel 1:1 terhadap Background_v4 (32 PPU VFX / 27 PPU efektif latar = 1.185185).
        const float VfxWorldScale = 32f / 27f;
        static readonly Vector3 VfxScale = new Vector3(VfxWorldScale, VfxWorldScale, 1f);

        [MenuItem("Tools/School the Teach/Setup Effect Animators")]
        public static void Setup()
        {
            EnsureFolder(VfxPrefabFolder);
            SetupChalk();
            SetupPaperPlane();
            SetupWonderOrb();
            SetupAttackGlow();
            SetupDashDust();
            AssetDatabase.SaveAssets();
            Debug.Log("[Effect] Selesai: kapur, pesawat, orb, glow serangan, dan debu dash tersambung.");
        }

        static void SetupChalk()
        {
            var controller = BuildCrashController("Chalk_Animator", "Guru_Chalk_Idle", "Guru_Chalk_Collide", "Collide");
            if (controller == null) return;

            EditPrefab(ChalkPrefabPath, root =>
            {
                root.transform.localScale = VfxScale;
                root.transform.localRotation = Quaternion.identity;

                Material preservedMaterial = StripRootSpriteAndAnimator(root);
                Transform flightPivot = EnsureChild(root.transform, "FlightPivot", new Vector3(0f, 1.15f, 0f));
                Transform visual = EnsureChild(flightPivot, "Visual", new Vector3(0f, -1.26f, 0f));
                var (renderer, animator) = EnsureVisualComponents(visual.gameObject, preservedMaterial, 3, Color.white, "Guru_Chalk_Idle", controller);

                var projectile = root.GetComponent<SchoolTheTeach.Combat.Projectile>();
                if (projectile != null)
                {
                    var so = new SerializedObject(projectile);
                    so.FindProperty("collideDelay").floatValue = 0.32f;
                    so.FindProperty("flightPivot").objectReferenceValue = flightPivot;
                    so.FindProperty("visualTransform").objectReferenceValue = visual;
                    so.FindProperty("visualRenderer").objectReferenceValue = renderer;
                    so.FindProperty("visualHeight").floatValue = 1.15f;
                    so.FindProperty("visualPivotOffsetY").floatValue = 1.26f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        static void SetupPaperPlane()
        {
            var controller = BuildCrashController("Plane_Animator", "Arizal_Plane", "Arizal_Plane_Crash", "Crash");
            if (controller == null) return;

            EditPrefab(PlanePrefabPath, root =>
            {
                root.transform.localScale = VfxScale;
                root.transform.localRotation = Quaternion.identity;

                var circle = root.GetComponent<CircleCollider2D>();
                if (circle != null)
                {
                    circle.offset = new Vector2(0f, 0.72f);
                    circle.radius = 0.42f;
                }

                Material preservedMaterial = StripRootSpriteAndAnimator(root);
                Transform strayVisual = root.transform.Find("Visual");
                if (strayVisual != null) Object.DestroyImmediate(strayVisual.gameObject, true);

                Transform flightPivot = EnsureChild(root.transform, "FlightPivot", new Vector3(0f, 1.45f, 0f));
                Transform visual = EnsureChild(flightPivot, "Visual", new Vector3(-0.47f, -1.55f, 0f));
                var (renderer, animator) = EnsureVisualComponents(visual.gameObject, preservedMaterial, 3, Color.white, "Arizal_Plane", controller);

                var projectile = root.GetComponent<global::Projectile>();
                if (projectile != null)
                {
                    var so = new SerializedObject(projectile);
                    so.FindProperty("flightPivot").objectReferenceValue = flightPivot;
                    so.FindProperty("visualTransform").objectReferenceValue = visual;
                    so.FindProperty("visualRenderer").objectReferenceValue = renderer;
                    so.FindProperty("visualAnimator").objectReferenceValue = animator;
                    so.FindProperty("visualPivotOffsetX").floatValue = 0.47f;
                    so.FindProperty("visualPivotOffsetY").floatValue = 1.55f;
                    so.FindProperty("crashDuration").floatValue = 0.48f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        static void SetupWonderOrb()
        {
            var controller = BuildCrashController("Orb_Animator", "Arizal_Orb", "Arizal_Orb_Crash", "Crash");
            if (controller == null) return;

            EditPrefab(OrbPrefabPath, root =>
            {
                root.transform.localScale = VfxScale;
                root.transform.localRotation = Quaternion.identity;

                var trail = root.GetComponent<TrailRenderer>();
                if (trail != null) trail.widthMultiplier = 0.22f;

                Material preservedMaterial = StripRootSpriteAndAnimator(root);
                Transform visual = EnsureChild(root.transform, "Visual", new Vector3(0.66f, -1.25f, 0f));
                var (_, animator) = EnsureVisualComponents(visual.gameObject, preservedMaterial, 2, Color.white, "Arizal_Orb", controller);

                var orb = root.GetComponent<WonderOrb>();
                if (orb != null)
                {
                    var so = new SerializedObject(orb);
                    so.FindProperty("visualAnimator").objectReferenceValue = animator;
                    so.FindProperty("crashDuration").floatValue = 0.45f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        static void SetupAttackGlow()
        {
            var controller = BuildController("Glow_Animator", new[] { new StateSpec("Play", "Arizal_Glow") }, "Play");
            if (controller == null) return;

            string prefabPath = $"{VfxPrefabFolder}/AttackGlow.prefab";
            var glowPrefab = CreateOrUpdateOneShotVfxPrefab(
                prefabPath, "AttackGlow", Vector3.one, new Vector3(-0.48f, -1.30f, 0f), 5, "Arizal_Glow", controller, 0.32f);

            EditPrefab(GuruPrefabPath, root =>
            {
                var chalkThrow = root.GetComponent<ChalkThrowBehaviour>();
                if (chalkThrow != null)
                {
                    var so = new SerializedObject(chalkThrow);
                    so.FindProperty("telegraphGlowPrefab").objectReferenceValue = glowPrefab;
                    so.FindProperty("glowOffset").vector2Value = new Vector2(0.38f, 1.66f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });

            EditPrefab(SatpamPrefabPath, root =>
            {
                var melee = root.GetComponent<ArcMeleeBehaviour>();
                if (melee != null)
                {
                    var so = new SerializedObject(melee);
                    so.FindProperty("windup").floatValue = 0.36f;
                    so.FindProperty("holdDuration").floatValue = 0.49f;
                    so.FindProperty("telegraphGlowPrefab").objectReferenceValue = glowPrefab;
                    so.FindProperty("glowOffset").vector2Value = new Vector2(0.55f, 0.76f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        static void SetupDashDust()
        {
            if (!File.Exists(DashDustTexturePath))
            {
                Debug.LogWarning("[Effect] Strip debu belum ditemukan: " + DashDustTexturePath);
                return;
            }

            SliceHorizontalStrip(DashDustTexturePath, 3, 48, 24, 32f, new Vector2(0.5f, 0.1f));
            var sprites = AssetDatabase.LoadAllAssetsAtPath(DashDustTexturePath).OfType<Sprite>()
                .OrderBy(s => s.rect.x).ToArray();
            if (sprites.Length == 0) return;

            BuildSpriteClip(DashDustClipPath, sprites, 12f, false);
            var controller = BuildController("DashDust_Animator", new[] { new StateSpec("Play", "Arizal_DashDust") }, "Play");
            if (controller == null) return;

            string prefabPath = $"{VfxPrefabFolder}/DashDust.prefab";
            var dustPrefab = CreateOrUpdateOneShotVfxPrefab(
                prefabPath, "DashDust", VfxScale, Vector3.zero, 4, sprites[0], controller, 0.25f);

            EditPrefab(PlayerPrefabPath, root =>
            {
                var dash = root.GetComponent<CharacterDash2D>();
                if (dash != null)
                {
                    var so = new SerializedObject(dash);
                    so.FindProperty("dashDustPrefab").objectReferenceValue = dustPrefab;
                    so.FindProperty("dustOffset").vector2Value = new Vector2(0f, 0.05f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        // ------------------------------------------------------------------
        // Helper bersama (tanpa duplikasi)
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

        static AnimatorController BuildCrashController(string name, string idleClip, string crashClip, string trigger)
        {
            var controller = BuildController(name, new[]
            {
                new StateSpec("Idle", idleClip),
                new StateSpec(trigger, crashClip),
            }, "Idle");
            if (controller == null) return null;

            AnimatorState idle = FindState(controller, "Idle");
            AnimatorState crash = FindState(controller, trigger);
            if (idle != null && crash != null)
            {
                EnsureTrigger(controller, trigger);
                Trigger(idle, crash, trigger);
            }

            return controller;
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

        static GameObject CreateOrUpdateOneShotVfxPrefab(
            string prefabPath, string name, Vector3 rootScale, Vector3 visualOffset, int sortingOrder,
            object initialSpriteOrClip, AnimatorController controller, float lifetime)
        {
            Sprite sprite = initialSpriteOrClip as Sprite ?? FirstSprite(initialSpriteOrClip as string);
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject root = existing != null ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(name);

            root.name = name;
            root.transform.localScale = rootScale;
            Transform visual = EnsureChild(root.transform, "Visual", visualOffset);
            EnsureVisualComponents(visual.gameObject, null, sortingOrder, Color.white, sprite, controller);

            var oneShot = root.GetComponent<OneShotVfx>();
            if (oneShot == null) oneShot = root.AddComponent<OneShotVfx>();
            var so = new SerializedObject(oneShot);
            so.FindProperty("lifetime").floatValue = lifetime;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (existing != null) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);

            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        static Material StripRootSpriteAndAnimator(GameObject root)
        {
            Material preserved = null;
            var rootRenderer = root.GetComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                preserved = rootRenderer.sharedMaterial;
                Object.DestroyImmediate(rootRenderer, true);
            }

            var rootAnimator = root.GetComponent<Animator>();
            if (rootAnimator != null)
                Object.DestroyImmediate(rootAnimator, true);

            return preserved;
        }

        static Transform EnsureChild(Transform parent, string name, Vector3 localPosition)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }

            child.localPosition = localPosition;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            return child;
        }

        static (SpriteRenderer renderer, Animator animator) EnsureVisualComponents(
            GameObject visualGo, Material material, int sortingOrder, Color color, object spriteOrClipName, AnimatorController controller)
        {
            var renderer = visualGo.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visualGo.AddComponent<SpriteRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.color = color;
            renderer.sprite = spriteOrClipName as Sprite ?? FirstSprite(spriteOrClipName as string);

            var animator = visualGo.GetComponent<Animator>();
            if (animator == null) animator = visualGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            return (renderer, animator);
        }

        static void SliceHorizontalStrip(string assetPath, int frames, int cellW, int cellH, float ppu, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var metas = new SpriteMetaData[frames];
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            for (int i = 0; i < frames; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = pivot
                };
            }
            importer.spritesheet = metas;
            importer.SaveAndReimport();
        }

        static void BuildSpriteClip(string clipPath, Sprite[] sprites, float frameRate, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();

            clip.name = Path.GetFileNameWithoutExtension(clipPath);
            clip.frameRate = frameRate;

            var keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / frameRate, value = sprites[i] };

            AnimationUtility.SetObjectReferenceCurve(
                clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, clipPath);
            else EditorUtility.SetDirty(clip);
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
            if (string.IsNullOrEmpty(clipName)) return null;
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

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
