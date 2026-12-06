using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Memasang latar kelas ke tiap prefab block, menggantikan zebra yang dulu satu gambar untuk seluruh level.
    public static class BlockBackground
    {
        const string SpritePath = "Assets/Asset/UI/Gameplay/background test 2.png";
        const string BackgroundName = "Background";
        const float BlockWidth = 36f;
        const float ViewHeight = 10f;
        const int SortingOrder = -10;

        [MenuItem("Tools/School the Teach/Apply Block Background")]
        public static void Apply()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite == null)
            {
                Debug.LogError("[BlockBg] sprite tidak ditemukan di " + SpritePath);
                return;
            }

            for (int i = 1; i <= 3; i++)
            {
                string path = $"Assets/Asset/Placeholder/Block_{i}.prefab";
                var root = PrefabUtility.LoadPrefabContents(path);

                var old = root.transform.Find(BackgroundName);
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var bg = new GameObject(BackgroundName);
                bg.transform.SetParent(root.transform, false);

                // dua potong, kiri dan kanan, supaya rasio gambar tidak gepeng
                CreateHalf(bg.transform, sprite, "BG Left", -BlockWidth * 0.25f);
                CreateHalf(bg.transform, sprite, "BG Right", BlockWidth * 0.25f);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log("[BlockBg] " + path + " selesai");
            }

            RemoveSceneBackground();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void CreateHalf(Transform parent, Sprite sprite, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);

            // tiap potong menutup setengah lebar block dan setinggi layar
            float halfWidth = BlockWidth * 0.5f;
            Vector3 size = sprite.bounds.size;
            go.transform.localScale = new Vector3(halfWidth / size.x, ViewHeight / size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortingOrder;
        }

        // Zebra lama adalah objek terpisah di scene, bukan bagian dari block.
        static void RemoveSceneBackground()
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != BackgroundName) continue;
                Object.DestroyImmediate(root);
                Debug.Log("[BlockBg] Background zebra di scene dihapus");
                return;
            }
        }
    }
}
