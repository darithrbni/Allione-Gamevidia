using UnityEngine;

namespace SchoolTheTeach.Actor
{
    public class EnemyDeathDissolve : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Animator animator;
        [SerializeField] Material dissolveMaterial;
        [SerializeField, Min(0.05f)] float dissolveDuration = 0.6f;

        static readonly int DissolveProgressId = Shader.PropertyToID("_DissolveProgress");
        static readonly int SpriteUvBoundsId = Shader.PropertyToID("_SpriteUvBounds");
        static readonly int PixelGridId = Shader.PropertyToID("_PixelGrid");

        HealthComponent health;
        MaterialPropertyBlock block;
        float elapsed;
        float progress;
        bool dissolving;

        void Awake()
        {
            health = GetComponent<HealthComponent>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            block = new MaterialPropertyBlock();

            if (health != null) health.Died += OnDied;
            enabled = false;
        }

        void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        void OnDied()
        {
            dissolving = true;
            elapsed = 0f;
            progress = 0f;
            enabled = true;

            if (animator != null) animator.enabled = false;
            if (spriteRenderer == null) return;

            if (dissolveMaterial != null)
                spriteRenderer.sharedMaterial = dissolveMaterial;

            spriteRenderer.GetPropertyBlock(block);
            SetSpriteBounds(spriteRenderer.sprite);
            block.SetFloat(DissolveProgressId, 0f);
            spriteRenderer.SetPropertyBlock(block);
        }

        void Update()
        {
            if (!dissolving || spriteRenderer == null) return;

            elapsed += Time.deltaTime;
            progress = Mathf.Clamp01(elapsed / dissolveDuration);
            block.SetFloat(DissolveProgressId, progress);
            spriteRenderer.SetPropertyBlock(block);

            if (progress >= 1f) enabled = false;
        }

        void SetSpriteBounds(Sprite sprite)
        {
            Vector4 uvBounds = new Vector4(0f, 1f, 0f, 1f);
            Vector4 pixelGrid = new Vector4(32f, 64f, 0f, 0f);

            if (sprite != null)
            {
                Vector2[] uvs = sprite.uv;
                if (uvs != null && uvs.Length > 0)
                {
                    float minU = float.MaxValue;
                    float maxU = float.MinValue;
                    float minV = float.MaxValue;
                    float maxV = float.MinValue;

                    for (int i = 0; i < uvs.Length; i++)
                    {
                        Vector2 uv = uvs[i];
                        if (uv.x < minU) minU = uv.x;
                        if (uv.x > maxU) maxU = uv.x;
                        if (uv.y < minV) minV = uv.y;
                        if (uv.y > maxV) maxV = uv.y;
                    }

                    uvBounds = new Vector4(minU, maxU, minV, maxV);
                }

                Rect rect = sprite.rect;
                pixelGrid = new Vector4(Mathf.Max(1f, rect.width), Mathf.Max(1f, rect.height), 0f, 0f);
            }

            block.SetVector(SpriteUvBoundsId, uvBounds);
            block.SetVector(PixelGridId, pixelGrid);
        }
    }
}
