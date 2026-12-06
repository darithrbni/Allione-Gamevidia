using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ChalkThrowBehaviour : EnemyBehaviour
    {
        // ditulis "Combat." karena tanpa itu nama Projectile tertimpa class Projectile milik player di global namespace
        [SerializeField] Combat.Projectile chalkPrefab;
        [SerializeField] float spawnOffset = 0.4f;
        [Tooltip("Lama musuh diam setelah melempar. Ganti ke durasi animasi kalau animasinya sudah ada.")]
        [SerializeField] float holdDuration = 0.4f;

        [Tooltip("Ancang-ancang sebelum kapur lepas. Selama ini musuh diam, jadi player punya waktu menghindar.")]
        [SerializeField] float windup = 0.35f;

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
        }

        void Throw(EnemyContext ctx)
        {
            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;

            // GDD: separuh lemparan lurus ke arah sisi player, separuh dibidikkan langsung.
            // Yang lurus bisa dihindari dengan pindah naik/turun, yang dibidik harus di-dash.
            Vector2 straight = new Vector2(Mathf.Sign(toTarget.x), 0f);
            Vector2 dir = Random.value < 0.5f ? straight : toTarget.normalized;

            var shot = Instantiate(chalkPrefab, selfPos + dir * spawnOffset, Quaternion.identity);
            shot.Launch(dir, ctx.Brain.gameObject, ctx.Stats != null ? ctx.Stats.Damage : ctx.Data.damage);

            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}
