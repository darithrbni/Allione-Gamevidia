using SchoolTheTeach.Encounter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Menyusun 6 block sesuai GDD: latar Background_v4 dua potong per block, ground, dan marker musuh.
    public static class SetupBlocks
    {
        const string SpriteFolder = "Assets/Asset/Placeholder";
        const string DataFolder = "Assets/Script/SOScript/Test";
        const string BackgroundPath = "Assets/Asset/Sprite/Environment/Background_v4.png";
        const string GuruPath = "Assets/Asset/Placeholder/Enemy_Guru.prefab";
        const string SatpamPath = "Assets/Asset/Placeholder/Enemy_Satpam.prefab";
        const string OsisPath = "Assets/Asset/Placeholder/Enemy_Osis.prefab";

        // latar 1920x1080 pada 100 piksel per unit = 19.2 unit, dua potong = satu block
        const float BackgroundWidth = 19.2f;
        const float BlockWidth = BackgroundWidth * 2f;
        const float GroundY = -2.5f;

        // baris atas, tengah, bawah. Dihitung dari DepthArea sekarang: -1.56 sampai -4.28.
        static readonly float[] RowY = { -1.9f, -2.92f, -3.94f };

        [MenuItem("Tools/School the Teach/Setup Blocks")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[Blocks] Scene aktif belum disimpan.");
                return;
            }

            var background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            var white = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/white.png");
            var guru = AssetDatabase.LoadAssetAtPath<GameObject>(GuruPath);
            var satpam = AssetDatabase.LoadAssetAtPath<GameObject>(SatpamPath);
            var osis = AssetDatabase.LoadAssetAtPath<GameObject>(OsisPath);

            if (background == null || white == null || guru == null || satpam == null || osis == null)
            {
                Debug.LogError("[Blocks] aset tidak lengkap. Cek latar, white sprite, dan tiga prefab musuh.");
                return;
            }

            var blocks = new BlockSO[6];

            for (int i = 0; i < 6; i++)
            {
                var prefab = BuildPrefab(i + 1, background, white, guru, satpam, osis);
                blocks[i] = BuildBlockAsset(i + 1, prefab);
            }

            var level = BuildLevelAsset(blocks);
            AssignLevel(level);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Blocks] selesai. 6 block, lebar {BlockWidth} unit, level={level.name}.");
        }

        static GameObject BuildPrefab(int index, Sprite background, Sprite white,
            GameObject guru, GameObject satpam, GameObject osis)
        {
            var root = new GameObject("Block_" + index);

            var ground = new GameObject("Ground");
            ground.transform.SetParent(root.transform, false);
            ground.transform.localPosition = new Vector3(BlockWidth * 0.5f, GroundY, 0f);
            ground.transform.localScale = new Vector3(BlockWidth, 0.2f, 1f);

            var groundSr = ground.AddComponent<SpriteRenderer>();
            groundSr.sprite = white;
            groundSr.color = new Color(0.35f, 0.36f, 0.42f);
            groundSr.sortingOrder = 0;

            BuildBackground(root.transform, background);
            BuildMarkers(root.transform, index, guru, satpam, osis);

            string path = $"{SpriteFolder}/Block_{index}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void BuildBackground(Transform root, Sprite sprite)
        {
            var bg = new GameObject("Background");
            bg.transform.SetParent(root, false);
            bg.transform.localPosition = new Vector3(BlockWidth * 0.5f, 0f, 0f);

            // dua potong bersebelahan, masing-masing selebar satu gambar asli
            for (int i = 0; i < 2; i++)
            {
                var half = new GameObject(i == 0 ? "BG Left" : "BG Right");
                half.transform.SetParent(bg.transform, false);
                half.transform.localPosition = new Vector3((i == 0 ? -1f : 1f) * BackgroundWidth * 0.5f, 0f, 0f);

                var sr = half.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = -10;
            }
        }

        static void BuildMarkers(Transform root, int index, GameObject guru, GameObject satpam, GameObject osis)
        {
            switch (index)
            {
                case 1:
                    // 3 guru: atas, tengah, bawah
                    Spawn(root, 28f, RowY[0], guru);
                    Spawn(root, 28f, RowY[1], guru);
                    Spawn(root, 28f, RowY[2], guru);
                    break;

                case 2:
                    // 3 guru belakang, 2 guru di depannya (atas dan bawah)
                    Spawn(root, 31f, RowY[0], guru);
                    Spawn(root, 31f, RowY[1], guru);
                    Spawn(root, 31f, RowY[2], guru);
                    Spawn(root, 27f, RowY[0], guru);
                    Spawn(root, 27f, RowY[2], guru);
                    break;

                case 3:
                    // 2 guru belakang, 2 satpam di depannya
                    Spawn(root, 31f, RowY[0], guru);
                    Spawn(root, 31f, RowY[2], guru);
                    Spawn(root, 27f, RowY[0], satpam);
                    Spawn(root, 27f, RowY[2], satpam);
                    break;

                case 4:
                    // 4 satpam bebas: dua kolom, atas dan bawah
                    Spawn(root, 27f, RowY[0], satpam);
                    Spawn(root, 27f, RowY[2], satpam);
                    Spawn(root, 31f, RowY[0], satpam);
                    Spawn(root, 31f, RowY[2], satpam);
                    break;

                case 5:
                    // 2 osis belakang atas dan bawah, 3 guru di depannya
                    Spawn(root, 32f, RowY[0], osis);
                    Spawn(root, 32f, RowY[2], osis);
                    Spawn(root, 28f, RowY[0], guru);
                    Spawn(root, 28f, RowY[1], guru);
                    Spawn(root, 28f, RowY[2], guru);
                    break;

                case 6:
                    // belakang atas: 1 osis 1 guru, bawah: 1 osis 1 guru, depan: 2 satpam
                    Spawn(root, 33f, RowY[0], osis);
                    Spawn(root, 30f, RowY[0], guru);
                    Spawn(root, 33f, RowY[2], osis);
                    Spawn(root, 30f, RowY[2], guru);
                    Spawn(root, 26f, RowY[0], satpam);
                    Spawn(root, 26f, RowY[2], satpam);
                    break;
            }
        }

        static void Spawn(Transform root, float x, float y, GameObject prefab)
        {
            var go = new GameObject("EnemySpawn");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(x, y, 0f);

            var marker = go.AddComponent<EnemySpawnPoint>();
            marker.SetPrefab(prefab);

            // Guru dan Osis memakai area tetap, jadi kotaknya diisi sekali di sini
            bool holds = prefab.name.Contains("Guru") || prefab.name.Contains("Osis");
            if (!holds) return;

            var so = new SerializedObject(marker);
            so.FindProperty("roamSize").vector2Value = new Vector2(8f, 4f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static BlockSO BuildBlockAsset(int index, GameObject prefab)
        {
            string path = $"{DataFolder}/Block_{index}.asset";
            AssetDatabase.DeleteAsset(path);

            var block = ScriptableObject.CreateInstance<BlockSO>();
            block.id = "Block_" + index;
            block.blockPrefab = prefab;
            block.anchorOffset = 0f;

            AssetDatabase.CreateAsset(block, path);
            return block;
        }

        static LevelSO BuildLevelAsset(BlockSO[] blocks)
        {
            string path = $"{DataFolder}/Level_6.asset";
            AssetDatabase.DeleteAsset(path);

            var level = ScriptableObject.CreateInstance<LevelSO>();
            level.blocks = blocks;

            AssetDatabase.CreateAsset(level, path);
            return level;
        }

        static void AssignLevel(LevelSO level)
        {
            var runner = Object.FindObjectOfType<BlockRunner>();
            if (runner == null)
            {
                Debug.LogWarning("[Blocks] BlockRunner tidak ada di scene, level tidak dipasang.");
                return;
            }

            var so = new SerializedObject(runner);
            so.FindProperty("level").objectReferenceValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
