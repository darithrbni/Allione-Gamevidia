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

        float nextAttack;

        public override void Tick(EnemyContext ctx)
        {
            if (!ctx.Brain.Aware || ctx.Data == null || ctx.Target == null || chalkPrefab == null) return;
            if (Time.time < nextAttack) return;

            Vector2 selfPos = ctx.Self.position;
            Vector2 toTarget = (Vector2)ctx.Target.position - selfPos;
            if (toTarget.magnitude > ctx.Data.attackRange) return;

            // GDD: separuh lemparan ke kiri, separuh ke arah player
            Vector2 dir = Random.value < 0.5f ? Vector2.left : toTarget.normalized;

            var shot = Instantiate(chalkPrefab, selfPos + dir * spawnOffset, Quaternion.identity);
            shot.Launch(dir, ctx.Brain.gameObject, ctx.Stats != null ? ctx.Stats.Damage : ctx.Data.damage);

            nextAttack = Time.time + ctx.Data.attackCooldown;
            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}
