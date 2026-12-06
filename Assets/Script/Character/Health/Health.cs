using System;
using SchoolTheTeach.Combat;
using UnityEngine;

/// <summary>
/// Darah (HP) untuk karakter apa pun: Player, NPC, maupun Musuh.
/// Komponen lain cukup "mendengarkan" event-nya, contohnya:
/// - HealthBar      : memperbarui tampilan bar saat darah berubah.
/// - DestroyOnDeath : menghapus object saat darah habis.
/// </summary>
[DisallowMultipleComponent]
public class Health : MonoBehaviour, IDamageable
{
    [SerializeField, Min(1)] private int maxHealth = 1000;

    /// <summary>Dipanggil setiap kali darah berubah.</summary>
    public event Action HealthChanged;

    /// <summary>Dipanggil satu kali saat darah mencapai 0.</summary>
    public event Action Died;

    public int MaxHealth => maxHealth;
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    public bool IsAlive => !IsDead;

    private float invulnerableUntil;

    /// <summary>True selama dash atau efek lain memberi kebal. Dipakai projectile untuk menembus player.</summary>
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    /// <summary>Beri kebal selama beberapa detik. Dipanggil DashImmunity tiap frame selama dash.</summary>
    public void SetInvulnerable(float duration) =>
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);

    /// <summary>Posisi sumber damage terakhir. Dipakai animator untuk memilih arah jatuh.</summary>
    public Vector2 LastHitFrom { get; private set; }

    /// <summary>Perbandingan darah saat ini dengan darah maksimum: 1 = penuh, 0 = habis.</summary>
    public float Ratio => (float)CurrentHealth / maxHealth;

    private void Awake() => CurrentHealth = maxHealth;

    /// <summary>Kurangi darah. Diabaikan jika sudah mati atau jumlahnya tidak positif.</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead || IsInvulnerable || amount <= 0)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0);
        SoundManager.Play(SfxID.PlayerHurt);
        HealthChanged?.Invoke();

        if (IsDead)
            Died?.Invoke();
    }

    /// <summary>Jalur damage bersama milik tim (IDamageable), dipakai Wonder Orb dan serangan musuh.</summary>
    public void TakeDamage(DamageInfo info)
    {
        LastHitFrom = info.source != null ? info.source.transform.position : info.hitPoint;
        TakeDamage(Mathf.RoundToInt(info.amount));
    }
}
