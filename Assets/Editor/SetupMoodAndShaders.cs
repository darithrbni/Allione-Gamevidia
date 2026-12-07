using System.IO;
using SchoolTheTeach.Actor;
using SchoolTheTeach.Encounter;
using SchoolTheTeach.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SchoolTheTeach.EditorTools
{
    public static class SetupMoodAndShaders
    {
        const string AdityaScenePath = "Assets/Scenes/Aditya's Scene/UI Integrated.unity";
        const string DissolveShaderName = "SchoolTheTeach/SpriteDissolve2D";
        const string HdrGlowShaderName = "SchoolTheTeach/SpriteHdrGlow2D";
        const string SunbeamShaderName = "SchoolTheTeach/SpriteSunbeam2D";
        const string PlayerFlashMatPath = "Assets/Materials/Mat_PlayerHitFlash.mat";
        const string EnemyDissolveMatPath = "Assets/Materials/Mat_EnemyDissolve.mat";
        const string VfxGlowMatPath = "Assets/Materials/Mat_VfxHdrGlow.mat";
        const string SunbeamFullMatPath = "Assets/Materials/Mat_WindowSunbeam_Full.mat";
        const string SunbeamDoorMatPath = "Assets/Materials/Mat_WindowSunbeam_Door.mat";
        const string MoodProfilePath = "Assets/Settings/CorridorMoodProfile.asset";

        [MenuItem("Tools/School the Teach/Apply Mood, Shaders & Fix Bounds")]
        public static void ApplyAll()
        {
            EnsureSunbeamMaterials();
            BlockBackground.Apply();

            Material playerFlashMat = EnsurePlayerFlashMaterial();
            Material enemyDissolveMat = AssetDatabase.LoadAssetAtPath<Material>(EnemyDissolveMatPath);
            Material vfxGlowMat = EnsureVfxGlowMaterial();
            VolumeProfile moodProfile = EnsureMoodProfile();

            WireHitFlashOnPlayer("Assets/Prefabs/Character/Player_Arizal.prefab", playerFlashMat);
            WireHitFlashOnEnemy("Assets/Asset/Placeholder/Enemy_Guru.prefab", enemyDissolveMat);
            WireHitFlashOnEnemy("Assets/Asset/Placeholder/Enemy_Satpam.prefab", enemyDissolveMat);
            WireHitFlashOnEnemy("Assets/Asset/Placeholder/Enemy_Osis.prefab", enemyDissolveMat);

            WireVfxMaterial("Assets/Prefabs/VFX/AttackGlow.prefab", "Visual", vfxGlowMat);
            WireVfxMaterial("Assets/Prefabs/Projectile/WonderOrb.prefab", "Visual", vfxGlowMat);

            FixGuruChase();
            FixOsisSupport();
            UpdateAdityaScene(moodProfile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MoodSetup] Selesai: TrashBin bersih, BG dim 0.87, DepthArea X=116, HitFlash2D + HDR Bloom + CorridorMoodDirector aktif.");
        }

        [MenuItem("Tools/School the Teach/Fix Guru Chase")]
        public static void FixGuruChase()
        {
            const string guruPrefabPath = "Assets/Asset/Placeholder/Enemy_Guru.prefab";
            var root = PrefabUtility.LoadPrefabContents(guruPrefabPath);
            if (root == null)
            {
                Debug.LogError("[GuruFix] Prefab tidak ditemukan: " + guruPrefabPath);
                return;
            }

            var chase = root.GetComponent<ChaseBehaviour>();
            if (chase == null) chase = root.AddComponent<ChaseBehaviour>();

            var so = new SerializedObject(chase);
            so.FindProperty("stopMargin").floatValue = 0.55f;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, guruPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[GuruFix] Enemy_Guru.prefab ChaseBehaviour (stopMargin=0.55) selesai dipasang.");
        }

        [MenuItem("Tools/School the Teach/Fix Osis Support")]
        public static void FixOsisSupport()
        {
            const string osisPrefabPath = "Assets/Asset/Placeholder/Enemy_Osis.prefab";
            const string glowPrefabPath = "Assets/Prefabs/VFX/AttackGlow.prefab";

            var root = PrefabUtility.LoadPrefabContents(osisPrefabPath);
            var glowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(glowPrefabPath);
            if (root == null)
            {
                Debug.LogError("[OsisFix] Prefab tidak ditemukan: " + osisPrefabPath);
                return;
            }

            var support = root.GetComponent<SupportBehaviour>();
            if (support == null) support = root.AddComponent<SupportBehaviour>();

            var so = new SerializedObject(support);
            so.FindProperty("holdDuration").floatValue = 0.70f;
            so.FindProperty("buffGlowPrefab").objectReferenceValue = glowPrefab;
            so.FindProperty("glowOffset").vector2Value = new Vector2(0f, 1.25f);
            so.FindProperty("buffTint").colorValue = new Color(0.35f, 1.00f, 0.55f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, osisPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[OsisFix] Enemy_Osis.prefab SupportBehaviour + emerald buff glow selesai dipasang.");
        }

        static void EnsureSunbeamMaterials()
        {
            Shader shader = Shader.Find(SunbeamShaderName);
            if (shader == null)
            {
                Debug.LogError("[MoodSetup] Shader tidak ditemukan: " + SunbeamShaderName);
                return;
            }

            EnsureDir("Assets/Materials");

            CreateOrUpdateSunbeamMat(
                shader,
                SunbeamFullMatPath,
                new Vector4(0.245f, 0.085f, 0.85f, 0.26f),
                new Vector4(0.365f, 0.095f, 1.00f, 0.26f));

            CreateOrUpdateSunbeamMat(
                shader,
                SunbeamDoorMatPath,
                new Vector4(0.715f, 0.090f, 0.95f, 0.26f),
                new Vector4(0.715f, 0.090f, 0.00f, 0.26f));
        }

        static void CreateOrUpdateSunbeamMat(Shader shader, string matPath, Vector4 beam1, Vector4 beam2)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetVector("_Beam1", beam1);
            mat.SetVector("_Beam2", beam2);
            mat.SetVector("_FadeY", new Vector4(0.14f, 0.29f, 0.48f, 0.96f));
            EditorUtility.SetDirty(mat);
        }

        static Material EnsurePlayerFlashMaterial()
        {
            Shader shader = Shader.Find(DissolveShaderName);
            if (shader == null)
            {
                Debug.LogError("[MoodSetup] Shader tidak ditemukan: " + DissolveShaderName);
                return null;
            }

            EnsureDir("Assets/Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PlayerFlashMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, PlayerFlashMatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetFloat("_DissolveProgress", 0f);
            mat.SetFloat("_FlashAmount", 0f);
            mat.SetColor("_FlashColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureVfxGlowMaterial()
        {
            Shader shader = Shader.Find(HdrGlowShaderName);
            if (shader == null)
            {
                Debug.LogError("[MoodSetup] Shader tidak ditemukan: " + HdrGlowShaderName);
                return null;
            }

            EnsureDir("Assets/Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(VfxGlowMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, VfxGlowMatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_GlowTint", new Color(1.55f, 1.55f, 1.55f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static VolumeProfile EnsureMoodProfile()
        {
            EnsureDir("Assets/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MoodProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, MoodProfilePath);
            }

            if (!profile.TryGet(out ColorAdjustments colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.colorFilter.Override(new Color(0.96f, 1.00f, 1.04f, 1f));
            colorAdj.contrast.Override(7f);
            colorAdj.saturation.Override(4f);
            colorAdj.postExposure.Override(0.02f);

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.52f);

            if (!profile.TryGet(out Vignette vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.35f);
            vignette.color.Override(new Color(0.06f, 0.08f, 0.14f, 1f));

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void WireHitFlashOnPlayer(string prefabPath, Material flashMat)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            Transform playerChild = root.transform.Find("Player");
            SpriteRenderer sr = playerChild != null ? playerChild.GetComponent<SpriteRenderer>() : root.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && flashMat != null) sr.sharedMaterial = flashMat;

            var flash = root.GetComponent<HitFlash2D>();
            if (flash == null) flash = root.AddComponent<HitFlash2D>();

            var so = new SerializedObject(flash);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("flashMaterial").objectReferenceValue = flashMat;
            so.FindProperty("flashDuration").floatValue = 0.07f;
            so.FindProperty("flashColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void WireHitFlashOnEnemy(string prefabPath, Material dissolveMat)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
            if (sr == null) sr = root.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && dissolveMat != null) sr.sharedMaterial = dissolveMat;

            var flash = root.GetComponent<HitFlash2D>();
            if (flash == null) flash = root.AddComponent<HitFlash2D>();

            var so = new SerializedObject(flash);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("flashMaterial").objectReferenceValue = dissolveMat;
            so.FindProperty("flashDuration").floatValue = 0.07f;
            so.FindProperty("flashColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void WireVfxMaterial(string prefabPath, string childName, Material mat)
        {
            if (mat == null) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            Transform child = string.IsNullOrEmpty(childName) ? root.transform : root.transform.Find(childName);
            SpriteRenderer sr = child != null ? child.GetComponent<SpriteRenderer>() : root.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) sr.sharedMaterial = mat;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void UpdateAdityaScene(VolumeProfile profile)
        {
            Scene scene = EditorSceneManager.OpenScene(AdityaScenePath, OpenSceneMode.Single);
            Transform playerTransform = null;

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "DepthArea (Copy)")
                {
                    root.transform.localPosition = new Vector3(116f, 0f, 0f);
                }
                else if (root.GetComponent<PlayerMovementInput>() != null)
                {
                    playerTransform = root.transform;
                }
            }

            if (Camera.main != null)
            {
                var camData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = Camera.main.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                EditorUtility.SetDirty(camData);
            }

            GameObject moodGo = GameObject.Find("CorridorMood");
            if (moodGo == null) moodGo = new GameObject("CorridorMood");

            var volume = moodGo.GetComponent<Volume>();
            if (volume == null) volume = moodGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            Transform globalLightTf = moodGo.transform.Find("GlobalLight2D");
            if (globalLightTf == null)
            {
                var lightGo = new GameObject("GlobalLight2D");
                lightGo.transform.SetParent(moodGo.transform, false);
                globalLightTf = lightGo.transform;
            }
            var globalLight = globalLightTf.GetComponent<Light2D>();
            if (globalLight == null) globalLight = globalLightTf.gameObject.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.92f, 0.96f, 1.00f, 1f);
            globalLight.intensity = 0.86f;

            var director = moodGo.GetComponent<CorridorMoodDirector>();
            if (director == null) director = moodGo.AddComponent<CorridorMoodDirector>();
            director.ResetDefaultPresets();
            EditorUtility.SetDirty(director);

            var so = new SerializedObject(director);
            so.FindProperty("globalVolume").objectReferenceValue = volume;
            so.FindProperty("globalLight").objectReferenceValue = globalLight;
            if (playerTransform != null)
                so.FindProperty("player").objectReferenceValue = playerTransform;
            so.FindProperty("totalCorridorLength").floatValue = 230.4f;
            so.FindProperty("debugOverrideProgress").floatValue = -1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void EnsureDir(string assetDir)
        {
            if (!Directory.Exists(assetDir))
                Directory.CreateDirectory(assetDir);
        }
    }
}
