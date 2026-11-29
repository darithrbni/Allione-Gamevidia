using UnityEngine;

/// <summary>
/// "Mesin gerak" karakter 2D dengan sudut pandang samping-atas (2.5D).
/// Komponen ini TIDAK membaca input sendiri; ia hanya menerima arah lewat <see cref="Move"/>.
/// Arah bisa berasal dari PlayerMovementInput (pemain) atau script AI (NPC/musuh),
/// sehingga satu script yang sama dipakai oleh semua karakter.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class CharacterMovement2D : MonoBehaviour
{
    private const float FacingDeadZone = 0.01f;

    [Header("Kecepatan")]
    [Tooltip("Kecepatan gerak (unit/detik) saat skala karakter = 1.")]
    [SerializeField, Min(0f)] private float moveSpeed = 4f;

    [Tooltip("Pengali kecepatan untuk gerak atas/bawah. Nilai < 1 membuat gerak menjauh/mendekat kamera terasa lebih natural.")]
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

    public Vector2 MoveDirection => moveDirection;
    public Vector2 Velocity => body.velocity;
    public bool IsMoving => moveDirection.sqrMagnitude > 0f;
    public bool IsFacingRight { get; private set; } = true;

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    // ------------------------------------------------------------------
    // API publik: dipanggil oleh Player Input / AI
    // ------------------------------------------------------------------

    /// <summary>Gerakkan karakter ke suatu arah. Panjang vektor dibatasi maks 1 (input analog tetap didukung).</summary>
    public void Move(Vector2 direction)
    {
        moveDirection = Vector2.ClampMagnitude(direction, 1f);
        UpdateFacing(moveDirection.x);
    }

    /// <summary>Hentikan gerakan.</summary>
    public void Stop() => moveDirection = Vector2.zero;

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

        if (body != null)
            body.velocity = Vector2.zero;
    }

    // ------------------------------------------------------------------
    // Logika internal
    // ------------------------------------------------------------------

    private Vector2 CalculateVelocity()
    {
        Vector2 direction = new Vector2(moveDirection.x, moveDirection.y * verticalSpeedMultiplier);
        Vector2 velocity = direction * GetCurrentSpeed();

        return stayInsideArea ? LimitToArea(velocity) : velocity;
    }

    private float GetCurrentSpeed()
    {
        bool useDepth = scaleSpeedWithDepth && depthScaler != null;
        return useDepth ? moveSpeed * depthScaler.CurrentScaleFactor : moveSpeed;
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
        targetBody.gravityScale = 0f;                                    // Tidak ada gravitasi (lantai dilihat dari samping-atas).
        targetBody.freezeRotation = true;                                // Karakter tidak berputar saat bertabrakan.
        targetBody.interpolation = RigidbodyInterpolation2D.Interpolate; // Gerak tampak halus.
    }
}
