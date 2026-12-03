using UnityEngine;

public enum WiggleMode
{
    ThreeStep, // -2, 0, 2, 0 (3 posisi rotasi bolak-balik lewat tengah)
    TwoStep    // -2, 2       (2 posisi rotasi langsung kiri-kanan)
}

public class UIWiggle : MonoBehaviour
{
    [Header("Mode & Sudut Rotasi")]
    public WiggleMode modeRotasi = WiggleMode.ThreeStep;
    public float sudutMaksimal = 2f;
    public float durasiPerLangkah = 1f;

    [Header("Pengaturan Waktu Acak / Tidak Barengan")]
    public bool acakWaktuMulai = true;
    public float jedaAwalManual = 0f;

    [HideInInspector]
    public bool sedangHover = false; // Dikontrol otomatis oleh script hover

    private RectTransform rectTransform;
    private float[] daftarSudut;
    private float timer;
    private int indexSudut = 0;

    void Awake()
    {
        BangunDaftarSudut();
    }

    // Supaya saat nilai diubah di Inspector langsung sinkron
    void OnValidate()
    {
        BangunDaftarSudut();
    }

    private void BangunDaftarSudut()
    {
        float sudut = Mathf.Abs(sudutMaksimal);

        if (modeRotasi == WiggleMode.TwoStep)
        {
            daftarSudut = new float[] { -sudut, sudut };
        }
        else
        {
            daftarSudut = new float[] { -sudut, 0f, sudut, 0f };
        }
    }

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();

        if (daftarSudut == null || daftarSudut.Length == 0)
            BangunDaftarSudut();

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
        if (daftarSudut == null || daftarSudut.Length == 0) return;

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