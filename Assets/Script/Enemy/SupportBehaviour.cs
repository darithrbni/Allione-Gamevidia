using SchoolTheTeach.Actor;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class SupportBehaviour : EnemyBehaviour
    {
        [SerializeField] float scanInterval = 0.5f;

        float nextScan;
        float nextSupport;

        public bool HasAlly { get; private set; }

        // di atas Chase dan Wander: Osis tidak jalan kalau tidak ada yang bisa di-buff
        public override int Priority => 40;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            RefreshAlly(ctx);
            return HasAlly ? (Vector2?)null : Vector2.zero;
        }

        public override void Tick(EnemyContext ctx)
        {
            if (ctx.Data == null) return;

            RefreshAlly(ctx);

            if (!HasAlly || Time.time < nextSupport) return;

            var ally = NearestAlly(ctx);
            if (ally == null) return;

            ally.Heal(ctx.Data.healAmount);
            SoundManager.Play(SfxID.OsisSupport);

            var allyStats = ally.GetComponent<CombatStats>();
            if (allyStats != null) allyStats.AddDamageBuff(ctx.Data.buffDamage, ctx.Data.buffDuration);

            nextSupport = Time.time + ctx.Data.attackCooldown;
        }

        void RefreshAlly(EnemyContext ctx)
        {
            if (Time.time < nextScan) return;

            nextScan = Time.time + scanInterval;
            HasAlly = NearestAlly(ctx) != null;
        }

        HealthComponent NearestAlly(EnemyContext ctx)
        {
            HealthComponent best = null;
            float bestDistance = float.MaxValue;

            foreach (var other in FindObjectsOfType<EnemyBrain>())
            {
                if (other == ctx.Brain) continue;

                var otherHealth = other.GetComponent<HealthComponent>();
                if (otherHealth == null || !otherHealth.IsAlive) continue;

                float distance = Vector2.Distance(ctx.Self.position, other.transform.position);
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                best = otherHealth;
            }

            return best;
        }
    }
}
