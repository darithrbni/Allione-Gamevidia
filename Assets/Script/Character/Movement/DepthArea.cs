using UnityEngine;

/// <summary>
/// Area lantai yang bisa dilalui karakter, sekaligus pengatur efek perspektif.
/// Batas ATAS  = paling jauh dari kamera  -> karakter paling kecil.
/// Batas BAWAH = paling dekat ke kamera   -> karakter paling besar.
/// Pasang satu per scene/ruangan pada sebuah GameObject kosong.
/// </summary>
public class DepthArea : MonoBehaviour
{
    [Header("Batas Area (relatif terhadap posisi GameObject ini)")]
    [SerializeField] private Vector2 size = new Vector2(20f, 4f);
    [SerializeField] private Vector2 offset = Vector2.zero;

    [Header("Skala Perspektif")]
    [Tooltip("Skala karakter di batas atas (paling jauh dari kamera).")]
    [SerializeField, Min(0.01f)] private float farScale = 0.6f;

    [Tooltip("Skala karakter di batas bawah (paling dekat ke kamera).")]
    [SerializeField, Min(0.01f)] private float nearScale = 1f;

    /// <summary>Batas area dalam koordinat world.</summary>
    public Rect Bounds
    {
        get
        {
            Vector2 center = (Vector2)transform.position + offset;
            return new Rect(center - size / 2f, size);
        }
    }

    /// <summary>
    /// Kedalaman posisi Y dalam rentang 0..1.
    /// 0 = paling dekat ke kamera (bawah), 1 = paling jauh (atas).
    /// </summary>
    public float GetDepth(float worldY)
    {
        Rect bounds = Bounds;
        return Mathf.InverseLerp(bounds.yMin, bounds.yMax, worldY);
    }

    /// <summary>Faktor skala karakter pada posisi Y tertentu.</summary>
    public float GetScaleAt(float worldY)
    {
        return Mathf.Lerp(nearScale, farScale, GetDepth(worldY));
    }

    /// <summary>Menjepit posisi agar tetap berada di dalam area.</summary>
    public Vector2 ClampPosition(Vector2 position)
    {
        Rect bounds = Bounds;
        return new Vector2(
            Mathf.Clamp(position.x, bounds.xMin, bounds.xMax),
            Mathf.Clamp(position.y, bounds.yMin, bounds.yMax));
    }

    /// <summary>Mencari DepthArea pertama di scene (dipakai jika referensi tidak diisi manual).</summary>
    public static DepthArea FindInScene() => FindFirstObjectByType<DepthArea>();

    private void OnValidate()
    {
        size = Vector2.Max(size, Vector2.zero);
    }

    private void OnDrawGizmos()
    {
        Rect bounds = Bounds;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        // Garis biru = sisi jauh (karakter mengecil), garis kuning = sisi dekat (karakter membesar).
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector2(bounds.xMin, bounds.yMax), new Vector2(bounds.xMax, bounds.yMax));
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector2(bounds.xMin, bounds.yMin), new Vector2(bounds.xMax, bounds.yMin));
    }
}
