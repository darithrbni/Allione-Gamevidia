using UnityEngine;

public class MenuArizalIdle : MonoBehaviour
{
    [Header("Gerakan Posisi (Tenang & Dalam)")]
    [Tooltip("Jarak naik-turun dalam pixel UI")]
    public float floatAmplitudeY = 20f;
    [Tooltip("Jarak geser kanan-kiri dalam pixel UI")]
    public float floatAmplitudeX = 7f;
    [Tooltip("Kecepatan siklus gerak (lebih lambat dari silhouette agar kontras)")]
    public float floatSpeed = 1.45f;

    [Header("Skala Napas (Deep Breathing)")]
    [Tooltip("Intensitas mengembang vertikal saat menarik napas dalam (0.028 = 2.8%)")]
    public float breathScaleY = 0.028f;
    [Tooltip("Intensitas mengembang horizontal (0.018 = 1.8%)")]
    public float breathScaleX = 0.018f;
    [Tooltip("Kecepatan siklus napas")]
    public float breathSpeed = 1.45f;

    [Header("Pembeda Fase Awal")]
    [Tooltip("Offset awal (radian) agar tidak naik-turun bersamaan dengan Silhouette")]
    public float phaseOffset = 2.6f;

    private RectTransform rectTransform;
    private Vector2 initialAnchoredPos;
    private Vector3 initialScale;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            initialAnchoredPos = rectTransform.anchoredPosition;
        }
        initialScale = transform.localScale;
    }

    void Update()
    {
        float t = Time.unscaledTime;

        // Gerak naik-turun dan menyamping berlawanan arah & berbeda frekuensi (tanpa rotasi)
        float offsetY = Mathf.Sin((t * floatSpeed) + phaseOffset) * floatAmplitudeY;
        float offsetX = -Mathf.Cos((t * floatSpeed * 0.8f) + phaseOffset) * floatAmplitudeX;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = initialAnchoredPos + new Vector2(offsetX, offsetY);
        }

        // Skala napas berat & dalam
        float breathWave = (Mathf.Sin((t * breathSpeed) + phaseOffset) + 1f) * 0.5f;
        float scaleX = initialScale.x * (1f + breathWave * breathScaleX);
        float scaleY = initialScale.y * (1f + breathWave * breathScaleY);
        transform.localScale = new Vector3(scaleX, scaleY, initialScale.z);
    }
}