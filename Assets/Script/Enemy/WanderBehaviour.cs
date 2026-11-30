using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class WanderBehaviour : EnemyBehaviour
    {
        [SerializeField] float interval = 1.2f;
        [Range(0f, 1f)] [SerializeField] float verticalBias = 0.7f;
        [SerializeField] float edgeMargin = 0.6f;

        Vector2 direction = Vector2.down;
        float nextPick;

        public override int Priority => 10;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            var brain = ctx.Brain;
            Vector2 p = ctx.Self.position;

            // belum terlihat: tetap di kotak roaming
            if (!brain.Aware)
            {
                bool outside = p.x < brain.RoamMinX || p.x > brain.RoamMaxX ||
                               p.y < brain.RoamMinY || p.y > brain.RoamMaxY;

                if (outside)
                {
                    var center = new Vector2((brain.RoamMinX + brain.RoamMaxX) * 0.5f,
                                             (brain.RoamMinY + brain.RoamMaxY) * 0.5f);
                    Vector2 back = center - p;
                    return back.sqrMagnitude > 0.01f ? back.normalized : Vector2.zero;
                }

                return Wander(brain.RoamMinX, brain.RoamMaxX, brain.RoamMinY, brain.RoamMaxY, p);
            }

            // sudah terlihat: bebas di dalam block, tetap condong vertikal
            return Wander(brain.BlockMinX, brain.BlockMaxX, brain.BlockMinY, brain.BlockMaxY, p);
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
            // GDD: gerakan vertikal lebih banyak dan lebih sering daripada horizontal
            direction = Random.value < verticalBias
                ? new Vector2(0f, Random.value < 0.5f ? -1f : 1f)
                : new Vector2(Random.value < 0.5f ? -1f : 1f, 0f);

            nextPick = Time.time + interval;
        }
    }
}
