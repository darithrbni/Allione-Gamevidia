using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class WanderBehaviour : EnemyBehaviour
    {
        [SerializeField] float interval = 1.4f;
        [Range(0f, 1f)] [SerializeField] float verticalBias = 0.55f;
        [Range(0f, 0.5f)] [SerializeField] float idleChance = 0.25f;
        [SerializeField] float edgeMargin = 0.45f;

        [Header("Pembatasan Area")]
        [SerializeField] bool lockToRoamArea = true;

        [Header("Anti-Tumpuk Antar-Musuh")]
        [SerializeField] float separationRadius = 1.15f;
        [SerializeField] float separationWeight = 0.85f;
        [Tooltip("Gerak di bawah nilai ini dianggap diam agar animasi walk tidak jitter.")]
        [SerializeField] float moveDeadzone = 0.18f;

        static readonly Collider2D[] neighborHits = new Collider2D[12];

        Vector2 direction = Vector2.zero;
        float nextPick;
        bool initialized;

        public override int Priority => 10;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            if (!initialized)
            {
                initialized = true;
                Pick();
                nextPick = Time.time + Random.Range(0.2f, interval);
            }

            var brain = ctx.Brain;
            Vector2 p = ctx.Self.position;

            bool useRoamBox = lockToRoamArea || !brain.Aware;
            float minX = useRoamBox ? brain.RoamMinX : brain.BlockMinX;
            float maxX = useRoamBox ? brain.RoamMaxX : brain.BlockMaxX;
            float minY = useRoamBox ? brain.RoamMinY : brain.BlockMinY;
            float maxY = useRoamBox ? brain.RoamMaxY : brain.BlockMaxY;

            Vector2 move;
            bool outside = p.x < minX || p.x > maxX || p.y < minY || p.y > maxY;
            if (outside)
            {
                var center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
                Vector2 back = center - p;
                move = back.sqrMagnitude > 0.01f ? back.normalized : Vector2.zero;
            }
            else
            {
                move = Wander(minX, maxX, minY, maxY, p);
            }

            Vector2 separation = ComputeSeparation(ctx.Self);
            Vector2 combined = move + separation * separationWeight;

            // Jangan paksa .normalized pada dorongan mikro agar tidak memicu animasi jalan berlebihan
            if (combined.magnitude < moveDeadzone)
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

        Vector2 Wander(float minX, float maxX, float minY, float maxY, Vector2 p)
        {
            if (Time.time >= nextPick) Pick();

            if ((p.x <= minX + edgeMargin && direction.x < 0f) || (p.x >= maxX - edgeMargin && direction.x > 0f))
                direction.x = -direction.x;

            if ((p.y <= minY + edgeMargin && direction.y < 0f) || (p.y >= maxY - edgeMargin && direction.y > 0f))
                direction.y = -direction.y;

            return direction;
        }

        void Pick()
        {
            if (Random.value < idleChance)
            {
                direction = Vector2.zero;
                nextPick = Time.time + Random.Range(0.5f, 1.1f);
                return;
            }

            float dirX = Random.Range(-1f, 1f);
            float dirY = Random.Range(-1f, 1f);

            if (Random.value < verticalBias)
                dirX *= 0.55f;

            Vector2 raw = new Vector2(dirX, dirY);
            direction = raw.sqrMagnitude > 0.05f ? raw.normalized : Vector2.right;

            nextPick = Time.time + interval * Random.Range(0.75f, 1.35f);
        }
    }
}