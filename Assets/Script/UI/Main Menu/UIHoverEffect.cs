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
    [Tooltip("Opsional: Jika Use Crumble Animation dimatikan, tombol akan berubah ke gambar ini setelah diklik dan tetap terlihat")]
    public Sprite spriteConfirmed;

    [Header("Animasi Kertas Diremukkan")]
    public bool useCrumbleAnimation = true;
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

    [Header("Audio Tombol")]
    public SfxID hoverSfx = SfxID.UI_PaperHover;
    public SfxID clickSfx = SfxID.UI_PaperCrumbleClick;

    [Header("Opsi Popup / Overlay")]
    [Tooltip("Centang untuk tombol di dalam popup (misal: Nvm & Yes) agar tetap bisa ditekan saat layar belakang terkunci")]
    public bool bypassGlobalLock = false;

    // Kunci global agar tidak ada dua tombol yang bisa memicu aksi bersamaan
    public static bool IsGlobalUIActionLocked { get; set; } = false;

    public bool IsCrumpled { get; private set; } = false;
    [HideInInspector] public bool isSliding = false;

    private Image imageTombol;
    private RectTransform rectTransform;
    private UIWiggle wiggleScript;
    private UILoop uiLoopScript;

    private Vector3 skalaAwal;
    private Vector3 skalaTarget;
    private bool isHovering = false;
    private bool isCrumbling = false;
    private bool isConfirmed = false;

    void Awake()
    {
        Input.multiTouchEnabled = false;
        IsGlobalUIActionLocked = false;

        imageTombol = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
        wiggleScript = GetComponent<UIWiggle>();
        uiLoopScript = GetComponent<UILoop>();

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

    public void SetSlidingState(bool sliding)
    {
        isSliding = sliding;

        if (sliding)
        {
            isHovering = false;
            skalaTarget = skalaAwal;
            if (!isCrumbling && !IsCrumpled && !isConfirmed && spriteIdle != null)
            {
                imageTombol.sprite = spriteIdle;
            }
            if (wiggleScript != null) wiggleScript.sedangHover = false;
            if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
            if (noteSlider != null) noteSlider.HideNote();
        }
        else
        {
            if ((!bypassGlobalLock && IsGlobalUIActionLocked) || isCrumbling || IsCrumpled) return;

            if (RectTransformUtility.RectangleContainsScreenPoint(rectTransform, Input.mousePosition, Camera.main))
            {
                TriggerHoverEnter();
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if ((!bypassGlobalLock && IsGlobalUIActionLocked) || isSliding || isCrumbling || IsCrumpled) return;
        TriggerHoverEnter();
    }

    private void TriggerHoverEnter()
    {
        isHovering = true;
        skalaTarget = skalaAwal * skalaHover;

        if (uiLoopScript != null) uiLoopScript.isPaused = true;
        if (spriteHover != null) imageTombol.sprite = spriteHover;
        if (wiggleScript != null) wiggleScript.sedangHover = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(hoverSfx);
        }

        if (noteSlider != null && noteSprite != null)
        {
            noteSlider.ShowNote(noteSprite);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isSliding || isCrumbling || IsCrumpled || isConfirmed) return;

        isHovering = false;
        skalaTarget = skalaAwal;

        if (spriteIdle != null) imageTombol.sprite = spriteIdle;
        if (wiggleScript != null) wiggleScript.sedangHover = false;
        if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();

        if (noteSlider != null)
        {
            noteSlider.HideNote();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if ((!bypassGlobalLock && IsGlobalUIActionLocked) || isSliding || isCrumbling || IsCrumpled) return;

        if (spriteClick != null) imageTombol.sprite = spriteClick;
        skalaTarget = skalaAwal * (skalaHover * 0.95f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if ((!bypassGlobalLock && IsGlobalUIActionLocked) || isSliding || isCrumbling || IsCrumpled) return;

        if (isHovering)
        {
            // Langsung kunci seluruh tombol UI begitu 1 tombol valid dieksekusi
            IsGlobalUIActionLocked = true;
            if (menuSlider != null)
            {
                menuSlider.LockAllInteractions();
            }

            if (useCrumbleAnimation)
            {
                StartCoroutine(PlayCrumbleSequence());
            }
            else
            {
                skalaTarget = skalaAwal;
                isHovering = false;
                if (wiggleScript != null) wiggleScript.sedangHover = false;

                if (spriteConfirmed != null)
                {
                    isConfirmed = true;
                    imageTombol.sprite = spriteConfirmed;
                    if (uiLoopScript != null) uiLoopScript.isPaused = true;
                }
                else
                {
                    if (spriteIdle != null) imageTombol.sprite = spriteIdle;
                    if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
                }

                if (noteSlider != null) noteSlider.HideNote();
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlaySFX(clickSfx);
                }

                onCrumbleComplete?.Invoke();
            }
        }
        else
        {
            if (spriteIdle != null) imageTombol.sprite = spriteIdle;
            skalaTarget = skalaAwal;
            if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
        }
    }

    private IEnumerator PlayCrumbleSequence()
    {
        isCrumbling = true;

        if (wiggleScript != null) wiggleScript.sedangHover = true;
        if (uiLoopScript != null) uiLoopScript.isPaused = true;
        rectTransform.localScale = skalaAwal;

        if (noteSlider != null) noteSlider.HideNote();

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(clickSfx);
        }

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

        imageTombol.enabled = false;
        IsCrumpled = true;
        isCrumbling = false;

        if (crumbleParticle != null)
        {
            crumbleParticle.transform.position = rectTransform.position;
            crumbleParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            crumbleParticle.Play();
        }

        if (menuSlider != null)
        {
            menuSlider.SlideOutAllExcept(rectTransform);
        }

        onCrumbleComplete?.Invoke();
    }

    public void ResetButton()
    {
        isCrumbling = false;
        IsCrumpled = false;
        isConfirmed = false;
        isHovering = false;

        imageTombol.enabled = true;
        if (spriteIdle != null) imageTombol.sprite = spriteIdle;
        rectTransform.localScale = skalaAwal;
        skalaTarget = skalaAwal;

        if (wiggleScript != null) wiggleScript.sedangHover = false;
        if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
    }
}