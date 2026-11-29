using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    public class EnemySpawnPoint : MonoBehaviour
    {
        [SerializeField] GameObject enemyPrefab;

        public GameObject EnemyPrefab => enemyPrefab;

        public void SetPrefab(GameObject prefab) => enemyPrefab = prefab;

        void OnDrawGizmos()
        {
            Gizmos.color = enemyPrefab != null ? new Color(1f, 0.35f, 0.2f, 0.9f) : new Color(1f, 0.1f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.35f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.35f, transform.position + Vector3.up * 0.8f);
        }
    }
}
