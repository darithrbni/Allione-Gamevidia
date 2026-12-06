using System.Collections;
using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Satu Wonder Orb. Saat mengorbit, posisinya diatur WonderOrbRing.
    /// Saat ditembakkan, orb terlempar keluar lalu berbelok mengejar target dan memberi damage.
    /// </summary>
    public class WonderOrb : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damage = 150f;
        [SerializeField, Min(0f)] private float knockback = 2f;

        [Header("Lintasan")]
        [Tooltip("Kecepatan awal saat orb terlempar menjauhi player, sebelum berbelok ke target.")]
        [SerializeField, Min(0f)] private float burstSpeed = 5f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 16f;
        [SerializeField, Min(0f)] private float acceleration = 40f;

        [Tooltip("Seberapa tajam orb berbelok ke arah target.")]
        [SerializeField, Min(0f)] private float steering = 8f;

        [Header("Visual VFX (opsional)")]
        [SerializeField] private Animator visualAnimator;
        [SerializeField, Min(0.05f)] private float crashDuration = 0.45f;

        private static readonly int CrashId = Animator.StringToHash("Crash");

        private SpriteRenderer spriteRenderer;
        private TrailRenderer trail;
        private int baseSortingOrder;
        private Vector3 baseScale;

        private WonderOrbRing ring;
        private GameObject damageSource;
        private OrbTarget target;
        private Vector2 direction;
        private float speed;
        private bool isFlying;

        // ------------------------------------------------------------------
        // API publik
        // ------------------------------------------------------------------

        public void Initialize(WonderOrbRing ownerRing, GameObject source)
        {
            ring = ownerRing;
            damageSource = source;
        }

        public void SetInFront(bool inFront) => spriteRenderer.sortingOrder = baseSortingOrder + (inFront ? 1 : -1);

        public void Launch(OrbTarget newTarget, Vector2 ringCenter)
        {
            target = newTarget;
            direction = ((Vector2)transform.position - ringCenter).normalized;
            speed = burstSpeed;
            isFlying = true;
            SetInFront(true);
            SetTrailEmitting(true);
        }

        // ------------------------------------------------------------------
        // Unity callbacks
        // ------------------------------------------------------------------

        private void Awake()
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualAnimator == null)
                visualAnimator = GetComponentInChildren<Animator>();
            trail = GetComponentInChildren<TrailRenderer>();
            baseSortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;
            baseScale = transform.localScale;

            SetTrailEmitting(false);
            StartCoroutine(PlaySpawn());
        }

        private void Update()
        {
            if (!isFlying)
                return;

            if (!target.IsValid && !ring.TryFindTarget(transform.position, out target))
            {
                ReturnToOrbit();
                return;
            }

            Fly(Time.deltaTime);
        }

        // ------------------------------------------------------------------
        // Logika internal
        // ------------------------------------------------------------------

        private void Fly(float deltaTime)
        {
            Vector2 position = transform.position;
            Vector2 toTarget = target.AimPoint - position;
            float step = speed * deltaTime;

            if (toTarget.magnitude <= step || target.Collider.OverlapPoint(position))
            {
                Hit();
                return;
            }

            float turn = 1f - Mathf.Exp(-steering * deltaTime);
            direction = Vector2.Lerp(direction, toTarget.normalized, turn).normalized;
            speed = Mathf.Min(speed + acceleration * deltaTime, maxSpeed);
            transform.position = position + direction * step;
        }

        private void Hit()
        {
            isFlying = false;
            target.Damageable.TakeDamage(new DamageInfo(damage, damageSource, transform.position, direction * knockback));
            StartCoroutine(PlayHitAndDestroy());
        }

        private void ReturnToOrbit()
        {
            isFlying = false;
            SetTrailEmitting(false);
            ring.ReturnToOrbit(this);
        }

        private void SetTrailEmitting(bool emitting)
        {
            if (trail != null)
                trail.emitting = emitting;
        }

        private IEnumerator PlaySpawn()
        {
            yield return Tween.Run(0.3f, t => transform.localScale = baseScale * Tween.EaseOutBack(t));
        }

        private IEnumerator PlayHitAndDestroy()
        {
            SetTrailEmitting(false);

            if (visualAnimator != null && visualAnimator.runtimeAnimatorController != null)
            {
                visualAnimator.SetTrigger(CrashId);
                yield return new WaitForSeconds(crashDuration);
                Destroy(gameObject);
                yield break;
            }

            Color color = spriteRenderer.color;

            yield return Tween.Run(0.15f, t =>
            {
                transform.localScale = baseScale * Mathf.Lerp(1f, 2f, t);
                spriteRenderer.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            });

            Destroy(gameObject);
        }
    }
}
