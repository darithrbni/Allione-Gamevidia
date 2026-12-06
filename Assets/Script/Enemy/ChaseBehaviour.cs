using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ChaseBehaviour : EnemyBehaviour
    {
        [SerializeField] float stopMargin = 0.9f;
        [SerializeField] float alignToleranceY = 0.45f;

        [Header("Variasi Pengejaran & Anti-Nempel")]
        [Tooltip("Variasi posisi incaran vertikal agar tiap Satpam mengepung dari jalur berbeda.")]
        [SerializeField] float verticalSpread = 0.9f;
        [Tooltip("Variasi jarak berhenti agar tidak berbaris di jarak yang persis sama.")]
        [SerializeField] float rangeJitter = 0.25f;
        [Tooltip("Jeda reaksi acak saat pertama kali mengejar pemain.")]
        [SerializeField] Vector2 reactionDelayRange = new Vector2(0.05f, 0.45f);

        [Header("Separation Antar-Musuh")]
        [SerializeField] float separationRadius = 1.2f;
        [SerializeField] float separationWeight = 1.15f;

        static readonly Collider2D[] neighborHits = new Collider2D[12];

        float personalOffsetY;
        float personalStopMultiplier = 1f;
        float personalSpeedScale = 1f;
        float chaseStartTime;
        bool wasAware;
        bool initialized;

        public override int Priority => 20;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            if (!ctx.Brain.Aware || ctx.Target == null || ctx.Data == null)
            {
                wasAware = false;
                return null;
            }

            if (!initialized)
            {
                initialized = true;
                int hash = Mathf.Abs(ctx.Self.GetInstanceID());
                float normalizedHash = (hash % 100) / 99f; // 0..1 deterministik per musuh
                personalOffsetY = Mathf.Lerp(-verticalSpread, verticalSpread, normalizedHash);
                personalStopMultiplier = 1f + Random.Range(-rangeJitter, rangeJitter);
                personalSpeedScale = Random.Range(0.88f, 1.12f);
            }

            if (!wasAware)
            {
                wasAware = true;
                chaseStartTime = Time.time + Random.Range(reactionDelayRange.x, reactionDelayRange.y);
            }

            if (Time.time < chaseStartTime)
            {
                return Vector2.zero;
            }

            Vector2 targetPos = (Vector2)ctx.Target.position + new Vector2(0f, personalOffsetY);
            Vector2 toFlankTarget = targetPos - (Vector2)ctx.Self.position;
            Vector2 toActualPlayer = (Vector2)ctx.Target.position - (Vector2)ctx.Self.position;

            float effectiveStopDist = ctx.Data.attackRange * stopMargin * personalStopMultiplier;
            Vector2 chaseMove;

            if (toActualPlayer.magnitude <= effectiveStopDist)
            {
                if (Mathf.Abs(toActualPlayer.y) > alignToleranceY)
                    chaseMove = new Vector2(0f, Mathf.Sign(toActualPlayer.y));
                else
                    chaseMove = Vector2.zero;
            }
            else
            {
                chaseMove = toFlankTarget.normalized * personalSpeedScale;
            }

            Vector2 separation = ComputeSeparation(ctx.Self);
            Vector2 combined = chaseMove + separation * separationWeight;

            if (combined.magnitude < 0.12f)
                return Vector2.zero;

            return Vector2.ClampMagnitude(combined, 1f);
        }

        Vector2 ComputeSeparation(Transform self)
        {
            if (separationRadius <= 0.01f) return Vector2.zero;

            Vector2 selfPos = self.position;
            int count = Physics2D.OverlapCircleNonAlloc(selfPos, separationRadius, neighborHits);
            Vector2 push = Vector2.zero;

            for (int i = 0; i < count; i++)
            {
                Collider2D hit = neighborHits[i];
                if (hit == null) continue;

                var otherBrain = hit.GetComponentInParent<EnemyBrain>();
                if (otherBrain == null || otherBrain.transform == self) continue;
                if (otherBrain.Health != null && !otherBrain.Health.IsAlive) continue;

                Vector2 diff = selfPos - (Vector2)otherBrain.transform.position;
                float dist = diff.magnitude;

                if (dist < 0.001f)
                {
                    float angle = (self.GetInstanceID() & 7) * 45f * Mathf.Deg2Rad;
                    push += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
                else if (dist < separationRadius)
                {
                    float strength = 1f - (dist / separationRadius);
                    push += (diff / dist) * strength;
                }
            }

            return Vector2.ClampMagnitude(push, 1f);
        }
    }
}