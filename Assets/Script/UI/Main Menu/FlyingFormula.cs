using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class FlyingFormula : MonoBehaviour
{
    [Header("Daftar Semua PNG Rumus IPA")]
    public Sprite[] daftarGambarRumus;

    [Header("Pengaturan Region & Kepadatan")]
    public int jumlahRegionHorizontal = 3; // Kiri, Tengah, Kanan
    public int jumlahPerRegion = 4;        // 4 rumus per region (Total = 12)
    [Range(0f, 1f)]
    public float opacity = 0.15f;
    public float skalaMinimal = 0.5f;
    public float skalaMaksimal = 1.0f;

    [Header("Pengaturan Gerak & Batas Luar Layar")]
    public float jarakBufferLuarLayar = 120f;
    public float kecepatanMinimal = 22f;
    public float kecepatanMaksimal = 38f; // Rentang kecepatan lebih rapat agar tidak saling menyalip/bertumpuk

    [Header("Batas Rotasi Kiri & Kanan")]
    [Range(0f, 45f)]
    public float batasRotasiMaksimal = 45f;
    public float kecepatanPutarMaksimal = 15f;

    private RectTransform areaWadah;
    private List<ItemRumus> daftarItem = new List<ItemRumus>();
    private List<Sprite> antreanRumus = new List<Sprite>();

    private class ItemRumus
    {
        public RectTransform rect;
        public Image image;
        public int indexRegion; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        public float posisiXTengah;
        public float kecepatanNaik;
        public float sudutSaatIni;
        public float kecepatanPutar;
        public float arahPutar;
        public float goyangHorizontal;
        public float offsetWaktu;
    }

    void Start()
    {
        areaWadah = GetComponent<RectTransform>();

        if (daftarGambarRumus.Length == 0) return;

        float lebarLayar = areaWadah.rect.width;
        float tinggiTotal = areaWadah.rect.height + (jarakBufferLuarLayar * 2f);
        float lebarPerRegion = lebarLayar / jumlahRegionHorizontal;
        float tinggiPerBaris = tinggiTotal / jumlahPerRegion;

        int nomorUrut = 0;

        // Loop untuk 3 Region (Kiri, Tengah, Kanan)
        for (int r = 0; r < jumlahRegionHorizontal; r++)
        {
            // Hitung batas kiri dan kanan untuk region ini (beri padding 15% agar tidak mepet garis batas)
            float batasKiriRegion = -(lebarLayar / 2f) + (r * lebarPerRegion) + (lebarPerRegion * 0.15f);
            float batasKananRegion = -(lebarLayar / 2f) + ((r + 1) * lebarPerRegion) - (lebarPerRegion * 0.15f);

            // Loop untuk 4 rumus di dalam masing-masing region
            for (int b = 0; b < jumlahPerRegion; b++)
            {
                GameObject obj = new GameObject($"Rumus_R{r}_{b}_{nomorUrut++}");
                obj.transform.SetParent(transform, false);

                Image img = obj.AddComponent<Image>();
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, opacity);

                RectTransform rect = obj.GetComponent<RectTransform>();

                ItemRumus item = new ItemRumus
                {
                    rect = rect,
                    image = img,
                    indexRegion = r
                };

                SiapkanRumusBaru(item, batasKiriRegion, batasKananRegion);

                // Sebar posisi Y awal berdasarkan slot baris (0..3) + sedikit acakan agar tidak kaku seperti grid
                float batasBawahSlot = -(tinggiTotal / 2f) + (b * tinggiPerBaris);
                float batasAtasSlot = batasBawahSlot + tinggiPerBaris;
                float posY = Random.Range(batasBawahSlot + 20f, batasAtasSlot - 20f);

                rect.anchoredPosition = new Vector2(item.posisiXTengah, posY);
                daftarItem.Add(item);
            }
        }
    }

    void Update()
    {
        if (daftarGambarRumus.Length == 0) return;

        float tinggiLayar = areaWadah.rect.height;
        float lebarLayar = areaWadah.rect.width;
        float lebarPerRegion = lebarLayar / jumlahRegionHorizontal;

        foreach (ItemRumus item in daftarItem)
        {
            // 1. Gerak naik & goyang lembut di sekitar titik X region-nya
            Vector2 pos = item.rect.anchoredPosition;
            pos.y += item.kecepatanNaik * Time.deltaTime;
            pos.x = item.posisiXTengah + Mathf.Sin(Time.time + item.offsetWaktu) * item.goyangHorizontal;

            float setengahTinggiGambar = (item.rect.rect.height * item.rect.localScale.y) / 2f;
            float titikHilangAtas = (tinggiLayar / 2f) + setengahTinggiGambar + jarakBufferLuarLayar;

            // Jika keluar dari atas, spawn ulang di region yang sama pada bagian bawah
            if (pos.y > titikHilangAtas)
            {
                float batasKiriRegion = -(lebarLayar / 2f) + (item.indexRegion * lebarPerRegion) + (lebarPerRegion * 0.15f);
                float batasKananRegion = -(lebarLayar / 2f) + ((item.indexRegion + 1) * lebarPerRegion) - (lebarPerRegion * 0.15f);

                SiapkanRumusBaru(item, batasKiriRegion, batasKananRegion);

                float setengahTinggiBaru = (item.rect.rect.height * item.rect.localScale.y) / 2f;
                pos.y = -(tinggiLayar / 2f) - setengahTinggiBaru - jarakBufferLuarLayar;
                pos.x = item.posisiXTengah;
            }

            item.rect.anchoredPosition = pos;

            // 2. Rotasi memantul di antara -45° dan +45°
            item.sudutSaatIni += item.kecepatanPutar * item.arahPutar * Time.deltaTime;

            if (item.sudutSaatIni >= batasRotasiMaksimal)
            {
                item.sudutSaatIni = batasRotasiMaksimal;
                item.arahPutar = -1f;
            }
            else if (item.sudutSaatIni <= -batasRotasiMaksimal)
            {
                item.sudutSaatIni = -batasRotasiMaksimal;
                item.arahPutar = 1f;
            }

            item.rect.localRotation = Quaternion.Euler(0f, 0f, item.sudutSaatIni);
        }
    }

    void SiapkanRumusBaru(ItemRumus item, float batasKiri, float batasKanan)
    {
        item.image.sprite = AmbilRumusBerikutnya();
        item.image.SetNativeSize();

        float skala = Random.Range(skalaMinimal, skalaMaksimal);
        item.rect.localScale = new Vector3(skala, skala, 1f);

        // Tentukan titik X acak yang tetap terkunci di dalam wilayah region masing-masing
        item.posisiXTengah = Random.Range(batasKiri, batasKanan);

        item.sudutSaatIni = Random.Range(-batasRotasiMaksimal, batasRotasiMaksimal);
        item.arahPutar = Random.value > 0.5f ? 1f : -1f;
        item.rect.localRotation = Quaternion.Euler(0f, 0f, item.sudutSaatIni);

        item.kecepatanNaik = Random.Range(kecepatanMinimal, kecepatanMaksimal);
        item.kecepatanPutar = Random.Range(5f, kecepatanPutarMaksimal);
        item.goyangHorizontal = Random.Range(8f, 18f);
        item.offsetWaktu = Random.Range(0f, 10f);
    }

    Sprite AmbilRumusBerikutnya()
    {
        if (antreanRumus.Count == 0)
        {
            antreanRumus.AddRange(daftarGambarRumus);
            for (int i = 0; i < antreanRumus.Count; i++)
            {
                Sprite temp = antreanRumus[i];
                int randomIndex = Random.Range(i, antreanRumus.Count);
                antreanRumus[i] = antreanRumus[randomIndex];
                antreanRumus[randomIndex] = temp;
            }
        }

        Sprite pilihan = antreanRumus[0];
        antreanRumus.RemoveAt(0);
        return pilihan;
    }
}