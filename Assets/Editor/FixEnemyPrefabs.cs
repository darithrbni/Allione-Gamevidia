using UnityEditor;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    // Rapikan prefab musuh: buang label uji, hilangkan warna merah, hadapkan ke kiri,
    // dan ganti collider kecil di kaki dengan kotak sebesar badan supaya pesawat kertas bisa kena.
    public static class FixEnemyPrefabs
    {
        static readonly string[] Prefabs =
        {
            "Assets/Asset/Placeholder/Enemy_Guru.prefab",
            "Assets/Asset/Placeholder/Enemy_Satpam.prefab",
            "Assets/Asset/Placeholder/Enemy_Osis.prefab",
        };

        // badan karakter di dalam sprite 96x96 pada 32 piksel per unit
        const float BodyWidth = 0.55f;
        const float BodyHeight = 1.35f;
        const float BodyCenterY = 0.72f;

        [MenuItem("Tools/School the Teach/Fix Enemy Prefabs")]
        public static void Fix()
        {
            foreach (string path in Prefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null)
                {
                    Debug.LogWarning("[EnemyFix] prefab tidak ada: " + path);
                    continue;
                }

                // label "Guru 400" hanya untuk debug
                var label = root.GetComponent<SchoolTheTeach.Test.EnemyLabel>();
                if (label != null) Object.DestroyImmediate(label);

                var renderer = root.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.color = Color.white;
                    renderer.flipX = true;
                }

                // collider lama 0.4 di titik kaki, terlalu kecil untuk kena lemparan mendatar
                var circle = root.GetComponent<CircleCollider2D>();
                if (circle != null) Object.DestroyImmediate(circle);

                var box = root.GetComponent<BoxCollider2D>();
                if (box == null) box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = false;
                box.size = new Vector2(BodyWidth, BodyHeight);
                box.offset = new Vector2(0f, BodyCenterY);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log("[EnemyFix] " + path + " selesai");
            }

            AssetDatabase.SaveAssets();
        }
    }
}
