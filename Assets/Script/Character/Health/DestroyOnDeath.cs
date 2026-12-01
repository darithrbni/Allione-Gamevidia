using UnityEngine;

/// <summary>
/// Menghapus object ini saat darahnya habis, mis. untuk musuh.
/// Jangan dipasang di Player jika kematian Player ingin ditangani berbeda (game over, respawn, dll.).
/// </summary>
[RequireComponent(typeof(Health))]
public class DestroyOnDeath : MonoBehaviour
{
    [Tooltip("Jeda (detik) sebelum object dihapus, mis. untuk memberi waktu animasi mati.")]
    [SerializeField, Min(0f)] private float delay = 0f;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        health.Died += HandleDied;
    }

    private void OnDestroy() => health.Died -= HandleDied;

    private void HandleDied() => Destroy(gameObject, delay);
}
