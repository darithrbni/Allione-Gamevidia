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

        [Tooltip("Jeda sebelum object dihapus setelah animasi pecah dimainkan.")]
        [SerializeField] float collideDelay = 0.3f;

        static readonly int CollideId = Animator.StringToHash("Collide");

        Animator animator;
        bool? hasCollide;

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

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
        }

        // Dicek lewat daftar parameter, bukan HasState: HasState butuh Animator yang sudah ter-bind,
        // dan di frame pertama projectile masih belum ter-bind sehingga hasilnya false.
        bool HasCollide()
        {
            if (hasCollide == null)
            {
                hasCollide = false;
                if (animator != null)
                {
                    foreach (var parameter in animator.parameters)
                    {
                        if (parameter.type != AnimatorControllerParameterType.Trigger) continue;
                        if (parameter.name != "Collide") continue;

                        hasCollide = true;
                        break;
                    }
                }
            }

            return hasCollide.Value;
        }

        // Kena sesuatu: kapur pecah dulu, baru object-nya hilang.
        void Consume()
        {
            consumed = true;

            if (!HasCollide())
            {
                Destroy(gameObject);
                return;
            }

            animator.SetTrigger(CollideId);
            Destroy(gameObject, collideDelay);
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
                Consume();
                return;
            }
        }
    }
}
