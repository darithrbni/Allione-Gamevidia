using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class RetreatBehaviour : EnemyBehaviour
    {
        [SerializeField] float duration = 0.8f;

        public override int Priority => 30;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            if (ctx.Target == null) return null;
            if (Time.time - ctx.LastAttackTime > duration) return null;

            return ((Vector2)ctx.Self.position - (Vector2)ctx.Target.position).normalized;
        }
    }
}
