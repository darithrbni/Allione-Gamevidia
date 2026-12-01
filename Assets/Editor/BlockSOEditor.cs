using SchoolTheTeach.Encounter;
using UnityEditor;
using UnityEngine;

namespace SchoolTheTeach.EditorTools
{
    [CustomEditor(typeof(BlockSO))]
    public class BlockSOEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(
                "Cara pakai block ini:\n" +
                "1. Drag prefab isi block ke blockPrefab. Ukuran bebas, lebarnya diukur otomatis dari bounds renderer saat runtime.\n" +
                "2. anchorOffset dibiarkan 0 kalau kamera boleh berhenti di ujung kanan block. Isi negatif kalau ingin lebih ke kiri.\n" +
                "3. Taruh EnemySpawnPoint di dalam prefab block, lalu drag prefab musuh ke situ. Posisinya diatur langsung di scene, bukan lewat angka.\n" +
                "4. Masukkan SO ini ke LevelSO, urut dari kiri ke kanan. Block ditata otomatis mulai x 0, tidak ada minX atau maxX yang perlu diisi.",
                MessageType.Info);

            DrawDefaultInspector();
        }
    }
}
