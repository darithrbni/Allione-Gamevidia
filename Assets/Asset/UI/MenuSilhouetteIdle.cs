using UnityEngine;

public class MenuSilhouetteIdle : MonoBehaviour
{
    [Header("Gerakan Posisi (Cepat & Energetic)")]
    [Tooltip("Jarak naik-turun dalam pixel UI")]
    public float floatAmplitudeY = 24f;
    [Tooltip("Jarak geser kanan-kiri halus dalam pixel UI")]
    public float floatAmplitudeX = 10f;
    [Tooltip("Kecepatan siklus gerak")]
    public float floatSpeed = 2.1f;

    [Header("Skala Napas (Breathing Stretch)")]
    [Tooltip("Intensitas mengembang vertikal saat bernapas (0.032 = 3.2%)")]
    public float breathScaleY = 0.032f;
    [Tooltip("Intensitas mengembang horizontal saat bernapas (0.014 = 1.4%)")]
    public float breathScaleX = 0.014f;
    [Tooltip("Kecepatan siklus napas")]
    public float breathSpeed = 2.3f;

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

        // Gerak naik-turun + geser menyamping dengan ritme cepat & hidup (tanpa rotasi)
        float offsetY = Mathf.Sin(t * floatSpeed) * floatAmplitudeY;
        float offsetX = Mathf.Sin(t * floatSpeed * 0.65f) * floatAmplitudeX;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = initialAnchoredPos + new Vector2(offsetX, offsetY);
        }

        // Skala napas aktif
        float breathWave = (Mathf.Sin(t * breathSpeed) + 1f) * 0.5f;
        float scaleX = initialScale.x * (1f + breathWave * breathScaleX);
        float scaleY = initialScale.y * (1f + breathWave * breathScaleY);
        transform.localScale = new Vector3(scaleX, scaleY, initialScale.z);
    }
}