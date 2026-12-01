using UnityEngine;

/// <summary>
/// Mengubah skala karakter sesuai posisi Y-nya di dalam DepthArea:
/// makin ke atas (menjauhi kamera) makin kecil, makin ke bawah (mendekati kamera) makin besar.
/// Bisa dipasang di Player, NPC, maupun Musuh.
/// </summary>
/// <remarks>
/// Pastikan pivot sprite berada di kaki (Pivot = Bottom) agar karakter
/// mengecil/membesar dengan kaki tetap menapak di lantai.
/// </remarks>
[DisallowMultipleComponent]
public class DepthScaler : MonoBehaviour
{
    [Tooltip("Kosongkan untuk otomatis memakai DepthArea pertama di scene.")]
    [SerializeField] private DepthArea depthArea;

    private Vector3 baseScale;

    /// <summary>Area perspektif yang sedang dipakai. Ganti nilainya saat karakter pindah ruangan.</summary>
    public DepthArea Area
    {
        get => depthArea;
        set => depthArea = value;
    }

    /// <summary>Faktor skala pada posisi saat ini (1 jika tidak ada DepthArea).</summary>
    public float CurrentScaleFactor =>
        depthArea != null ? depthArea.GetScaleAt(transform.position.y) : 1f;

    private void Awake()
    {
        baseScale = transform.localScale;

        if (depthArea == null)
            depthArea = DepthArea.FindInScene();
    }

    // LateUpdate dijalankan setelah semua pergerakan di frame ini selesai,
    // sehingga skala selalu sesuai dengan posisi terbaru.
    private void LateUpdate() => ApplyScale();

    private void ApplyScale()
    {
        float factor = CurrentScaleFactor;
        transform.localScale = new Vector3(baseScale.x * factor, baseScale.y * factor, baseScale.z);
    }
}
