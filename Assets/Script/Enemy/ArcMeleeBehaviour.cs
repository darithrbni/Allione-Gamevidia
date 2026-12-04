using SchoolTheTeach.Actor;
using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ArcMeleeBehaviour : EnemyBehaviour
    {
        [SerializeField] float radius = 1.3f;
        [SerializeField] float halfAngle = 45f;
        [Tooltip("Kalau diisi, serangan dilewati selama behaviour itu masih punya target support.")]
        [SerializeField] SupportBehaviour suppressedBy;
        [Tooltip("Lama musuh diam setelah memukul. Ganti ke durasi animasi kalau animasinya sudah ada.")]
        [SerializeField] float holdDuration = 0.5f;

        float nextAttack;

        public override void Tick(EnemyContext ctx)
        {
            if (!ctx.Brain.Aware || ctx.Data == null || ctx.Target == null) return;
            if (Time.time < nextAttack) return;
            if (suppressedBy != null && suppressedBy.HasAlly) return;

            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;
            if (toTarget.magnitude > ctx.Data.attackRange) return;

            Vector2 facing = toTarget.normalized;

            foreach (var hit in Physics2D.OverlapCircleAll(selfPos, radius))
            {
                if (hit.GetComponentInParent<EnemyBrain>() != null) continue;

                // pakai IDamageable supaya player yang memakai Health lewat HealthBridge ikut kena
                var targetHealth = hit.GetComponentInParent<IDamageable>();
                if (targetHealth == null || targetHealth == (IDamageable)ctx.Health || !targetHealth.IsAlive) continue;

                Vector2 toHit = (Vector2)hit.transform.position - selfPos;

                // area 1/4 lingkaran, 45 derajat ke kiri dan kanan dari arah hadap
                if (Vector2.Angle(facing, toHit) > halfAngle) continue;

                targetHealth.TakeDamage(new DamageInfo(
                    ctx.Stats != null ? ctx.Stats.Damage : ctx.Data.damage,
                    ctx.Brain.gameObject,
                    hit.transform.position,
                    toHit.normalized * 3f));
            }

            nextAttack = Time.time + ctx.Data.attackCooldown;
            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}
