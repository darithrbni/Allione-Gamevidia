using UnityEngine;

/// <summary>
/// Membaca input pemain (WASD / tombol panah / analog gamepad)
/// lalu meneruskannya ke CharacterMovement2D. Hanya dipasang di Player.
/// </summary>
[RequireComponent(typeof(CharacterMovement2D))]
public class PlayerMovementInput : MonoBehaviour
{
    [Tooltip("Nama axis sesuai Project Settings > Input Manager.")]
    [SerializeField] private string horizontalAxis = "Horizontal";
    [SerializeField] private string verticalAxis = "Vertical";

    private CharacterMovement2D movement;

    private void Awake() => movement = GetComponent<CharacterMovement2D>();

    private void Update()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw(horizontalAxis), Input.GetAxisRaw(verticalAxis));
        movement.Move(input);
    }

    // Saat komponen ini dimatikan (mis. ketika cutscene/dialog), karakter ikut berhenti.
    private void OnDisable() => movement.Stop();
}
