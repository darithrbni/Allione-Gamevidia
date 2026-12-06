using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Serangan jarak jauh: melempar projectile ke suatu arah, lalu menunggu cooldown.
/// Dipakai untuk Basic Attack Player (pesawat kertas). Musuh juga bisa memakainya:
/// cukup panggil TryAttack(arah) dari script AI.
/// </summary>
[DisallowMultipleComponent]
public class ProjectileAttack : MonoBehaviour
{
    [Header("Projectile")]
    [Tooltip("Prefab yang dilempar (harus memiliki komponen Projectile).")]
    [SerializeField] private Projectile projectilePrefab = null;

    [Tooltip("Titik asal lemparan, mis. tangan/dada. Kosongkan untuk memakai posisi object ini.")]
    [SerializeField] private Transform throwPoint = null;

    [Header("Statistik Serangan")]
    [SerializeField, Min(0)] private int damage = 200;

    [Tooltip("Panjang maksimum panah bidik (unit). Projectile sendiri tidak dibatasi jarak, hanya umur.")]
    [SerializeField, Min(0.1f)] private float range = 6f;

    [Tooltip("Kecepatan terbang projectile (unit/detik).")]
    [SerializeField, Min(0.1f)] private float projectileSpeed = 12f;

    [Tooltip("Waktu tunggu (detik) sebelum bisa menyerang lagi.")]
    [SerializeField, Min(0f)] private float cooldown = 1f;

    [Tooltip("Jeda sebelum proyektil dilepas agar sinkron dengan frame ayunan lempar (Arizal_Throw f19 = 0.70s).")]
    [SerializeField, Min(0f)] private float launchDelay = 0.70f;

    private Health ownHealth;
    private float nextAttackTime;
    private Coroutine pendingLaunch;

    public event Action<Vector2> Attacked;

    public float Range => range;
    public bool IsReady => Time.time >= nextAttackTime;
    public Vector2 ThrowOrigin => throwPoint != null ? throwPoint.position : transform.position;

    /// <summary>Lempar projectile ke suatu arah. Mengembalikan false jika masih cooldown.</summary>
    public bool TryAttack(Vector2 direction)
    {
        if (!IsReady || direction == Vector2.zero)
            return false;

        Vector2 dir = direction.normalized;
        nextAttackTime = Time.time + Mathf.Max(cooldown, launchDelay);
        Attacked?.Invoke(dir);

        if (launchDelay <= 0f)
            SpawnProjectile(dir);
        else
            pendingLaunch = StartCoroutine(DelayedLaunch(dir));

        return true;
    }

    private IEnumerator DelayedLaunch(Vector2 direction)
    {
        yield return new WaitForSeconds(launchDelay);
        pendingLaunch = null;

        if (ownHealth != null && ownHealth.IsDead)
            yield break;

        SpawnProjectile(direction);
    }

    private void SpawnProjectile(Vector2 direction)
    {
        Projectile projectile = Instantiate(projectilePrefab, ThrowOrigin, Quaternion.identity);
        projectile.Launch(direction, projectileSpeed, damage, ownHealth);
    }

    private void OnDisable()
    {
        if (pendingLaunch != null)
        {
            StopCoroutine(pendingLaunch);
            pendingLaunch = null;
        }
    }

    // Health milik pelempar disimpan agar projectile tidak melukai pelemparnya sendiri.
    private void Awake() => ownHealth = GetComponentInParent<Health>();
}
