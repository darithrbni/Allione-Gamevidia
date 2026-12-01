using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class ChaseBehaviour : EnemyBehaviour
    {
        [SerializeField] float stopMargin = 0.9f;

        public override int Priority => 20;

        public override Vector2? DesiredMove(EnemyContext ctx)
        {
            if (!ctx.Brain.Aware || ctx.Target == null || ctx.Data == null) return null;

            Vector2 toTarget = (Vector2)ctx.Target.position - (Vector2)ctx.Self.position;
            if (toTarget.magnitude <= ctx.Data.attackRange * stopMargin) return Vector2.zero;

            return toTarget.normalized;
        }
    }
}
