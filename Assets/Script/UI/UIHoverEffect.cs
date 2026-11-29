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
            if (!isCrumbling && !IsCrumpled && spriteIdle != null)
            {
                imageTombol.sprite = spriteIdle;
            }
            if (wiggleScript != null) wiggleScript.sedangHover = false;
            if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
            if (noteSlider != null) noteSlider.HideNote();
        }
        else
        {
            if (!IsGlobalUIActionLocked && !isCrumbling && !IsCrumpled &&
                RectTransformUtility.RectangleContainsScreenPoint(rectTransform, Input.mousePosition, Camera.main))
            {
                TriggerHoverEnter();
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (IsGlobalUIActionLocked || isSliding || isCrumbling || IsCrumpled) return;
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
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperHover);
        }

        if (noteSlider != null && noteSprite != null)
        {
            noteSlider.ShowNote(noteSprite);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isSliding || isCrumbling || IsCrumpled) return;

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
        if (IsGlobalUIActionLocked || isSliding || isCrumbling || IsCrumpled) return;

        if (spriteClick != null) imageTombol.sprite = spriteClick;
        skalaTarget = skalaAwal * (skalaHover * 0.95f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (IsGlobalUIActionLocked || isSliding || isCrumbling || IsCrumpled) return;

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
                if (spriteIdle != null) imageTombol.sprite = spriteIdle;
                skalaTarget = skalaAwal;
                isHovering = false;
                if (wiggleScript != null) wiggleScript.sedangHover = false;
                if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();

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
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperCrumbleClick);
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
        isHovering = false;

        imageTombol.enabled = true;
        if (spriteIdle != null) imageTombol.sprite = spriteIdle;
        rectTransform.localScale = skalaAwal;
        skalaTarget = skalaAwal;

        if (wiggleScript != null) wiggleScript.sedangHover = false;
        if (uiLoopScript != null) uiLoopScript.ResumeCurrentFrame();
    }
}