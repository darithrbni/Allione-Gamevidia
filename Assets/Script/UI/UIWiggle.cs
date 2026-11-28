using UnityEngine;

public class UIWiggle : MonoBehaviour
{
    [Header("Urutan Sudut Rotasi")]
    public float[] daftarSudut = new float[] { -10f, 0f, 10f, 0f };
    public float durasiPerLangkah = 1f;

    [Header("Pengaturan Waktu Acak / Tidak Barengan")]
    public bool acakWaktuMulai = true;
    public float jedaAwalManual = 0f;

    [HideInInspector]
    public bool sedangHover = false; // Dikontrol otomatis oleh script hover

    private RectTransform rectTransform;
    private float timer;
    private int indexSudut = 0;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();

        if (daftarSudut.Length == 0) return;

        if (acakWaktuMulai)
        {
            timer = Random.Range(0f, durasiPerLangkah);
            indexSudut = Random.Range(0, daftarSudut.Length);
        }
        else
        {
            timer = jedaAwalManual;
        }

        TerapkanRotasi();
    }

    void Update()
    {
        if (daftarSudut.Length == 0) return;

        // Jika tombol sedang di-hover, paksa rotasi lurus ke 0 derajat
        if (sedangHover)
        {
            rectTransform.localRotation = Quaternion.Lerp(
                rectTransform.localRotation,
                Quaternion.identity, // 0 derajat
                Time.deltaTime * 15f
            );
            return;
        }

        timer += Time.deltaTime;

        if (timer >= durasiPerLangkah)
        {
            timer -= durasiPerLangkah;
            indexSudut = (indexSudut + 1) % daftarSudut.Length;
            TerapkanRotasi();
        }
    }

    void TerapkanRotasi()
    {
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, daftarSudut[indexSudut]);
    }
}