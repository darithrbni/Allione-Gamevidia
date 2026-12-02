using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Test
{
    // Menjembatani Health (int) milik player ke kontrak IDamageable yang dipakai serangan musuh.
    [RequireComponent(typeof(Health))]
    public class HealthBridge : MonoBehaviour, IDamageable
    {
        [Tooltip("Kosongkan untuk mencari Health di object ini.")]
        [SerializeField] Health health;

        public bool IsAlive => health != null && !health.IsDead;

        void Awake()
        {
            if (health == null) health = GetComponent<Health>();
        }

        public void TakeDamage(DamageInfo info)
        {
            if (health == null) return;
            health.TakeDamage(Mathf.RoundToInt(info.amount));
        }
    }
}
