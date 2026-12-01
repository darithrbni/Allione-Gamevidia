using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    [CreateAssetMenu(menuName = "School the Teach/Block")]
    public class BlockSO : ScriptableObject
    {
        [Header("Identitas")]
        [Tooltip("Nama block, hanya untuk dibaca di Inspector.")]
        public string id = "Block";

        [Header("Isi block")]
        [Tooltip("Prefab isi block: ground, tilemap, props. Ukuran bebas, lebarnya diukur otomatis saat runtime.")]
        public GameObject blockPrefab;

        [Header("Kamera")]
        [Tooltip("Geser titik kamera saat lock. 0 berarti kamera berhenti di ujung kanan block, angka negatif menggeser ke kiri.")]
        public float anchorOffset;

    }
}
