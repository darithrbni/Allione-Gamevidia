using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ChalkThrowBehaviour : EnemyBehaviour
    {
        [SerializeField] Combat.Projectile chalkPrefab;
        [SerializeField] float spawnOffset = 0.4f;
        [Tooltip("Lama musuh diam setelah melempar, selaras dengan akhir clip Guru_ThrowChalk.")]
        [SerializeField] float holdDuration = 0.25f;

        [Tooltip("Ancang-ancang sebelum kapur lepas.")]
        [SerializeField] float windup = 0.65f;

        [Header("Pengaturan Tempo Serangan")]
        [Tooltip("Pengali cooldown dasar dari EnemyDataSO (misal 2.5 = 2.5x lebih lambat).")]
        [SerializeField] float cooldownMultiplier = 2.6f;
        [Tooltip("Tambahan jeda ekstra (detik) setelah setiap lemparan.")]
        [SerializeField] float extraCooldownDelay = 1.5f;
        [Tooltip("Jeda acak saat pertama kali melihat player agar guru tidak lempar serentak.")]
        [SerializeField] Vector2 initialAggroDelayRange = new Vector2(0.8f, 2.2f);
        [Tooltip("Jeda minimal antar lemparan guru yang berbeda.")]
        [SerializeField] float globalStaggerInterval = 1.2f;

        [Header("VFX")]
        [SerializeField] GameObject telegraphGlowPrefab;
        [SerializeField] Vector2 glowOffset = new Vector2(0.42f, 1.65f);

        static float nextGlobalWindupAllowedTime;

        float nextAttack;
        float throwAt;
        bool windingUp;
        bool wasAware;

        public override void Tick(EnemyContext ctx)
        {
            if (windingUp)
            {
                if (Time.time < throwAt) return;

                windingUp = false;
                Throw(ctx);
                return;
            }

            if (ctx.Brain == null || !ctx.Brain.Aware)
            {
                wasAware = false;
                return;
            }

            if (!wasAware)
            {
                wasAware = true;
                nextAttack = Mathf.Max(nextAttack, Time.time + Random.Range(initialAggroDelayRange.x, initialAggroDelayRange.y));
            }

            if (ctx.Data == null || ctx.Target == null || chalkPrefab == null) return;
            if (Time.time < nextAttack || Time.time < nextGlobalWindupAllowedTime) return;

            Vector2 toTarget = (Vector2)ctx.Target.position - (Vector2)ctx.Self.position;
            if (toTarget.magnitude > ctx.Data.attackRange) return;

            float baseCd = Mathf.Max(0.5f, ctx.Data.attackCooldown);
            float finalCooldown = (baseCd * cooldownMultiplier) + extraCooldownDelay;

            nextGlobalWindupAllowedTime = Time.time + globalStaggerInterval;
            nextAttack = Time.time + finalCooldown * Random.Range(0.9f, 1.25f);

            if (windup <= 0f)
            {
                Throw(ctx);
                return;
            }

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

            float signX = toTarget.x < 0f ? -1f : 1f;
            Vector2 straight = new Vector2(signX, 0f);
            Vector2 aimed = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : straight;
            Vector2 dir = Random.value < 0.5f ? straight : aimed;

            SoundManager.Play(SfxID.PaperThrow);
            var shot = Instantiate(chalkPrefab, selfPos + dir * spawnOffset, Quaternion.identity);
            shot.Launch(dir, ctx.Brain.gameObject, ctx.Stats != null ? ctx.Stats.Damage : ctx.Data.damage);

            ctx.LastAttackTime = Time.time;
            ctx.HoldUntil = Time.time + holdDuration;
        }
    }
}