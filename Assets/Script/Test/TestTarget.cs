using UnityEngine;

namespace SchoolTheTeach.Test
{
    public class TestTarget : MonoBehaviour
    {
        [SerializeField] float maxHealth = 500f;

        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;

        void Awake() => Current = maxHealth;

        public void TakeDamage(float amount)
        {
            if (!IsAlive) return;
            Current = Mathf.Max(0f, Current - amount);
        }

        public void SetMaxHealth(float value) => maxHealth = value;

        public void Kill() => TakeDamage(float.MaxValue);
    }
}
