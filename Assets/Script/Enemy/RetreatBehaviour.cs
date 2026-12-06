using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class RetreatBehaviour : EnemyBehaviour
    {
        [Tooltip("Lama waktu Satpam mundur setelah menyerang (detik).")]
        [SerializeField] float duration = 1.8f;

        [Tooltip("Jarak aman minimal dari player sebelum Satpam berhenti mundur.")]
        [SerializeField] float desiredRetreatDistance = 4.5f;

        [Tooltip("Pengali kecepatan saat mundur (1.0 = normal, 1.35 = lebih sigap menjauh).")]
        [SerializeField] float retreatSpeedMultiplier = 1.3f;

        [Header("Anti-Tumpuk Saat Mundur")]
        [SerializeField] float separationRadius = 1.15f;
        [SerializeField] float separationWeight = 1.0f;

        static readonly Collider2D[] neighborHits = new Collider2D[12];

        public override int Priority => 30;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            if (ctx.Target == null) return null;

            float elapsedSinceAttack = Time.time - ctx.LastAttackTime;
            if (ctx.LastAttackTime <= 0f || elapsedSinceAttack > duration)
                return null;

            Vector2 awayFromPlayer = (Vector2)ctx.Self.position - (Vector2)ctx.Target.position;
            float currentDist = awayFromPlayer.magnitude;

            // Jika sudah mencapai jarak mundur yang cukup jauh, diam/jaga jarak sampai durasi habis
            if (currentDist >= desiredRetreatDistance)
                return Vector2.zero;

            Vector2 retreatDir = currentDist > 0.001f
                ? (awayFromPlayer / currentDist) * retreatSpeedMultiplier
                : Vector2.right * retreatSpeedMultiplier;

            Vector2 separation = ComputeSeparation(ctx.Self);
            Vector2 combined = retreatDir + separation * separationWeight;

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