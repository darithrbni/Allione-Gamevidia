using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        public virtual int Priority => 0;

        public virtual Vector2? DesiredMove(EnemyContext ctx) => null;

        public virtual void Tick(EnemyContext ctx) { }
    }
}
