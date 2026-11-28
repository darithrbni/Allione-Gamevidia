using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class FlyingFormula : MonoBehaviour
{
    [Header("Daftar Semua PNG Rumus IPA")]
    public Sprite[] daftarGambarRumus;

    [Header("Batas Tampil Bersamaan")]
    public int maksimalTampilBersamaan = 10; // Membatasi jumlah di layar pada satu waktu
    [Range(0f, 1f)]
    public float opacity = 0.15f;
    public float skalaMinimal = 0.5f;
    public float skalaMaksimal = 1.1f;

    [Header("Pengaturan Gerak Melayang")]
    public float kecepatanMinimal = 15f;
    public float kecepatanMaksimal = 40f;
    public float kecepatanPutarMaksimal = 10f;

    private RectTransform areaWadah;
    private List<ItemRumus> daftarItem = new List<ItemRumus>();
    private List<Sprite> antreanRumus = new List<Sprite>();

    private class ItemRumus
    {
        public RectTransform rect;
        public Image image;
        public float kecepatanNaik;
        public float kecepatanPutar;
        public float goyangHorizontal;
        public float offsetWaktu;
    }

    void Start()
    {
        areaWadah = GetComponent<RectTransform>();

        if (daftarGambarRumus.Length == 0) return;

        float lebar = areaWadah.rect.width;
        float tinggi = areaWadah.rect.height;

        // Batasi jumlah objek sesuai pengaturan maksimalTampilBersamaan
        for (int i = 0; i < maksimalTampilBersamaan; i++)
        {
            GameObject obj = new GameObject("Rumus_" + i);
            obj.transform.SetParent(transform, false);

            Image img = obj.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, opacity);

            RectTransform rect = obj.GetComponent<RectTransform>();

            ItemRumus item = new ItemRumus
            {
                rect = rect,
                image = img
            };

            // Terapkan gambar dari antrean dan acak atribut awalnya
            GantiGambarDanAtribut(item);

            // Sebar posisi awal secara merata di layar
            float posX = Random.Range(-lebar / 2f, lebar / 2f);
            float posY = Random.Range(-tinggi / 2f, tinggi / 2f);
            rect.anchoredPosition = new Vector2(posX, posY);

            daftarItem.Add(item);
        }
    }

    void Update()
    {
        if (daftarGambarRumus.Length == 0) return;

        float tinggi = areaWadah.rect.height;
        float lebar = areaWadah.rect.width;
        float batasAtas = (tinggi / 2f) + 150f;
        float batasBawah = -(tinggi / 2f) - 150f;

        foreach (ItemRumus item in daftarItem)
        {
            Vector2 pos = item.rect.anchoredPosition;
            pos.y += item.kecepatanNaik * Time.deltaTime;
            pos.x += Mathf.Sin(Time.time + item.offsetWaktu) * item.goyangHorizontal * Time.deltaTime;

            // Saat melewati batas atas, ganti dengan gambar rumus berikutnya dan munculkan dari bawah
            if (pos.y > batasAtas)
            {
                GantiGambarDanAtribut(item);
                pos.y = batasBawah;
                pos.x = Random.Range(-lebar / 2f, lebar / 2f);
            }

            item.rect.anchoredPosition = pos;
            item.rect.Rotate(0f, 0f, item.kecepatanPutar * Time.deltaTime);
        }
    }

    void GantiGambarDanAtribut(ItemRumus item)
    {
        item.image.sprite = AmbilRumusBerikutnya();
        item.image.SetNativeSize();

        float skala = Random.Range(skalaMinimal, skalaMaksimal);
        item.rect.localScale = new Vector3(skala, skala, 1f);
        item.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));

        item.kecepatanNaik = Random.Range(kecepatanMinimal, kecepatanMaksimal);
        item.kecepatanPutar = Random.Range(-kecepatanPutarMaksimal, kecepatanPutarMaksimal);
        item.goyangHorizontal = Random.Range(5f, 20f);
        item.offsetWaktu = Random.Range(0f, 10f);
    }

    Sprite AmbilRumusBerikutnya()
    {
        // Jika antrean habis, isi ulang dengan semua PNG rumus lalu acak urutannya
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