using UnityEngine;

/// <summary>
/// "Mesin gerak" karakter 2D dengan sudut pandang samping-atas (2.5D).
/// Komponen ini TIDAK membaca input sendiri; ia hanya menerima perintah:
/// - <see cref="Move"/>            : jalan biasa (dari input pemain atau AI).
/// - <see cref="StartForcedMove"/> : gerak paksa yang mengabaikan Move(), mis. dash atau knockback.
/// Dengan begitu satu script yang sama bisa dipakai oleh Player, NPC, maupun Musuh.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class CharacterMovement2D : MonoBehaviour
{
    private const float FacingDeadZone = 0.01f;

    [Header("Kecepatan")]
    [Tooltip("Kecepatan jalan (unit/detik) saat skala karakter = 1.")]
    [SerializeField, Min(0f)] private float moveSpeed = 4f;

    [Tooltip("Pengali kecepatan untuk gerak atas/bawah (termasuk dash). Nilai < 1 membuat gerak menjauh/mendekat kamera terasa lebih natural.")]
    [SerializeField, Range(0.1f, 1f)] private float verticalSpeedMultiplier = 0.75f;

    [Header("Perspektif (butuh komponen DepthScaler)")]
    [Tooltip("Karakter bergerak lebih lambat saat jauh dari kamera, sebanding dengan ukurannya.")]
    [SerializeField] private bool scaleSpeedWithDepth = true;

    [Tooltip("Karakter tidak bisa keluar dari batas DepthArea.")]
    [SerializeField] private bool stayInsideArea = true;

    [Header("Visual")]
    [Tooltip("Sprite yang dibalik saat berganti arah. Kosongkan untuk dicari otomatis di object/child.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Centang jika gambar asli sprite menghadap ke KIRI.")]
    [SerializeField] private bool spriteFacesLeft = false;

    private Rigidbody2D body;
    private DepthScaler depthScaler;
    private Vector2 moveDirection;
    private Vector2 forcedDirection;
    private float forcedSpeed;

    public Vector2 MoveDirection => moveDirection;

    /// <summary>Arah terakhir karakter berjalan (panjang 1). Tetap tersimpan saat karakter diam.</summary>
    public Vector2 LastMoveDirection { get; private set; } = Vector2.right;

    public Vector2 Velocity => body.velocity;
    public bool IsMoving => moveDirection != Vector2.zero;

    /// <summary>True selama gerak paksa (dash, knockback, dll.) berlangsung.</summary>
    public bool IsForcedMoving { get; private set; }

    public bool IsFacingRight { get; private set; } = true;

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    // ------------------------------------------------------------------
    // API publik: dipanggil oleh Player Input / AI / kemampuan (dash, dll.)
    // ------------------------------------------------------------------

    /// <summary>Jalan ke suatu arah. Panjang vektor dibatasi maks 1 (input analog tetap didukung).</summary>
    public void Move(Vector2 direction)
    {
        moveDirection = Vector2.ClampMagnitude(direction, 1f);

        if (moveDirection == Vector2.zero)
            return;

        LastMoveDirection = moveDirection.normalized;

        // Selama gerak paksa, arah hadap dikunci agar sprite tidak berbalik di tengah dash.
        if (!IsForcedMoving)
            UpdateFacing(moveDirection.x);
    }

    /// <summary>Berhenti berjalan.</summary>
    public void Stop() => moveDirection = Vector2.zero;

    /// <summary>
    /// Gerakkan karakter secara paksa ke suatu arah dengan kecepatan tertentu, mengabaikan Move().
    /// Dipakai untuk dash, knockback, dll. Akhiri dengan <see cref="StopForcedMove"/>.
    /// </summary>
    public void StartForcedMove(Vector2 direction, float speed)
    {
        forcedDirection = direction.normalized;
        forcedSpeed = Mathf.Max(0f, speed);
        IsForcedMoving = true;
    }

    /// <summary>Akhiri gerak paksa; karakter kembali mengikuti Move().</summary>
    public void StopForcedMove() => IsForcedMoving = false;

    /// <summary>Hadapkan karakter ke suatu titik (mis. NPC menoleh ke pemain saat diajak bicara).</summary>
    public void FaceTowards(Vector2 worldPoint) => UpdateFacing(worldPoint.x - body.position.x);

    // ------------------------------------------------------------------
    // Unity callbacks
    // ------------------------------------------------------------------

    // Dipanggil di Editor saat komponen pertama kali ditambahkan.
    private void Reset()
    {
        if (TryGetComponent(out Rigidbody2D rb))
            ConfigureRigidbody(rb);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        depthScaler = GetComponent<DepthScaler>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        ConfigureRigidbody(body);
    }

    private void FixedUpdate()
    {
        body.velocity = CalculateVelocity();
    }

    private void OnDisable()
    {
        Stop();
        StopForcedMove();

        if (body != null)
            body.velocity = Vector2.zero;
    }

    // ------------------------------------------------------------------
    // Logika internal
    // ------------------------------------------------------------------

    private Vector2 CalculateVelocity()
    {
        Vector2 velocity = IsForcedMoving
            ? forcedDirection * forcedSpeed
            : moveDirection * moveSpeed;

        velocity = ApplyPerspective(velocity);
        return stayInsideArea ? LimitToArea(velocity) : velocity;
    }

    /// <summary>Gerak vertikal diperlambat, dan kecepatan disesuaikan dengan ukuran karakter.</summary>
    private Vector2 ApplyPerspective(Vector2 velocity)
    {
        velocity.y *= verticalSpeedMultiplier;
        return velocity * GetDepthSpeedFactor();
    }

    private float GetDepthSpeedFactor()
    {
        bool useDepth = scaleSpeedWithDepth && depthScaler != null;
        return useDepth ? depthScaler.CurrentScaleFactor : 1f;
    }

    /// <summary>Potong kecepatan agar posisi berikutnya tidak keluar dari DepthArea.</summary>
    private Vector2 LimitToArea(Vector2 velocity)
    {
        DepthArea area = depthScaler != null ? depthScaler.Area : null;
        if (area == null)
            return velocity;

        Vector2 nextPosition = body.position + velocity * Time.fixedDeltaTime;
        Vector2 allowedPosition = area.ClampPosition(nextPosition);
        return (allowedPosition - body.position) / Time.fixedDeltaTime;
    }

    private void UpdateFacing(float horizontalDirection)
    {
        // Gerak lurus atas/bawah: pertahankan arah hadap sebelumnya.
        if (Mathf.Abs(horizontalDirection) < FacingDeadZone)
            return;

        IsFacingRight = horizontalDirection > 0f;

        if (spriteRenderer != null)
            spriteRenderer.flipX = IsFacingRight == spriteFacesLeft;
    }

    private static void ConfigureRigidbody(Rigidbody2D targetBody)
    {
        targetBody.gravityScale = 0f;                                            // Tidak ada gravitasi (lantai dilihat dari samping-atas).
        targetBody.freezeRotation = true;                                        // Karakter tidak berputar saat bertabrakan.
        targetBody.interpolation = RigidbodyInterpolation2D.Interpolate;         // Gerak tampak halus.
        targetBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // Tidak tembus collider saat bergerak cepat (dash).
    }
}
