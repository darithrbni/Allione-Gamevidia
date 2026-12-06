using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ChalkThrowBehaviour : EnemyBehaviour
    {
        // ditulis "Combat." karena tanpa itu nama Projectile tertimpa class Projectile milik player di global namespace
        [SerializeField] Combat.Projectile chalkPrefab;
        [SerializeField] float spawnOffset = 0.4f;
        [Tooltip("Lama musuh diam setelah melempar, selaras dengan akhir clip Guru_ThrowChalk.")]
        [SerializeField] float holdDuration = 0.14f;

        [Tooltip("Ancang-ancang sebelum kapur lepas (0.80s / 1.6x = 0.50s di frame pelemparan).")]
        [SerializeField] float windup = 0.50f;

        [Header("VFX")]
        [SerializeField] GameObject telegraphGlowPrefab;
        [SerializeField] Vector2 glowOffset = new Vector2(0.42f, 1.65f);

        float nextAttack;
        float throwAt;
        bool windingUp;

        public override void Tick(EnemyContext ctx)
        {
            if (windingUp)
            {
                if (Time.time < throwAt) return;

                windingUp = false;
                Throw(ctx);
                return;
            }

            if (!ctx.Brain.Aware || ctx.Data == null || ctx.Target == null || chalkPrefab == null) return;
            if (Time.time < nextAttack) return;

            Vector2 toTarget = (Vector2)ctx.Target.position - (Vector2)ctx.Self.position;
            if (toTarget.magnitude > ctx.Data.attackRange) return;

            nextAttack = Time.time + ctx.Data.attackCooldown;

            if (windup <= 0f)
            {
                Throw(ctx);
                return;
            }

            // ancang-ancang: musuh diam dulu, kapur baru lepas setelah windup habis
            windingUp = true;
            throwAt = Time.time + windup;
            ctx.HoldUntil = throwAt;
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

        void Throw(EnemyContext ctx)
        {
            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;

            // GDD: separuh lemparan lurus ke arah sisi player, separuh dibidikkan langsung.
            // Yang lurus bisa dihindari dengan pindah naik/turun, yang dibidik harus di-dash.
            float signX = toTarget.x < 0f ? -1f : 1f;
            Vector2 straight = new Vector2(signX, 0f);
            Vector2 aimed = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : straight;
            Vector2 dir = Random.value < 0.5f ? straight : aimed;

            var shot = Instantiate(chalkPrefab, selfPos + dir * spawnOffset, Quaternion.identity);
            shot.Launch(dir, ctx.Brain.gameObject, ctx.Stats != null ? ctx.Stats.Damage : ctx.Data.damage);

            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}
