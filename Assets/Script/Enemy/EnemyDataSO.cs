using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    [CreateAssetMenu(menuName = "School the Teach/Enemy")]
    public class EnemyDataSO : ScriptableObject
    {
        public string displayName = "Enemy";

        [Header("Stats")]
        public float maxHealth = 400f;
        public float moveSpeed = 2f;
        public int damage = 100;

        [Header("Serangan")]
        public float attackCooldown = 2f;
        public float attackRange = 1.4f;

        [Tooltip("Kalau aktif, musuh tidak pernah keluar dari kotak roaming walau sudah melihat player. Dipakai Guru dan Osis.")]
        public bool holdRoamArea = false;

        [Header("Support (Osis)")]
        public float healAmount = 100f;
        public int buffDamage = 50;
        public float buffDuration = 6f;
    }
}
