using UnityEngine;

public class UIFloat : MonoBehaviour
{
    [Header("Pengaturan Mengapung")]
    [Tooltip("Jarak naik-turun dalam satuan pixel")]
    public float floatAmplitude = 10f;
    [Tooltip("Kecepatan naik-turun")]
    public float floatFrequency = 2f;

    [Header("Opsi Tambahan")]
    [Tooltip("Acak fase awal agar jika dipakai di 2 objek tidak bergerak serentak")]
    public bool randomizePhase = true;

    private RectTransform rectTransform;
    private Vector3 startLocalPos;
    private float phaseOffset;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startLocalPos = rectTransform.localPosition;
        phaseOffset = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    void Update()
    {
        float offsetY = Mathf.Sin((Time.time * floatFrequency) + phaseOffset) * floatAmplitude;
        rectTransform.localPosition = new Vector3(
            startLocalPos.x,
            startLocalPos.y + offsetY,
            startLocalPos.z
        );
    }
}