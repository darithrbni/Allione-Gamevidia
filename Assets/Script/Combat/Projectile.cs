using SchoolTheTeach.Enemy;
using UnityEngine;

namespace SchoolTheTeach.Combat
{
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float speed = 9f;
        [SerializeField] float lifetime = 2.5f;
        [SerializeField] float hitRadius = 0.2f;
        [SerializeField] float depthTolerance = 0.6f;

        Vector2 direction;
        GameObject owner;
        float damage;
        float dieAt;
        bool consumed;

        public void Launch(Vector2 dir, GameObject source, float amount)
        {
            direction = dir.normalized;
            owner = source;
            damage = amount;
            dieAt = Time.time + lifetime;
            transform.right = direction;
        }

        void Update()
        {
            if (consumed) return;
            if (Time.time >= dieAt) { Destroy(gameObject); return; }

            transform.position += (Vector3)(direction * speed * Time.deltaTime);

            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, hitRadius))
            {
                if (hit.gameObject == owner) continue;
                if (Mathf.Abs(hit.transform.position.y - transform.position.y) > depthTolerance) continue;

                // shortcut: musuh dikenali dari EnemyBrain, ganti ke layer kalau jumlah musuh makin banyak
                if (hit.GetComponentInParent<EnemyBrain>() != null) continue;

                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null) continue;

                // sedang dash atau immune: proyektil lewat, tidak hancur dan tidak memberi damage
                if (target is Health immune && immune.IsInvulnerable) continue;

                target.TakeDamage(new DamageInfo(damage, owner, transform.position, direction * 2f));
                consumed = true;
                Destroy(gameObject);
                return;
            }
        }
    }
}
