using UnityEngine;

/// <summary>
/// Kemampuan dash: karakter melesat cepat sejauh jarak tertentu,
/// lalu harus menunggu cooldown sebelum bisa dash lagi.
/// Bisa dipakai Player (dipicu PlayerMovementInput) maupun NPC/Musuh (dipanggil dari script AI).
/// </summary>
[RequireComponent(typeof(CharacterMovement2D))]
[DisallowMultipleComponent]
public class CharacterDash2D : MonoBehaviour
{
    [Tooltip("Jarak tempuh dash (unit) saat skala karakter = 1 dan bergerak ke samping.")]
    [SerializeField, Min(0f)] private float dashDistance = 3f;

    [Tooltip("Lama dash berlangsung (detik). Sesuai GDD: 0.2 detik.")]
    [SerializeField, Min(0.05f)] private float dashDuration = 0.2f;

    [Tooltip("Waktu tunggu (detik) setelah dash selesai sebelum bisa dash lagi. Sesuai GDD: 2 detik.")]
    [SerializeField, Min(0f)] private float cooldown = 2f;

    [Header("VFX")]
    [SerializeField] private GameObject dashDustPrefab;
    [SerializeField] private Vector2 dustOffset = new Vector2(0f, 0.05f);

    private CharacterMovement2D movement;
    private float dashEndTime;
    private float cooldownEndTime;

    public bool IsDashing { get; private set; }
    public bool CanDash => !IsDashing && Time.time >= cooldownEndTime;

    // ------------------------------------------------------------------
    // API publik
    // ------------------------------------------------------------------

    /// <summary>Dash ke arah terakhir karakter berjalan. Mengembalikan false jika sedang dash/cooldown.</summary>
    public bool TryDash() => TryDash(movement.LastMoveDirection);

    /// <summary>Dash ke arah tertentu (mis. musuh dash ke arah pemain).</summary>
    public bool TryDash(Vector2 direction)
    {
        if (!CanDash || direction == Vector2.zero)
            return false;

        StartDash(direction);
        return true;
    }

    // ------------------------------------------------------------------
    // Unity callbacks
    // ------------------------------------------------------------------

    private void Awake() => movement = GetComponent<CharacterMovement2D>();

    // Dicek di FixedUpdate (bukan Update) agar lama dash tetap konsisten walaupun FPS turun.
    private void FixedUpdate()
    {
        if (IsDashing && Time.time >= dashEndTime)
            EndDash();
    }

    private void OnDisable()
    {
        if (IsDashing)
            EndDash();
    }

    // ------------------------------------------------------------------
    // Logika internal
    // ------------------------------------------------------------------

    private void StartDash(Vector2 direction)
    {
        IsDashing = true;
        dashEndTime = Time.time + dashDuration;
        movement.StartForcedMove(direction, dashDistance / dashDuration);
        SoundManager.Play(SfxID.PlayerDash);

        if (dashDustPrefab != null)
        {
            var vfx = Instantiate(dashDustPrefab, (Vector2)transform.position + dustOffset, Quaternion.identity);
            var sr = vfx.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.flipX = direction.x < 0f;
        }
    }

    private void EndDash()
    {
        IsDashing = false;
        cooldownEndTime = Time.time + cooldown;
        movement.StopForcedMove();
    }
}
