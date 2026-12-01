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

    private ProjectileAttack attack;
    private Camera mainCamera;

    private void Awake()
    {
        attack = GetComponent<ProjectileAttack>();
        mainCamera = Camera.main;

        if (aimIndicator == null)
            aimIndicator = GetComponentInChildren<AimIndicator>();
    }

    private void Update()
    {
        if (Input.GetKey(attackKey))
            ShowAim();

        if (Input.GetKeyUp(attackKey))
            Throw();
    }

    // Saat komponen ini dimatikan (mis. ketika cutscene/dialog), panah ikut disembunyikan.
    private void OnDisable() => HideAim();

    private void ShowAim()
    {
        if (aimIndicator != null)
            aimIndicator.Show(attack.ThrowOrigin, GetAimDirection(), attack.Range);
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
