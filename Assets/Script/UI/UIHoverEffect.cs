using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Collections;

public class UIHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Gambar Sprite Tombol")]
    public Sprite spriteIdle;
    public Sprite spriteHover;
    public Sprite spriteClick;

    [Header("Animasi Kertas Diremukkan")]
    public bool useCrumbleAnimation = true; // <-- TAMBAHKAN BARIS INI
    [Tooltip("Masukkan 6 frame sprite animasi remuk secara berurutan")]
    public Sprite[] crumbleFrames = new Sprite[6];
    [Tooltip("Durasi jeda per frame (0.045 detik x 6 frame = 0.27 detik total)")]
    public float crumbleFrameDelay = 0.045f;
    public ParticleSystem crumbleParticle;

    [Header("Navigasi & Aksi Setelah Remuk")]
    public MenuSlider menuSlider;
    [Tooltip("Aksi setelah partikel meledak (misal: buka panel Settings/Credits atau pindah Scene)")]
    public UnityEvent onCrumbleComplete;

    [Header("Kertas Keterangan Kanan Bawah")]
    public NoteSlider noteSlider;
    public Sprite noteSprite;

    [Header("Pengaturan Skala Hover")]
    public float skalaHover = 1.12f;
    public float kecepatanTransisi = 12f;

    public bool IsCrumpled { get; private set; } = false;

    private Image imageTombol;
    private RectTransform rectTransform;
    private UIWiggle wiggleScript;

    private Vector3 skalaAwal;
    private Vector3 skalaTarget;
    private bool isHovering = false;
    private bool isCrumbling = false;

    void Awake()
    {
        imageTombol = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
        wiggleScript = GetComponent<UIWiggle>();

        skalaAwal = rectTransform.localScale;
        skalaTarget = skalaAwal;

        if (spriteIdle != null)
        {
            imageTombol.sprite = spriteIdle;
        }
    }

    void Update()
    {
        if (isCrumbling || IsCrumpled) return;

        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            skalaTarget,
            Time.deltaTime * kecepatanTransisi
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isCrumbling || IsCrumpled) return;

        isHovering = true;
        skalaTarget = skalaAwal * skalaHover;

        if (spriteHover != null) imageTombol.sprite = spriteHover;
        if (wiggleScript != null) wiggleScript.sedangHover = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperHover);
        }

        if (noteSlider != null && noteSprite != null)
        {
            noteSlider.ShowNote(noteSprite);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isCrumbling || IsCrumpled) return;

        isHovering = false;
        skalaTarget = skalaAwal;

        if (spriteIdle != null) imageTombol.sprite = spriteIdle;
        if (wiggleScript != null) wiggleScript.sedangHover = false;

        if (noteSlider != null)
        {
            noteSlider.HideNote();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isCrumbling || IsCrumpled) return;

        if (spriteClick != null) imageTombol.sprite = spriteClick;
        skalaTarget = skalaAwal * (skalaHover * 0.95f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isCrumbling || IsCrumpled) return;

        if (isHovering)
        {
            if (useCrumbleAnimation)
            {
                StartCoroutine(PlayCrumbleSequence());
            }
            else
            {
                // <-- TAMBAHAN: Langsung eksekusi tanpa remuk & tanpa partikel
                if (spriteHover != null) imageTombol.sprite = spriteHover;
                skalaTarget = skalaAwal * skalaHover;

                if (noteSlider != null) noteSlider.HideNote();
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlaySFX(SfxID.UI_PaperCrumbleClick);
                }

                onCrumbleComplete?.Invoke();
            }
        }
        else
        {
            if (spriteIdle != null) imageTombol.sprite = spriteIdle;
            skalaTarget = skalaAwal;
        }
    }

    private IEnumerator PlayCrumbleSequence()
    {
        isCrumbling = true;

        // Kunci wiggle & kembalikan ukuran normal agar animasi remuk rapi
        if (wiggleScript != null) wiggleScript.sedangHover = true;
        rectTransform.localScale = skalaAwal;

        // Turunkan note paper kanan bawah
        if (noteSlider != null) noteSlider.HideNote();

        // Putar suara kertas diremukkan
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperCrumbleClick);
        }

        // Putar 6 frame animasi remuk satu per satu
        if (crumbleFrames != null && crumbleFrames.Length > 0)
        {
            for (int i = 0; i < crumbleFrames.Length; i++)
            {
                if (crumbleFrames[i] != null)
                {
                    imageTombol.sprite = crumbleFrames[i];
                }
                yield return new WaitForSeconds(crumbleFrameDelay);
            }
        }

        // Sembunyikan gambar tombol yang sudah hancur
        imageTombol.enabled = false;
        IsCrumpled = true;
        isCrumbling = false;

        // Ledakkan particle burst 1 kali di posisi tombol
        if (crumbleParticle != null)
        {
            crumbleParticle.transform.position = rectTransform.position;
            crumbleParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            crumbleParticle.Play();
        }

        // Tarik semua UI lain ke kiri layar (kecuali tombol ini)
        if (menuSlider != null)
        {
            menuSlider.SlideOutAllExcept(rectTransform);
        }

        // Jalankan aksi tambahan (buka panel Settings / Credits / Start Game)
        onCrumbleComplete?.Invoke();
    }

    // Dipanggil otomatis oleh MenuSlider saat SlideInAll()
    public void ResetButton()
    {
        isCrumbling = false;
        IsCrumpled = false;
        isHovering = false;

        imageTombol.enabled = true;
        if (spriteIdle != null) imageTombol.sprite = spriteIdle;
        rectTransform.localScale = skalaAwal;
        skalaTarget = skalaAwal;

        if (wiggleScript != null) wiggleScript.sedangHover = false;
    }
}