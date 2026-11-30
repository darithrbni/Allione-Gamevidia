using UnityEngine;

namespace SchoolTheTeach.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public GameObject source;
        public Vector2 hitPoint;
        public Vector2 knockback;

        public DamageInfo(float amount, GameObject source, Vector2 hitPoint, Vector2 knockback)
        {
            this.amount = amount;
            this.source = source;
            this.hitPoint = hitPoint;
            this.knockback = knockback;
        }
    }
}
