using SchoolTheTeach.Actor;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    public class EnemyContext
    {
        public EnemyBrain Brain;
        public Transform Self;
        public Transform Target;
        public EnemyDataSO Data;
        public CombatStats Stats;
        public HealthComponent Health;
        public ActorMotor2D Motor;
        public float LastAttackTime = -999f;
        public float HoldUntil = -999f;
    }
}
