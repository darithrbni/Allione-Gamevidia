using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    /// <summary>
    /// Imports .aseprite character assets and generates standalone clips and Animator Controllers.
    /// </summary>
    public static class AsepriteSetupBuilder
    {
        const string AutoRunFlagPath = "Temp/setup-aseprite.flag";
        const string AnimatedRootFolder = "Assets/Prefabs/AnimatedSprites";
        const string ClipsFolder = "Assets/Prefabs/AnimatedSprites/Clips";
        const float PixelsPerUnit = 32f;
        static readonly Vector2 FootPivot = new Vector2(0.5f, 17f / 96f);

        static readonly ActorSpec ArizalSpec = new ActorSpec(
            actorName: "Arizal",
            asepritePath: "Assets/Asset/Sprite/Character/Arizal.aseprite",
            controllerPath: "Assets/Prefabs/AnimatedSprites/Arizal_Animator.controller",
            requiredStates: new[] { "Idle", "Walk", "Dash", "Throw", "Think", "ThinkIdle", "Point", "TakeHit", "Deadahh1", "Deadahh2" },
            oneShotStates: new[] { "Dash", "Throw", "Think", "Point", "TakeHit", "Deadahh1", "Deadahh2" },
            clipAliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Idle", "Idle" },
                { "Walk", "Walk" },
                { "Dash", "Dash" },
                { "Throw", "Throw" },
                { "Think", "Think" },
                { "Think Idle", "ThinkIdle" },
                { "Point", "Point" },
                { "Take Hit", "TakeHit" },
                { "Deadahh 1", "Deadahh1" },
                { "Deadahh 2", "Deadahh2" }
            });

        static readonly ActorSpec GuruSpec = new ActorSpec(
            actorName: "Guru",
            asepritePath: "Assets/Asset/Sprite/Enemy/Guru.aseprite",
            controllerPath: "Assets/Prefabs/AnimatedSprites/Guru_Animator.controller",
            requiredStates: new[] { "Idle", "Walk", "ThrowChalk" },
            oneShotStates: new[] { "ThrowChalk" },
            clipAliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Idle", "Idle" },
                { "Walk", "Walk" },
                { "Throw", "ThrowChalk" },
                { "ThrowChalk", "ThrowChalk" }
            });

        static readonly (string Tag, string Clip, bool Loop)[] GuruEffects =
        {
            ("Chalk Idle", "Chalk_Idle", true),
            ("Chalk Collide", "Chalk_Collide", false),
            ("Buff", "Buff", false),
            ("Buff Idle", "Buff_Idle", true)
        };

        static readonly (string Tag, string Clip, bool Loop)[] ArizalEffects =
        {
            ("Plane", "Plane", true),
            ("Plane crash", "Plane_Crash", false),
            ("Orb", "Orb", true),
            ("Orb Crash", "Orb_Crash", false),
            ("Glow", "Glow", false)
        };

        static readonly ActorSpec SatpamSpec = new ActorSpec(
            actorName: "Satpam",
            asepritePath: "Assets/Asset/Sprite/Enemy/Satpam.aseprite",
            controllerPath: "Assets/Prefabs/AnimatedSprites/Satpam_Animator.controller",
            requiredStates: new[] { "Idle", "Walk", "Attack" },
            oneShotStates: new[] { "Attack" },
            clipAliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Idle", "Idle" },
                { "Satpam_Clip", "Idle" },
                { "Walk", "Walk" },
                { "Attack", "Attack" }
            });

        static readonly ActorSpec OsisSpec = new ActorSpec(
            actorName: "Osis",
            asepritePath: "Assets/Asset/Sprite/Enemy/Osis.aseprite",
            controllerPath: "Assets/Prefabs/AnimatedSprites/Osis_Animator.controller",
            requiredStates: new[] { "Idle", "Walk", "Support", "SupportIdle" },
            oneShotStates: new[] { "Support" },
            clipAliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Idle", "Idle" },
                { "Osis_Clip", "Idle" },
                { "Walk", "Walk" },
                { "Support", "Support" },
                { "Support Idle", "SupportIdle" }
            });

        [InitializeOnLoadMethod]
        static void AutoRunIfFlagged()
        {
            if (!File.Exists(AutoRunFlagPath)) return;

            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(AutoRunFlagPath)) return;
                File.Delete(AutoRunFlagPath);
                SetupAsepriteAssets();
            };
        }

        [MenuItem("Tools/School the Teach/Setup Aseprite Assets")]
        public static void SetupAsepriteAssets()
        {
            EnsureFolder(AnimatedRootFolder);
            EnsureFolder(ClipsFolder);

            var specs = new[] { ArizalSpec, GuruSpec, SatpamSpec, OsisSpec };
            int configuredCount = 0;

            foreach (ActorSpec spec in specs)
            {
                if (SetupActor(spec))
                    configuredCount++;
            }

            if (File.Exists(GuruSpec.asepritePath))
                ExtractEffects(GuruSpec, GuruEffects);
            if (File.Exists(ArizalSpec.asepritePath))
                ExtractEffects(ArizalSpec, ArizalEffects);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AsepriteSetup] Selesai mengkonfigurasi {configuredCount}/{specs.Length} karakter Aseprite.");
        }

        [MenuItem("Tools/School the Teach/Setup Arizal Animations")]
        public static void SetupArizalAnimations()
        {
            EnsureFolder(AnimatedRootFolder);
            EnsureFolder(ClipsFolder);
            if (SetupActor(ArizalSpec))
            {
                ExtractEffects(ArizalSpec, ArizalEffects);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tools/School the Teach/Setup Guru Effects")]
        public static void SetupGuruEffects()
        {
            RefreshGuruClips();
            AssetDatabase.SaveAssets();
        }

        // Mengekstrak klip karakter dan efek Guru dari Guru.aseprite agar tetap tersinkron.
        public static void RefreshGuruClips()
        {
            RefreshActorAndEffects(GuruSpec, GuruEffects);
        }

        // Mengekstrak klip karakter dan efek Arizal serta klip Satpam terbaru.
        public static void RefreshArizalAndSatpamClips()
        {
            RefreshActorAndEffects(ArizalSpec, ArizalEffects);
            RefreshActorAndEffects(SatpamSpec, null);
        }

        static void RefreshActorAndEffects(ActorSpec spec, (string Tag, string Clip, bool Loop)[] effects)
        {
            if (!File.Exists(spec.asepritePath)) return;

            EnsureFolder(AnimatedRootFolder);
            EnsureFolder(ClipsFolder);
            ConfigureImporter(spec.asepritePath);
            ExtractAndSaveClips(spec, AssetDatabase.LoadAllAssetsAtPath(spec.asepritePath));
            if (effects != null)
                ExtractEffects(spec, effects);
        }

        static void ExtractEffects(ActorSpec spec, (string Tag, string Clip, bool Loop)[] effects)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath(spec.asepritePath).OfType<AnimationClip>();
            foreach (var effect in effects)
            {
                var clip = source.FirstOrDefault(candidate => string.Equals(candidate.name, effect.Tag, StringComparison.OrdinalIgnoreCase));
                if (clip == null)
                {
                    Debug.LogWarning($"[AsepriteSetup] Tag efek {spec.ActorName} belum ditemukan: {effect.Tag}");
                    continue;
                }

                SaveNormalizedClip(clip, $"{ClipsFolder}/{spec.ActorName}_{effect.Clip}.anim", effect.Loop);
            }
        }

        static bool SetupActor(ActorSpec spec)
        {
            if (!File.Exists(spec.asepritePath))
            {
                Debug.LogWarning($"[AsepriteSetup] File tidak ditemukan: {spec.asepritePath}");
                return false;
            }

            ConfigureImporter(spec.asepritePath);

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(spec.asepritePath);
            Dictionary<string, AnimationClip> stateClips = ExtractAndSaveClips(spec, subAssets);
            CreateOrUpdateController(spec, stateClips);

            return true;
        }

        static void ConfigureImporter(string asepritePath)
        {
            var importer = AssetImporter.GetAtPath(asepritePath) as AsepriteImporter;
            if (importer == null)
                throw new InvalidOperationException($"AssetImporter bukan AsepriteImporter untuk {asepritePath}");

            TextureImporterPlatformSettings platform = importer.GetImporterPlatformSettings(BuildTarget.NoTarget);
            bool changed = importer.importMode != FileImportModes.AnimatedSprite ||
                           importer.layerImportMode != LayerImportModes.MergeFrame ||
                           importer.includeHiddenLayers ||
                           importer.spritePixelsPerUnit != PixelsPerUnit ||
                           importer.filterMode != FilterMode.Point ||
                           importer.mipmapEnabled ||
                           importer.pivotSpace != PivotSpaces.Canvas ||
                           importer.pivotAlignment != SpriteAlignment.Custom ||
                           importer.customPivotPosition != FootPivot ||
                           importer.generateModelPrefab ||
                           !importer.generateAnimationClips ||
                           platform.overridden ||
                           platform.textureCompression != TextureImporterCompression.Uncompressed ||
                           platform.format != TextureImporterFormat.Automatic;
            if (!changed) return;

            importer.importMode = FileImportModes.AnimatedSprite;
            importer.layerImportMode = LayerImportModes.MergeFrame;
            importer.includeHiddenLayers = false;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.pivotSpace = PivotSpaces.Canvas;
            importer.pivotAlignment = SpriteAlignment.Custom;
            importer.customPivotPosition = FootPivot;
            importer.generateModelPrefab = false;
            importer.generateAnimationClips = true;

            platform.overridden = false;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.format = TextureImporterFormat.Automatic;
            importer.SetImporterPlatformSettings(platform);

            importer.SaveAndReimport();
        }

        static Dictionary<string, AnimationClip> ExtractAndSaveClips(ActorSpec spec, UnityEngine.Object[] subAssets)
        {
            var result = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            var oneShotSet = new HashSet<string>(spec.oneShotStates, StringComparer.Ordinal);

            foreach (UnityEngine.Object obj in subAssets)
            {
                var sourceClip = obj as AnimationClip;
                if (sourceClip == null || sourceClip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    continue;

                string targetState = ResolveStateName(spec, sourceClip.name);
                if (string.IsNullOrEmpty(targetState) || result.ContainsKey(targetState))
                    continue;

                bool loop = !oneShotSet.Contains(targetState) && (targetState == "Idle" || targetState == "Walk" || targetState == "ThinkIdle" || targetState == "SupportIdle");
                string clipAssetPath = $"{ClipsFolder}/{spec.ActorName}_{targetState}.anim";
                // Point is trimmed in Unity to hold the aim pose instead of playing the source recovery frames.
                var savedClip = targetState == "Point" ? AssetDatabase.LoadAssetAtPath<AnimationClip>(clipAssetPath) : null;
                result[targetState] = savedClip != null ? savedClip : SaveNormalizedClip(sourceClip, clipAssetPath, loop);
            }

            if (!result.ContainsKey("Idle"))
            {
                Sprite sprite = subAssets.OfType<Sprite>().FirstOrDefault();
                if (sprite != null)
                {
                    var still = new AnimationClip { name = spec.ActorName + "_Idle", frameRate = 12f };
                    AnimationUtility.SetObjectReferenceCurve(still,
                        EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
                        new[] { new ObjectReferenceKeyframe { time = 0f, value = sprite } });
                    result["Idle"] = SaveNormalizedClip(still, $"{ClipsFolder}/{spec.ActorName}_Idle.anim", true);
                    UnityEngine.Object.DestroyImmediate(still);
                }
            }

            return result;
        }

        static string ResolveStateName(ActorSpec spec, string importedClipName)
        {
            if (spec.ClipAliases.TryGetValue(importedClipName, out string mapped))
                return mapped;

            if (importedClipName.EndsWith("_Clip", StringComparison.OrdinalIgnoreCase) && !spec.ClipAliases.ContainsKey("Idle"))
                return "Idle";

            return null;
        }

        static AnimationClip SaveNormalizedClip(AnimationClip source, string destinationPath, bool loopTime)
        {
            var copy = new AnimationClip
            {
                name = Path.GetFileNameWithoutExtension(destinationPath),
                frameRate = source.frameRate
            };

            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
            {
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
                EditorCurveBinding normalized = binding;
                normalized.path = string.Empty;
                AnimationUtility.SetObjectReferenceCurve(copy, normalized, keys);
            }

            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                EditorCurveBinding normalized = binding;
                normalized.path = string.Empty;
                AnimationUtility.SetEditorCurve(copy, normalized, curve);
            }

            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(source);
            if (events != null && events.Length > 0)
                AnimationUtility.SetAnimationEvents(copy, events);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
            settings.loopTime = loopTime;
            AnimationUtility.SetAnimationClipSettings(copy, settings);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(destinationPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(copy, existing);
                existing.name = copy.name;
                AnimationUtility.SetAnimationClipSettings(existing, settings);
                UnityEngine.Object.DestroyImmediate(copy);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(copy, destinationPath);
            return copy;
        }

        static AnimatorController CreateOrUpdateController(ActorSpec spec, Dictionary<string, AnimationClip> stateClips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(spec.controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(spec.controllerPath);
            }

            if (controller.layers.Length == 0)
                controller.AddLayer("Base Layer");

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            foreach (ChildAnimatorState child in sm.states)
                states[child.state.name] = child.state;

            stateClips.TryGetValue("Idle", out AnimationClip idleClip);
            stateClips.TryGetValue("Walk", out AnimationClip walkClip);

            var oneShotSet = new HashSet<string>(spec.oneShotStates, StringComparer.Ordinal);
            var createdStates = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);

            for (int i = 0; i < spec.RequiredStates.Length; i++)
            {
                string stateName = spec.RequiredStates[i];
                bool isNew = !states.TryGetValue(stateName, out AnimatorState state);
                if (isNew)
                {
                    state = sm.AddState(stateName, new Vector3(280f, i * 65f, 0f));
                    states[stateName] = state;
                    createdStates[stateName] = state;
                }

                AnimationClip motion = null;
                if (!stateClips.TryGetValue(stateName, out motion))
                    motion = stateName == "Dash" ? (walkClip ?? idleClip) : idleClip;

                if (isNew || state.motion == null || stateClips.ContainsKey(stateName))
                    state.motion = motion;

                if (stateName == "Idle" && (isNew || sm.defaultState == null))
                    sm.defaultState = state;
            }

            if (states.TryGetValue("Idle", out AnimatorState idleState))
            {
                foreach (string oneShot in oneShotSet)
                {
                    if (oneShot == "Point" || oneShot == "Deadahh1" || oneShot == "Deadahh2" ||
                        !createdStates.TryGetValue(oneShot, out AnimatorState actionState))
                        continue;

                    AnimatorState destination = idleState;
                    if (oneShot == "Think" && states.TryGetValue("ThinkIdle", out AnimatorState thinkIdle))
                        destination = thinkIdle;
                    else if (oneShot == "Support" && states.TryGetValue("SupportIdle", out AnimatorState supportIdle))
                        destination = supportIdle;
                    AnimatorStateTransition transition = actionState.AddTransition(destination);
                    transition.hasExitTime = true;
                    transition.exitTime = 1f;
                    transition.hasFixedDuration = true;
                    transition.duration = 0f;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        sealed class ActorSpec
        {
            public readonly string ActorName;
            public readonly string asepritePath;
            public readonly string controllerPath;
            public readonly string[] RequiredStates;
            public readonly string[] oneShotStates;
            public readonly Dictionary<string, string> ClipAliases;

            public ActorSpec(
                string actorName,
                string asepritePath,
                string controllerPath,
                string[] requiredStates,
                string[] oneShotStates,
                Dictionary<string, string> clipAliases)
            {
                ActorName = actorName;
                this.asepritePath = asepritePath;
                this.controllerPath = controllerPath;
                RequiredStates = requiredStates;
                this.oneShotStates = oneShotStates;
                ClipAliases = clipAliases;
            }
        }
    }
}
