using UnityEngine;

/// <summary>
/// Benda yang dilempar/ditembakkan, mis. pesawat kertas.
/// Terbang lurus tanpa batas jarak, memberi damage ke object ber-Health pertama yang disentuhnya, lalu hilang.
/// Kalau tidak mengenai apa pun, projectile hilang setelah lifetime habis.
/// Gambar sprite sebaiknya menghadap ke KANAN; projectile akan diputar mengikuti arah terbang.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class Projectile : MonoBehaviour
{
    [Tooltip("Umur projectile kalau tidak mengenai apa pun (detik).")]
    [SerializeField, Min(0.1f)] private float lifetime = 3f;

    [Header("Visual VFX (opsional)")]
    [SerializeField] private Transform flightPivot;
    [SerializeField] private Transform visualTransform;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private Animator visualAnimator;
    [SerializeField, Min(0f)] private float visualPivotOffsetX = 0.47f;
    [SerializeField, Min(0f)] private float visualPivotOffsetY = 1.55f;
    [SerializeField, Min(0.05f)] private float crashDuration = 0.48f;

    private static readonly int CrashId = Animator.StringToHash("Crash");

    private Rigidbody2D body;
    private CircleCollider2D hitCollider;
    private SpriteRenderer spriteRenderer;

    private float dieAt;
    private int damage;
    private Health thrower;
    private bool hasHit;

    // ------------------------------------------------------------------
    // API publik
    // ------------------------------------------------------------------

    /// <summary>Luncurkan projectile. Dipanggil oleh ProjectileAttack tepat setelah projectile dibuat.</summary>
    public void Launch(Vector2 direction, float speed, int damage, Health thrower)
    {
        this.damage = damage;
        this.thrower = thrower;

        dieAt = Time.time + lifetime;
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
        hitCollider = GetComponent<CircleCollider2D>();
        hitCollider.isTrigger = true;

        spriteRenderer = visualRenderer != null ? visualRenderer : GetComponentInChildren<SpriteRenderer>();
        if (visualAnimator == null)
            visualAnimator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (!hasHit && Time.time >= dieAt)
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
            TriggerCrash(() => target.TakeDamage(damage));
            return;
        }

        // Musuh memakai HealthComponent, bukan Health, jadi damage diteruskan lewat IDamageable.
        var damageable = other.GetComponentInParent<SchoolTheTeach.Combat.IDamageable>();
        if (damageable == null || !damageable.IsAlive)
            return;

        if (thrower != null && damageable is Component hit && hit.transform.root == thrower.transform.root)
            return;

        TriggerCrash(() => damageable.TakeDamage(new SchoolTheTeach.Combat.DamageInfo(
            damage, thrower != null ? thrower.gameObject : null, transform.position, Vector2.zero)));
    }

    private void TriggerCrash(System.Action applyDamage)
    {
        hasHit = true;
        body.velocity = Vector2.zero;
        if (hitCollider != null) hitCollider.enabled = false;
        applyDamage?.Invoke();

        if (visualAnimator != null && visualAnimator.runtimeAnimatorController != null)
        {
            visualAnimator.SetTrigger(CrashId);
            Destroy(gameObject, crashDuration);
            return;
        }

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
        if (flightPivot != null)
            flightPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        else
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Saat terbang ke kiri, sprite dibalik vertikal dan offset Y ikut dibalik agar tetap di pusat collider.
        bool flipY = direction.x < 0f;
        if (spriteRenderer != null)
            spriteRenderer.flipY = flipY;
        if (visualTransform != null)
            visualTransform.localPosition = new Vector3(-visualPivotOffsetX, flipY ? visualPivotOffsetY : -visualPivotOffsetY, 0f);
    }
}
