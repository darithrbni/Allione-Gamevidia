using UnityEngine;

/// <summary>
/// Membaca input pemain lalu meneruskannya ke komponen gerak:
/// - WASD / tombol panah / analog gamepad -> CharacterMovement2D (jalan)
/// - Tombol dash (default Shift kiri/kanan) -> CharacterDash2D (opsional)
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
    [Tooltip("Tombol mana pun di daftar ini memicu dash.")]
    [SerializeField] private KeyCode[] dashKeys = { KeyCode.LeftShift, KeyCode.RightShift };

    [Header("Lempar")]
    [SerializeField, Min(0f)] private float throwStopDuration = 0.70f;

    [Header("Kena Hit")]
    [Tooltip("Lama gerak dan dash dikunci saat animasi TakeHit berjalan (0.60s).")]
    [SerializeField, Min(0f)] private float hitStunDuration = 0.60f;

    private CharacterMovement2D movement;
    private CharacterDash2D dash;
    private ProjectileAttack attack;
    private Health health;
    private int lastHealth;
    private float throwLockUntil;
    private float hitStunUntil;

    private void Awake()
    {
        movement = GetComponent<CharacterMovement2D>();
        dash = GetComponent<CharacterDash2D>();
        attack = GetComponent<ProjectileAttack>();
        health = GetComponent<Health>();
    }

    private void Start()
    {
        if (health != null)
            lastHealth = health.CurrentHealth;
    }

    private void OnEnable()
    {
        if (attack != null)
            attack.Attacked += OnAttacked;
        if (health != null)
            health.HealthChanged += OnHealthChanged;
    }

    private void Update()
    {
        if ((health != null && health.IsDead) || Time.time < hitStunUntil)
        {
            movement.Stop();
            return;
        }

        // Urutan penting: arah jalan diperbarui dulu, supaya dash memakai arah terbaru.
        HandleMoveInput();
        HandleDashInput();
    }

    // Saat komponen ini dimatikan (mis. ketika cutscene/dialog), karakter ikut berhenti.
    private void OnDisable()
    {
        if (attack != null)
            attack.Attacked -= OnAttacked;
        if (health != null)
            health.HealthChanged -= OnHealthChanged;

        throwLockUntil = 0f;
        hitStunUntil = 0f;
        movement.Stop();
    }

    private void OnHealthChanged()
    {
        if (health == null)
            return;

        int now = health.CurrentHealth;
        bool hurt = now < lastHealth;
        lastHealth = now;

        if (!hurt || hitStunDuration <= 0f)
            return;

        hitStunUntil = Time.time + hitStunDuration;
        movement.Stop();
    }

    private void OnAttacked(Vector2 direction)
    {
        if (throwStopDuration <= 0f)
            return;

        throwLockUntil = Time.time + throwStopDuration;
        movement.Stop();
        movement.FaceTowards((Vector2)transform.position + direction);
    }

    private void HandleMoveInput()
    {
        if (Time.time < throwLockUntil)
        {
            movement.Stop();
            return;
        }

        Vector2 input = new Vector2(Input.GetAxisRaw(horizontalAxis), Input.GetAxisRaw(verticalAxis));
        movement.Move(input);
    }

    private void HandleDashInput()
    {
        if (dash != null && IsDashKeyPressed() && dash.TryDash())
            throwLockUntil = 0f;
    }

    private bool IsDashKeyPressed()
    {
        foreach (KeyCode key in dashKeys)
        {
            if (Input.GetKeyDown(key))
                return true;
        }

        return false;
    }
}
