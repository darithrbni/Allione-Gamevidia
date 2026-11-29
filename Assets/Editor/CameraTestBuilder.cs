using System.IO;
using SchoolTheTeach.Encounter;
using SchoolTheTeach.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SchoolTheTeach.EditorTools
{
    public static class CameraTestBuilder
    {
        const string SpriteFolder = "Assets/Asset/Placeholder";
        const string SpritePath = SpriteFolder + "/white.png";
        const string ZebraPath = SpriteFolder + "/zebra.png";
        const string DataFolder = "Assets/Script/SOScript/Test";
        const string ScenePath = "Assets/Scenes/Vierza's Scene/CameraTest.unity";

        const float BlockWidth = 36f;   // dua layar selebar 17.8 unit
        const float BlockGap = 0f;
        const float CameraSize = 5f;

        [MenuItem("Tools/School the Teach/Build Camera Test")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(SpriteFolder);
            EnsureFolder(DataFolder);
            Sprite sprite = EnsureWhiteSprite();
            Sprite zebra = EnsureZebraSprite();
            GameObject enemyPrefab = EnsureEnemyPrefab(sprite);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = CreateCamera();
            var follow = camera.GetComponent<CameraFollow>();

            CreateBackground(zebra, 3 * BlockWidth);

            var player = CreatePlayer(sprite);

            var blocks = new BlockSO[3];

            for (int i = 0; i < 3; i++)
            {
                GameObject blockPrefab = EnsureBlockPrefab(i, sprite, enemyPrefab);
                blocks[i] = CreateBlockAsset(i, blockPrefab);
            }

            var level = CreateLevelAsset(blocks);

            var runnerGo = new GameObject("BlockRunner");
            var runner = runnerGo.AddComponent<BlockRunner>();
            SetRef(runner, "level", level);
            SetRef(runner, "player", player.transform);
            SetRef(runner, "cameraFollow", follow);

            SetRef(follow, "target", player.transform);
            camera.transform.position = new Vector3(CameraSize * 16f / 9f, 0f, -10f);

            CreateHud(runner, player.GetComponent<TestTarget>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[CameraTest] built at " + ScenePath);
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
        }

        static GameObject CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.15f);
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<CameraFollow>();
            return go;
        }

        static GameObject CreatePlayer(Sprite sprite)
        {
            var go = new GameObject("PlayerPlaceholder");
            go.transform.position = new Vector3(4f, 0f, 0f);
            go.transform.localScale = new Vector3(1f, 2f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.35f, 0.72f, 1f);
            sr.sortingOrder = 2;

            go.AddComponent<PlaceholderWalker>();

            var target = go.AddComponent<TestTarget>();
            target.SetMaxHealth(1000f);

            var tag = new GameObject("Tag").transform;
            tag.SetParent(go.transform, false);
            tag.localPosition = new Vector3(0f, 0.85f, 0f);
            tag.localScale = new Vector3(0.4f, 0.1f, 1f);
            var tagSr = tag.gameObject.AddComponent<SpriteRenderer>();
            tagSr.sprite = sprite;
            tagSr.color = new Color(1f, 1f, 1f, 0.8f);
            tagSr.sortingOrder = 3;

            return go;
        }

        static void CreateSpawnMarker(Transform parent, Vector3 localPosition, GameObject enemyPrefab)
        {
            var go = new GameObject("EnemySpawn");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<EnemySpawnPoint>().SetPrefab(enemyPrefab);
        }

        static BlockSO CreateBlockAsset(int index, GameObject blockPrefab)
        {
            string path = $"{DataFolder}/Block_{index + 1}.asset";
            AssetDatabase.DeleteAsset(path);

            var block = ScriptableObject.CreateInstance<BlockSO>();
            block.id = $"Block_{index + 1}";
            block.blockPrefab = blockPrefab;
            block.anchorOffset = 0f;

            AssetDatabase.CreateAsset(block, path);
            return block;
        }

        static LevelSO CreateLevelAsset(BlockSO[] blocks)
        {
            string path = $"{DataFolder}/Level_Test.asset";
            AssetDatabase.DeleteAsset(path);

            var level = ScriptableObject.CreateInstance<LevelSO>();
            level.blocks = blocks;

            AssetDatabase.CreateAsset(level, path);
            return level;
        }

        static GameObject EnsureBlockPrefab(int index, Sprite sprite, GameObject enemyPrefab)
        {
            string path = $"{SpriteFolder}/Block_{index + 1}.prefab";
            AssetDatabase.DeleteAsset(path);

            var root = new GameObject($"Block_{index + 1}");

            var ground = new GameObject("Ground");
            ground.transform.SetParent(root.transform, false);
            ground.transform.localPosition = new Vector3(0f, -2.5f, 0f);
            ground.transform.localScale = new Vector3(BlockWidth, 0.2f, 1f);

            var groundSr = ground.AddComponent<SpriteRenderer>();
            groundSr.sprite = sprite;
            groundSr.color = new Color(0.35f, 0.36f, 0.42f);
            groundSr.sortingOrder = 0;

            CreateSpawnMarker(root.transform, new Vector3(9f, 0.8f, 0f), enemyPrefab);
            CreateSpawnMarker(root.transform, new Vector3(13f, -0.8f, 0f), enemyPrefab);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void CreateHud(BlockRunner runner, TestTarget playerTarget)
        {
            var canvasGo = new GameObject("TestHudCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var panel = new GameObject("StatusPanel");
            panel.transform.SetParent(canvasGo.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(24f, -24f);
            panelRect.sizeDelta = new Vector2(300f, 110f);
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0f, 0f, 0f, 0.55f);

            Text blockLabel = CreateText(panel.transform, "BlockLabel", "Block 1/3", 30, new Vector2(0f, 1f));
            blockLabel.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            blockLabel.rectTransform.sizeDelta = new Vector2(270f, 40f);

            Text enemyLabel = CreateText(panel.transform, "EnemyLabel", "Enemies 2", 26, new Vector2(0f, 1f));
            enemyLabel.rectTransform.anchoredPosition = new Vector2(16f, -58f);
            enemyLabel.rectTransform.sizeDelta = new Vector2(270f, 40f);

            var buttonGo = new GameObject("KillButton");
            buttonGo.transform.SetParent(canvasGo.transform, false);
            var buttonRect = buttonGo.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(1f, 0f);
            buttonRect.anchorMax = new Vector2(1f, 0f);
            buttonRect.pivot = new Vector2(1f, 0f);
            buttonRect.anchoredPosition = new Vector2(-24f, 24f);
            buttonRect.sizeDelta = new Vector2(240f, 64f);

            var buttonImage = buttonGo.AddComponent<Image>();
            buttonImage.color = new Color(0.72f, 0.22f, 0.22f);
            var button = buttonGo.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            var buttonLabel = CreateText(buttonGo.transform, "Label", "Kill Enemies", 26, new Vector2(0.5f, 0.5f));
            buttonLabel.alignment = TextAnchor.MiddleCenter;
            buttonLabel.rectTransform.anchoredPosition = Vector2.zero;
            buttonLabel.rectTransform.sizeDelta = new Vector2(220f, 48f);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();

            var hud = canvasGo.AddComponent<TestHud>();
            SetRef(hud, "runner", runner);
            SetRef(hud, "blockLabel", blockLabel);
            SetRef(hud, "enemyLabel", enemyLabel);
            SetRef(hud, "killButton", button);
            SetRef(hud, "playerTarget", playerTarget);
        }

        static Text CreateText(Transform parent, string name, string content, int size, Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 1f);

            var text = go.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.raycastTarget = false;

            return text;
        }

        static void CreateBackground(Sprite zebra, float width)
        {
            var go = new GameObject("Background");
            go.transform.position = new Vector3(width * 0.5f, 0f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = zebra;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, 14f);
            sr.sortingOrder = -10;
        }

        static GameObject EnsureEnemyPrefab(Sprite sprite)
        {
            string path = SpriteFolder + "/EnemyPlaceholder.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("EnemyPlaceholder");
            go.transform.localScale = new Vector3(1f, 1.6f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.9f, 0.3f, 0.3f);
            sr.sortingOrder = 2;

            go.AddComponent<TestTarget>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Sprite EnsureWhiteSprite()
        {
            if (!File.Exists(SpritePath))
            {
                var tex = new Texture2D(8, 8);
                var pixels = new Color32[64];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply();

                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 8f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        static Sprite EnsureZebraSprite()
        {
            if (!File.Exists(ZebraPath))
            {
                const int w = 64;
                const int h = 8;
                var tex = new Texture2D(w, h);
                var pixels = new Color32[w * h];

                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool light = (x / 8) % 2 == 0;
                    byte v = light ? (byte)52 : (byte)34;
                    pixels[y * w + x] = new Color32(v, v, (byte)(v + 6), 255);
                }

                tex.SetPixels32(pixels);
                tex.Apply();

                File.WriteAllBytes(ZebraPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(ZebraPath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(ZebraPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 8f;
                importer.wrapMode = TextureWrapMode.Repeat;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(ZebraPath);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

    }
}
