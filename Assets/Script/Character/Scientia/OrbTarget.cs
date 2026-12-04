using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>Musuh yang dituju orb: collider untuk titik bidik, IDamageable untuk damage.</summary>
    public readonly struct OrbTarget
    {
        public OrbTarget(IDamageable damageable, Collider2D collider)
        {
            Damageable = damageable;
            Collider = collider;
        }

        public IDamageable Damageable { get; }
        public Collider2D Collider { get; }

        public bool IsValid => Collider != null && Collider.isActiveAndEnabled && Damageable.IsAlive;
        public Vector2 AimPoint => Collider.bounds.center;
    }
}
