using UnityEngine;

/// <summary>
/// Menampilkan darah sebuah <see cref="Health"/> dalam bentuk bar UI.
/// Bisa dipakai untuk HUD Player (Canvas Screen Space) maupun bar di atas kepala musuh (Canvas World Space).
/// Struktur yang dibutuhkan: sebuah Image sebagai background, dengan child Image sebagai fill.
/// </summary>
public class HealthBar : MonoBehaviour
{
    [Tooltip("Health yang ditampilkan. Kosongkan untuk mencari otomatis di object induk (cocok untuk bar di atas kepala musuh).")]
    [SerializeField] private Health health;

    [Tooltip("Bagian bar yang memendek saat darah berkurang. Harus menjadi child dari background bar.")]
    [SerializeField] private RectTransform fill = null;

    // Start (bukan Awake) agar Health sudah selesai menyiapkan darah awalnya.
    private void Start()
    {
        if (health == null)
            health = GetComponentInParent<Health>();

        if (health == null)
        {
            Debug.LogError("HealthBar: komponen Health tidak ditemukan. Isi field Health di Inspector.", this);
            return;
        }

        health.HealthChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (health != null)
            health.HealthChanged -= Refresh;
    }

    private void Refresh()
    {
        // Fill direntangkan dari sisi kiri background sepanjang persentase darah.
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(health.Ratio, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }
}
