using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    public class EnemySpawnPoint : MonoBehaviour
    {
        [SerializeField] GameObject enemyPrefab;
        [Tooltip("Area roaming musuh di sekitar titik ini. Digambar sebagai kotak kuning, bisa diatur sebelum musuh dipasang.")]
        [SerializeField] Vector2 roamSize = new Vector2(4f, 2.4f);

        [Tooltip("Musuh di titik ini tidak pernah keluar dari kotak roaming, walaupun melihat player. Dipakai kalau satu tipe musuh harus diam di satu block saja.")]
        [SerializeField] bool holdRoamArea;

        public GameObject EnemyPrefab => enemyPrefab;
        public Vector2 RoamSize => roamSize;
        public bool HoldRoamArea => holdRoamArea;

        public void SetPrefab(GameObject prefab) => enemyPrefab = prefab;

        void OnDrawGizmos()
        {
            var area = new Vector3(roamSize.x, roamSize.y, 0f);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(transform.position, area);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.12f);
            Gizmos.DrawCube(transform.position, area);

            Gizmos.color = enemyPrefab != null ? new Color(1f, 0.35f, 0.2f, 1f) : new Color(1f, 0.1f, 0.1f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.35f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.35f, transform.position + Vector3.up * 0.8f);
        }
    }
}
