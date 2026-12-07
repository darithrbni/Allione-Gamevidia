using SchoolTheTeach.Actor;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class SupportBehaviour : EnemyBehaviour
    {
        [SerializeField] float scanInterval = 0.5f;
        [SerializeField, Min(0.1f)] float holdDuration = 0.70f;

        [Header("VFX")]
        [SerializeField] GameObject buffGlowPrefab;
        [SerializeField] Vector2 glowOffset = new Vector2(0f, 1.25f);
        [SerializeField] Color buffTint = new Color(0.35f, 1.00f, 0.55f, 1f);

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

            if (!ctx.Brain.Aware || !HasAlly || Time.time < nextSupport) return;

            var ally = NearestAlly(ctx);
            if (ally == null) return;

            ally.Heal(ctx.Data.healAmount);
            SoundManager.Play(SfxID.OsisSupport);

            var allyStats = ally.GetComponent<CombatStats>();
            if (allyStats != null) allyStats.AddDamageBuff(ctx.Data.buffDamage, ctx.Data.buffDuration);

            ctx.HoldUntil = Time.time + holdDuration;
            SpawnBuffGlow(ctx.Self);
            SpawnBuffGlow(ally.transform);

            var casterFlash = ctx.Brain.GetComponent<HitFlash2D>();
            if (casterFlash != null) casterFlash.TriggerFlash(buffTint, 0.22f);

            var allyFlash = ally.GetComponent<HitFlash2D>();
            if (allyFlash != null) allyFlash.TriggerFlash(buffTint, 0.28f);

            nextSupport = Time.time + ctx.Data.attackCooldown;
        }

        void SpawnBuffGlow(Transform target)
        {
            if (buffGlowPrefab == null || target == null) return;

            var glow = Instantiate(buffGlowPrefab, target);
            glow.transform.localPosition = new Vector3(glowOffset.x, glowOffset.y, 0f);
            glow.transform.localRotation = Quaternion.identity;

            foreach (var sr in glow.GetComponentsInChildren<SpriteRenderer>(true))
                sr.color = new Color(1.0f, 0.95f, 0.65f, 1f);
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
            int bestTier = int.MaxValue;
            float bestDistance = float.MaxValue;

            foreach (var other in FindObjectsOfType<EnemyBrain>())
            {
                if (other == ctx.Brain) continue;

                var otherHealth = other.GetComponent<HealthComponent>();
                if (otherHealth == null || !otherHealth.IsAlive) continue;

                bool isOsis = other.GetComponent<SupportBehaviour>() != null;
                bool isInjured = otherHealth.Current < otherHealth.Max;
                int tier = !isOsis && isInjured ? 0 : (!isOsis ? 1 : 2);
                float distance = Vector2.Distance(ctx.Self.position, other.transform.position);
                if (tier > bestTier || (tier == bestTier && distance >= bestDistance)) continue;

                bestTier = tier;
                bestDistance = distance;
                best = otherHealth;
            }

            return best;
        }
    }
}
