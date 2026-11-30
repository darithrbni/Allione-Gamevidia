using System;
using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Actor
{
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 500f;
        [SerializeField] ActorMotor2D motor;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;

        float invulnerableUntil;

        void Awake() => Current = maxHealth;

        public void SetMax(float value)
        {
            maxHealth = value;
            Current = value;
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }

        public void Kill() => TakeDamage(new DamageInfo(Current + 1f, gameObject, transform.position, Vector2.zero));

        public void SetInvulnerable(float duration) =>
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || Time.time < invulnerableUntil) return;

            Current = Mathf.Max(0f, Current - info.amount);
            if (motor != null && info.knockback != Vector2.zero) motor.ApplyKnockback(info.knockback);

            Damaged?.Invoke(info);
            if (IsAlive) return;

            Died?.Invoke();
        }
    }
}
