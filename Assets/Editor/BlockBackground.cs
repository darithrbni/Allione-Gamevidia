using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SchoolTheTeach.EditorTools
{
    // Memasang latar koridor dengan elemen terpisah (loker, tempat sampah, jendela, pintu)
    // beserta collider pada benda penghalang dan variasi tata letak deterministik per block.
    public static class BlockBackground
    {
        const string LayersFolder = "Assets/Asset/Sprite/Environment/Layers";
        const string BackgroundName = "Background";
        const float HalfWidth = 19.2f;

        struct PanelLayout
        {
            public bool WindowFull;
            public bool WindowDoor;
            public bool ShoeRack;
            public bool TrashBin;
            public bool ShoeRackBack;

            public PanelLayout(bool windowFull, bool windowDoor, bool shoeRack, bool trashBin, bool shoeRackBack)
            {
                WindowFull = windowFull;
                WindowDoor = windowDoor;
                ShoeRack = shoeRack;
                TrashBin = trashBin;
                ShoeRackBack = shoeRackBack;
            }
        }

        // Tata letak hardcoded per lorong (tanpa RNG): kiri dan kanan tiap block (Block_1..Block_6).
        static readonly (PanelLayout left, PanelLayout right)[] BlockLayouts =
        {
            // Block 1: lengkap di kiri, kanan tanpa loker (ruang gerak terbuka ke arah Guru pertama)
            (new PanelLayout(true, true, true, true, true),   new PanelLayout(true, true, false, true, false)),
            // Block 2: kiri punya loker tanpa tong sampah, kanan ada loker + tong sampah + loker depan
            (new PanelLayout(true, true, true, false, false), new PanelLayout(true, false, true, true, true)),
            // Block 3: kiri tong sampah di lorong terbuka, kanan jendela + pintu + loker
            (new PanelLayout(true, true, false, true, false), new PanelLayout(true, true, true, false, false)),
            // Block 4: kiri loker + tong + loker depan, kanan jendela + pintu + tong
            (new PanelLayout(true, false, true, true, true),  new PanelLayout(true, true, false, true, false)),
            // Block 5: kiri koridor bersih jendela + pintu, kanan loker + loker depan
            (new PanelLayout(true, true, false, false, false),new PanelLayout(true, true, true, false, true)),
            // Block 6: kiri loker + tong, kanan lengkap semua elemen koridor
            (new PanelLayout(true, false, true, true, false), new PanelLayout(true, true, true, true, true)),
        };

        [MenuItem("Tools/School the Teach/Apply Block Background")]
        public static void Apply()
        {
            Sprite baseSprite = LoadCrispSprite("BG_Corridor_Base.png");
            Sprite windowFull = LoadCrispSprite("BG_Window_Full.png");
            Sprite windowDoor = LoadCrispSprite("BG_Window_Door.png");
            Material sunbeamFullMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_WindowSunbeam_Full.mat");
            Material sunbeamDoorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_WindowSunbeam_Door.mat");
            Sprite shoeRack = LoadCrispSprite("BG_Shoe_Rack.png");
            Sprite trashBin = LoadCrispSprite("BG_Trash_Bin.png");
            Sprite shoeRackBack = LoadCrispSprite("BG_Shoe_Rack_Back.png");

            if (baseSprite == null)
            {
                Debug.LogError("[BlockBg] Sprite dasar tidak ditemukan di " + LayersFolder);
                return;
            }

            for (int i = 0; i < BlockLayouts.Length; i++)
            {
                string path = $"Assets/Asset/Placeholder/Block_{i + 1}.prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null)
                {
                    Debug.LogWarning("[BlockBg] Prefab tidak ada: " + path);
                    continue;
                }

                var old = root.transform.Find(BackgroundName);
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var bg = new GameObject(BackgroundName);
                bg.transform.SetParent(root.transform, false);
                bg.transform.localPosition = new Vector3(HalfWidth, 0f, 0f);

                var (left, right) = BlockLayouts[i];
                BuildPanel(bg.transform, "BG Left", -HalfWidth * 0.5f, left, baseSprite, windowFull, windowDoor, sunbeamFullMat, sunbeamDoorMat, shoeRack, trashBin, shoeRackBack);
                BuildPanel(bg.transform, "BG Right", HalfWidth * 0.5f, right, baseSprite, windowFull, windowDoor, sunbeamFullMat, sunbeamDoorMat, shoeRack, trashBin, shoeRackBack);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log($"[BlockBg] Block_{i + 1}.prefab selesai");
            }

            AssetDatabase.SaveAssets();
            RemoveSceneBackgroundIfOpen();
        }

        static void BuildPanel(
            Transform parent, string panelName, float localX, PanelLayout layout,
            Sprite baseSprite, Sprite windowFull, Sprite windowDoor,
            Material sunbeamFullMat, Material sunbeamDoorMat,
            Sprite shoeRack, Sprite trashBin, Sprite shoeRackBack)
        {
            var panel = new GameObject(panelName);
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = new Vector3(localX, 0f, 0f);

            AddLayer(panel.transform, "CorridorBase", baseSprite, -10);
            if (layout.WindowFull && windowFull != null)
            {
                AddLayer(panel.transform, "WindowFull", windowFull, -9);
                if (sunbeamFullMat != null) AddSunbeamLayer(panel.transform, "WindowSunbeam_Full", baseSprite, sunbeamFullMat);
            }
            if (layout.WindowDoor && windowDoor != null)
            {
                AddLayer(panel.transform, "WindowDoor", windowDoor, -9);
                if (sunbeamDoorMat != null) AddSunbeamLayer(panel.transform, "WindowSunbeam_Door", baseSprite, sunbeamDoorMat);
            }

            if (layout.ShoeRack && shoeRack != null)
            {
                var go = AddLayer(panel.transform, "ShoeRack", shoeRack, -8);
                AddBoxCollider(go, new Vector2(-3.70f, -1.24f), new Vector2(8.04f, 0.60f));
            }

            if (layout.TrashBin && trashBin != null)
            {
                var go = AddLayer(panel.transform, "TrashBin", trashBin, -8);
                AddBoxCollider(go, new Vector2(2.06f, -1.20f), new Vector2(0.68f, 0.68f));
            }

            if (layout.ShoeRackBack && shoeRackBack != null)
            {
                var go = AddLayer(panel.transform, "ShoeRackBack", shoeRackBack, 10);
                AddBoxCollider(go, new Vector2(0.84f, -5.15f), new Vector2(14.64f, 0.50f));
            }
        }

        static GameObject AddLayer(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
            return go;
        }

        static void AddSunbeamLayer(Transform parent, string name, Sprite sprite, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -6;
            sr.color = new Color(1f, 0.85f, 0.48f, 0.27f);
            if (mat != null) sr.sharedMaterial = mat;
        }

        static void AddBoxCollider(GameObject go, Vector2 offset, Vector2 size)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.offset = offset;
            col.size = size;
        }

        static Sprite LoadCrispSprite(string fileName)
        {
            string path = $"{LayersFolder}/{fileName}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f ||
                    importer.filterMode != FilterMode.Point ||
                    importer.mipmapEnabled ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    importer.filterMode = FilterMode.Point;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Zebra lama adalah objek terpisah di scene jika dijalankan interaktif dengan scene terbuka.
        static void RemoveSceneBackgroundIfOpen()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;

            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != BackgroundName) continue;
                Object.DestroyImmediate(root);
                changed = true;
                Debug.Log("[BlockBg] Background zebra di scene dihapus");
                break;
            }

            if (changed && !Application.isBatchMode)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
