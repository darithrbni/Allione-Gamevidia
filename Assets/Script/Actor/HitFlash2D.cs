using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Actor
{
    public class HitFlash2D : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Material flashMaterial;
        [SerializeField, Min(0.01f)] float flashDuration = 0.07f;
        [SerializeField] Color flashColor = Color.white;

        static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        HealthComponent enemyHealth;
        Health playerHealth;
        MaterialPropertyBlock block;
        Color activeFlashColor;
        float activeFlashDuration;
        int lastPlayerHealth;
        float flashUntil = -1f;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            block = new MaterialPropertyBlock();
            activeFlashColor = flashColor;
            activeFlashDuration = Mathf.Max(0.01f, flashDuration);

            if (flashMaterial != null && spriteRenderer != null)
            {
                var currentMat = spriteRenderer.sharedMaterial;
                if (currentMat == null || currentMat.shader == null || !currentMat.shader.name.Contains("SpriteDissolve2D"))
                    spriteRenderer.sharedMaterial = flashMaterial;
            }

            enemyHealth = GetComponent<HealthComponent>();
            if (enemyHealth != null) enemyHealth.Damaged += OnEnemyDamaged;

            playerHealth = GetComponent<Health>();
            if (playerHealth != null)
            {
                lastPlayerHealth = playerHealth.CurrentHealth > 0 ? playerHealth.CurrentHealth : playerHealth.MaxHealth;
                playerHealth.HealthChanged += OnPlayerHealthChanged;
            }
        }

        void Start()
        {
            if (playerHealth != null) lastPlayerHealth = playerHealth.CurrentHealth;
        }

        void OnDestroy()
        {
            if (enemyHealth != null) enemyHealth.Damaged -= OnEnemyDamaged;
            if (playerHealth != null) playerHealth.HealthChanged -= OnPlayerHealthChanged;
        }

        void OnDisable()
        {
            flashUntil = -1f;
            ApplyFlash(0f);
        }

        void OnEnemyDamaged(DamageInfo _) => TriggerFlash();

        void OnPlayerHealthChanged()
        {
            if (playerHealth == null) return;
            int current = playerHealth.CurrentHealth;
            if (current < lastPlayerHealth) TriggerFlash();
            lastPlayerHealth = current;
        }

        public void TriggerFlash() => TriggerFlash(flashColor, flashDuration);

        public void TriggerFlash(Color color, float duration)
        {
            activeFlashColor = color;
            activeFlashDuration = Mathf.Max(0.01f, duration);
            flashUntil = Time.time + activeFlashDuration;
            ApplyFlash(1f);
        }

        void Update()
        {
            if (flashUntil < 0f) return;

            if (Time.time >= flashUntil)
            {
                flashUntil = -1f;
                ApplyFlash(0f);
                return;
            }

            float remaining = Mathf.Clamp01((flashUntil - Time.time) / activeFlashDuration);
            ApplyFlash(remaining);
        }

        void ApplyFlash(float amount)
        {
            if (spriteRenderer == null) return;
            if (block == null) block = new MaterialPropertyBlock();

            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(FlashAmountId, amount);
            block.SetColor(FlashColorId, activeFlashColor);
            spriteRenderer.SetPropertyBlock(block);
        }
    }
}
