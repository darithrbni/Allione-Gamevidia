using UnityEngine;

/// <summary>
/// Garis panah penunjuk arah serangan.
/// Digambar dengan LineRenderer yang dibuat otomatis, jadi tidak membutuhkan sprite.
/// </summary>
public class AimIndicator : MonoBehaviour
{
    private const float HeadAngle = 30f; // Sudut antara sayap kepala panah dan batangnya (derajat).

    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField, Min(0.01f)] private float lineWidth = 0.06f;

    [Tooltip("Panjang sayap kepala panah (unit).")]
    [SerializeField, Min(0.01f)] private float headSize = 0.35f;

    [Tooltip("Urutan gambar; makin besar makin di depan object lain.")]
    [SerializeField] private int sortingOrder = 100;

    [Tooltip("Material garis. Kosongkan untuk memakai material sprite bawaan Unity.")]
    [SerializeField] private Material lineMaterial = null;

    private LineRenderer shaft; // Batang panah.
    private LineRenderer head;  // Kepala panah berbentuk "V".

    // ------------------------------------------------------------------
    // API publik
    // ------------------------------------------------------------------

    /// <summary>Tampilkan panah dari titik asal ke suatu arah sepanjang length.</summary>
    public void Show(Vector2 origin, Vector2 direction, float length)
    {
        direction = direction.normalized;
        Vector2 tip = origin + direction * length;

        shaft.SetPosition(0, origin);
        shaft.SetPosition(1, tip);

        head.SetPosition(0, tip + GetWingDirection(direction, HeadAngle) * headSize);
        head.SetPosition(1, tip);
        head.SetPosition(2, tip + GetWingDirection(direction, -HeadAngle) * headSize);

        SetVisible(true);
    }

    public void Hide() => SetVisible(false);

    // ------------------------------------------------------------------
    // Unity callbacks
    // ------------------------------------------------------------------

    private void Awake()
    {
        Material material = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));

        shaft = CreateLine("AimShaft", 2, material);
        head = CreateLine("AimHead", 3, material);
        Hide();
    }

    // ------------------------------------------------------------------
    // Logika internal
    // ------------------------------------------------------------------

    private void SetVisible(bool visible)
    {
        shaft.enabled = visible;
        head.enabled = visible;
    }

    // Sayap kepala panah mengarah ke belakang (berlawanan arah panah), lalu dimiringkan sebesar angle.
    private static Vector2 GetWingDirection(Vector2 direction, float angle)
    {
        return Quaternion.Euler(0f, 0f, angle) * -direction;
    }

    private LineRenderer CreateLine(string lineName, int pointCount, Material material)
    {
        LineRenderer line = new GameObject(lineName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);

        line.useWorldSpace = true;
        line.positionCount = pointCount;
        line.sharedMaterial = material;
        line.startColor = color;
        line.endColor = color;
        line.widthMultiplier = lineWidth;
        line.numCapVertices = 4;    // Ujung garis membulat.
        line.numCornerVertices = 4; // Sudut kepala panah membulat.
        line.sortingOrder = sortingOrder;

        return line;
    }
}
