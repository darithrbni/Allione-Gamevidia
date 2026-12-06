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

        [Tooltip("Ancang-ancang sebelum damage keluar. Selama ini musuh diam, jadi player punya waktu menghindar.")]
        [SerializeField] float windup = 0.36f;

        [Header("VFX")]
        [SerializeField] GameObject telegraphGlowPrefab;
        [SerializeField] Vector2 glowOffset = new Vector2(0.45f, 1.35f);

        float nextAttack;
        float strikeAt;
        bool windingUp;

        public override void Tick(EnemyContext ctx)
        {
            if (windingUp)
            {
                if (Time.time < strikeAt) return;

                windingUp = false;
                Strike(ctx);
                return;
            }

            if (!ctx.Brain.Aware || ctx.Data == null || ctx.Target == null) return;
            if (Time.time < nextAttack) return;
            if (suppressedBy != null && suppressedBy.HasAlly) return;

            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;
            if (toTarget.magnitude > ctx.Data.attackRange) return;

            nextAttack = Time.time + ctx.Data.attackCooldown;

            if (windup <= 0f)
            {
                Strike(ctx);
                return;
            }

            // ancang-ancang: diam di tempat dulu, damage baru keluar setelah windup habis
            windingUp = true;
            strikeAt = Time.time + windup;
            ctx.HoldUntil = strikeAt;
            SpawnGlow(ctx, toTarget.x);
        }

        void SpawnGlow(EnemyContext ctx, float dirX)
        {
            if (telegraphGlowPrefab == null) return;
            float sign = dirX < 0f ? -1f : 1f;
            var glow = Instantiate(telegraphGlowPrefab, ctx.Self);
            glow.transform.localPosition = new Vector3(sign * glowOffset.x, glowOffset.y, 0f);
            glow.transform.localRotation = Quaternion.identity;
        }

        void Strike(EnemyContext ctx)
        {
            SoundManager.Play(SfxID.EnemyBatonSwing);

            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;
            Vector2 facing = toTarget.normalized;

            foreach (var hit in Physics2D.OverlapCircleAll(selfPos, radius))
            {
                if (hit.GetComponentInParent<EnemyBrain>() != null) continue;

                // pakai IDamageable supaya player (Health) dan musuh (HealthComponent) sama-sama kena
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

            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}
