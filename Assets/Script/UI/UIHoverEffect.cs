using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Gambar Sprite Tombol")]
    public Sprite spriteIdle;
    public Sprite spriteHover;
    public Sprite spriteClick; // Opsional, isi jika punya versi klik

    [Header("Kertas Keterangan Kanan Bawah")]
    public NoteSlider noteSlider;
    public Sprite noteSprite;

    [Header("Pengaturan Skala Hover")]
    public float skalaHover = 1.12f; // Membesar 12% saat di-hover
    public float kecepatanTransisi = 12f;

    private Image imageTombol;
    private RectTransform rectTransform;
    private UIWiggle wiggleScript;

    private Vector3 skalaAwal;
    private Vector3 skalaTarget;
    private bool isHovering = false;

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
        // Transisi pembesaran/pengecilan ukuran secara halus
        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            skalaTarget,
            Time.deltaTime * kecepatanTransisi
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        skalaTarget = skalaAwal * skalaHover;

        if (spriteHover != null)
        {
            imageTombol.sprite = spriteHover;
        }

        if (wiggleScript != null)
        {
            wiggleScript.sedangHover = true;
        }

        // <-- TAMBAHAN: Putar SFX hover kertas
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperHover);
        }

        // Munculkan kertas dari bawah layar dengan PNG khusus tombol ini
        if (noteSlider != null && noteSprite != null)
        {
            noteSlider.ShowNote(noteSprite);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        skalaTarget = skalaAwal;

        if (spriteIdle != null)
        {
            imageTombol.sprite = spriteIdle;
        }

        if (wiggleScript != null)
        {
            wiggleScript.sedangHover = false;
        }

        // Turunkan kertas kembali ke bawah layar
        if (noteSlider != null)
        {
            noteSlider.HideNote();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (spriteClick != null)
        {
            imageTombol.sprite = spriteClick;
        }
        // Sedikit mengecil saat ditekan agar terasa seperti tombol fisik
        skalaTarget = skalaAwal * (skalaHover * 0.95f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isHovering)
        {
            if (spriteHover != null) imageTombol.sprite = spriteHover;
            skalaTarget = skalaAwal * skalaHover;

            // <-- TAMBAHAN: Putar SFX paper crumble saat klik dilepas
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperCrumbleClick);
            }
        }
        else
        {
            if (spriteIdle != null) imageTombol.sprite = spriteIdle;
            skalaTarget = skalaAwal;
        }
    }
}