using UnityEngine;

/// <summary>
/// Membaca input serangan pemain:
/// - Tahan tombol serang (default klik kanan) : panah indikator muncul dan mengarah ke kursor.
/// - Lepas tombol                             : projectile dilempar ke arah kursor.
/// Hanya dipasang di Player.
/// </summary>
[RequireComponent(typeof(ProjectileAttack))]
public class PlayerAttackInput : MonoBehaviour
{
    [SerializeField] private KeyCode attackKey = KeyCode.Mouse0;

    [Tooltip("Panah penunjuk arah lemparan. Kosongkan untuk dicari otomatis di object ini/child-nya.")]
    [SerializeField] private AimIndicator aimIndicator;

    [Tooltip("Panjang panah saat kursor paling dekat. Panah memanjang mengikuti jarak kursor sampai batas ProjectileAttack.Range.")]
    [SerializeField, Min(0.1f)] private float minAimLength = 1.5f;

    private ProjectileAttack attack;
    private Camera mainCamera;
    private bool aimCancelled;

    /// <summary>True selama tombol serang ditahan. Dipakai animator untuk pose membidik.</summary>
    public bool IsAiming { get; private set; }

    /// <summary>Arah bidik terakhir (dari titik lempar ke kursor). Dipakai animator untuk membalik badan.</summary>
    public Vector2 AimDirection { get; private set; } = Vector2.right;

    private void Awake()
    {
        attack = GetComponent<ProjectileAttack>();
        mainCamera = Camera.main;

        if (aimIndicator == null)
            aimIndicator = GetComponentInChildren<AimIndicator>();
    }

    private void Update()
    {
        // Tekan lagi setelah batal berarti mulai bidik baru.
        if (Input.GetKeyDown(attackKey)) aimCancelled = false;

        IsAiming = Input.GetKey(attackKey) && !aimCancelled;

        if (IsAiming)
        {
            AimDirection = GetAimDirection();
            ShowAim();
        }

        if (Input.GetKeyUp(attackKey))
        {
            // Bidik yang dibatalkan tidak jadi melempar walau tombolnya dilepas.
            if (aimCancelled) aimCancelled = false;
            else Throw();
        }
    }

    /// <summary>Batalkan bidikan tanpa melempar, mis. saat ulti dimulai di tengah menahan tombol.</summary>
    public void CancelAim()
    {
        aimCancelled = true;
        IsAiming = false;
        HideAim();
    }

    // Saat komponen ini dimatikan (mis. ketika cutscene/dialog), panah ikut disembunyikan.
    private void OnDisable()
    {
        IsAiming = false;
        HideAim();
    }

    // Panah memanjang mengikuti jarak kursor, jadi kelihatan seberapa jauh arah bidik saat ini.
    private void ShowAim()
    {
        if (aimIndicator == null) return;

        Vector2 origin = attack.ThrowOrigin;
        Vector2 toCursor = (Vector2)mainCamera.ScreenToWorldPoint(Input.mousePosition) - origin;
        if (toCursor.sqrMagnitude < 0.0001f) return;

        float length = Mathf.Clamp(toCursor.magnitude, minAimLength, attack.Range);
        aimIndicator.Show(origin, toCursor.normalized, length);
    }

    private void Throw()
    {
        HideAim();
        attack.TryAttack(GetAimDirection());
    }

    private void HideAim()
    {
        if (aimIndicator != null)
            aimIndicator.Hide();
    }

    private Vector2 GetAimDirection()
    {
        Vector2 cursorPosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        return (cursorPosition - attack.ThrowOrigin).normalized;
    }
}
