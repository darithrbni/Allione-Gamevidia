using UnityEngine;

/// <summary>
/// Benda yang dilempar/ditembakkan, mis. pesawat kertas.
/// Terbang lurus, memberi damage ke object ber-Health pertama yang disentuhnya, lalu hilang.
/// Jika tidak mengenai apa pun, projectile hilang setelah menempuh jarak maksimum.
/// Gambar sprite sebaiknya menghadap ke KANAN; projectile akan diputar mengikuti arah terbang.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class Projectile : MonoBehaviour
{
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;

    private Vector2 startPosition;
    private float maxDistance;
    private int damage;
    private Health thrower;
    private bool hasHit;

    // ------------------------------------------------------------------
    // API publik
    // ------------------------------------------------------------------

    /// <summary>Luncurkan projectile. Dipanggil oleh ProjectileAttack tepat setelah projectile dibuat.</summary>
    public void Launch(Vector2 direction, float speed, float maxDistance, int damage, Health thrower)
    {
        this.maxDistance = maxDistance;
        this.damage = damage;
        this.thrower = thrower;

        startPosition = transform.position;
        body.velocity = direction.normalized * speed;
        FaceDirection(direction);
    }

    // ------------------------------------------------------------------
    // Unity callbacks
    // ------------------------------------------------------------------

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Trigger: projectile menembus benda lain dan hanya mendeteksi sentuhan.
        GetComponent<CircleCollider2D>().isTrigger = true;

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        float travelledDistance = Vector2.Distance(startPosition, body.position);
        if (travelledDistance >= maxDistance)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Cegah damage ganda jika projectile menyentuh beberapa collider sekaligus.
        if (hasHit)
            return;

        Health target = other.GetComponentInParent<Health>();

        // sedang immune (dash): proyektil menembus player, tidak hancur dan tidak memberi damage
        if (target != null && target.IsInvulnerable)
            return;

        if (CanDamage(target))
        {
            hasHit = true;
            target.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // Musuh memakai HealthComponent, bukan Health, jadi damage diteruskan lewat IDamageable.
        var damageable = other.GetComponentInParent<SchoolTheTeach.Combat.IDamageable>();
        if (damageable == null || !damageable.IsAlive)
            return;

        if (thrower != null && damageable is Component hit && hit.transform.root == thrower.transform.root)
            return;

        hasHit = true;
        damageable.TakeDamage(new SchoolTheTeach.Combat.DamageInfo(
            damage, thrower != null ? thrower.gameObject : null, transform.position, Vector2.zero));
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------
    // Logika internal
    // ------------------------------------------------------------------

    // Hanya object ber-Health yang masih hidup, dan bukan si pelempar sendiri.
    private bool CanDamage(Health target) => target != null && target != thrower && !target.IsDead;

    private void FaceDirection(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Saat terbang ke kiri, sprite dibalik vertikal agar tidak tampak terbalik (upside-down).
        if (spriteRenderer != null)
            spriteRenderer.flipY = direction.x < 0f;
    }
}
