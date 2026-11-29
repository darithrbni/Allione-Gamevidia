using UnityEngine;

/// <summary>
/// Membaca input pemain lalu meneruskannya ke komponen gerak:
/// - WASD / tombol panah / analog gamepad -> CharacterMovement2D (jalan)
/// - Tombol dash (default Left Shift)     -> CharacterDash2D (opsional)
/// Hanya dipasang di Player.
/// </summary>
[RequireComponent(typeof(CharacterMovement2D))]
public class PlayerMovementInput : MonoBehaviour
{
    [Header("Jalan")]
    [Tooltip("Nama axis sesuai Project Settings > Input Manager.")]
    [SerializeField] private string horizontalAxis = "Horizontal";
    [SerializeField] private string verticalAxis = "Vertical";

    [Header("Dash (butuh komponen CharacterDash2D)")]
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;

    private CharacterMovement2D movement;
    private CharacterDash2D dash;

    private void Awake()
    {
        movement = GetComponent<CharacterMovement2D>();
        dash = GetComponent<CharacterDash2D>();
    }

    private void Update()
    {
        // Urutan penting: arah jalan diperbarui dulu, supaya dash memakai arah terbaru.
        HandleMoveInput();
        HandleDashInput();
    }

    // Saat komponen ini dimatikan (mis. ketika cutscene/dialog), karakter ikut berhenti.
    private void OnDisable() => movement.Stop();

    private void HandleMoveInput()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw(horizontalAxis), Input.GetAxisRaw(verticalAxis));
        movement.Move(input);
    }

    private void HandleDashInput()
    {
        if (dash != null && Input.GetKeyDown(dashKey))
            dash.TryDash();
    }
}
