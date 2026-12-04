using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public enum PanelEntryDirection
{
    Left,    // Slide dari kiri
    Right,   // Slide dari kanan
    Bottom   // Slide dari bawah
}

public class ComicStrip : MonoBehaviour
{
    [System.Serializable]
    public class ComicPanelItem
    {
        public CanvasGroup panelGroup;
        public PanelEntryDirection entryDirection = PanelEntryDirection.Left;

        [HideInInspector] public Vector2 targetAnchoredPos;
    }

    [System.Serializable]
    public class ComicPage
    {
        public GameObject pageContainer;
        public List<ComicPanelItem> panels = new List<ComicPanelItem>();
    }

    [Header("Container Utama Komik")]
    public CanvasGroup comicPhaseGroup;

    [Header("Daftar Halaman Komik (Halaman 1 & Halaman 2)")]
    public List<ComicPage> pages = new List<ComicPage>();

    [Header("Pengaturan Animasi Slide & Fade")]
    [Tooltip("Durasi animasi slide dan fade masuk setiap panel (detik)")]
    public float slideDuration = 0.55f;
    [Tooltip("Jarak awal panel di luar posisi aslinya sebelum slide masuk (piksel)")]
    public float slideOffset = 250f;
    [Tooltip("Kekuatan perlambatan di akhir (1 = linear, 3 = cubic, 5 = quint/kuat, 7 = sangat kuat)")]
    [Range(1f, 8f)] public float easeOutPower = 5f;
    [Tooltip("Durasi fade-out saat seluruh halaman komik selesai (detik)")]
    public float pageEndFadeOutDuration = 0.35f;

    [Header("Event Setelah Komik Selesai")]
    public UnityEvent onComicFinished;

    private int currentPageIndex = 0;
    private int currentPanelIndex = -1;
    private bool isAnimating = false;
    private bool isComicActive = false;
    public bool IsComicBusy => isComicActive || isAnimating;

    public bool IsComicActive => isComicActive;

    void Awake()
    {
        foreach (var page in pages)
        {
            foreach (var item in page.panels)
            {
                if (item.panelGroup != null)
                {
                    RectTransform rt = item.panelGroup.GetComponent<RectTransform>();
                    item.targetAnchoredPos = rt.anchoredPosition;
                    rt.localEulerAngles = Vector3.zero;
                }
            }
        }
    }

    void Start()
    {
        StartComic();
    }

    public void StartComic()
    {
        if (pages == null || pages.Count == 0) return;

        isComicActive = true;
        currentPageIndex = 0;
        currentPanelIndex = -1;

        if (comicPhaseGroup != null)
        {
            comicPhaseGroup.gameObject.SetActive(true);
            comicPhaseGroup.alpha = 1f;
        }

        for (int p = 0; p < pages.Count; p++)
        {
            if (pages[p].pageContainer != null)
            {
                pages[p].pageContainer.SetActive(p == 0);
            }

            foreach (var item in pages[p].panels)
            {
                ResetPanelHidden(item);
            }
        }

        AdvanceComic();
    }

    public void SkipComic()
    {
        if (!isComicActive) return;

        StopAllCoroutines();

        isAnimating = false;
        isComicActive = false;

        if (comicPhaseGroup != null)
        {
            comicPhaseGroup.alpha = 0f;
            comicPhaseGroup.gameObject.SetActive(false);
        }

        onComicFinished?.Invoke();
    }

    private void ResetPanelHidden(ComicPanelItem item)
    {
        if (item == null || item.panelGroup == null) return;

        RectTransform rt = item.panelGroup.GetComponent<RectTransform>();
        rt.anchoredPosition = item.targetAnchoredPos + GetDirectionOffset(item.entryDirection);
        rt.localEulerAngles = Vector3.zero;
        item.panelGroup.alpha = 0f;
    }

    private Vector2 GetDirectionOffset(PanelEntryDirection dir)
    {
        switch (dir)
        {
            case PanelEntryDirection.Left:
                return new Vector2(-Mathf.Abs(slideOffset), 0f);
            case PanelEntryDirection.Right:
                return new Vector2(Mathf.Abs(slideOffset), 0f);
            case PanelEntryDirection.Bottom:
                return new Vector2(0f, -Mathf.Abs(slideOffset));
            default:
                return Vector2.zero;
        }
    }

    void Update()
    {
        if (!isComicActive || isAnimating) return;
        if (UIHoverEffect.IsGlobalUIActionLocked) return;

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return))
        {
            AdvanceComic();
        }
    }

    public void AdvanceComic()
    {
        if (isAnimating || !isComicActive) return;

        ComicPage activePage = pages[currentPageIndex];
        int nextPanelIndex = currentPanelIndex + 1;

        if (nextPanelIndex < activePage.panels.Count)
        {
            currentPanelIndex = nextPanelIndex;
            StartCoroutine(AnimatePanelSlideRoutine(activePage.panels[currentPanelIndex]));
        }
        else if (currentPageIndex + 1 < pages.Count)
        {
            StartCoroutine(SwitchToNextPageRoutine());
        }
        else
        {
            StartCoroutine(FinishComicFadeOutRoutine());
        }
    }

    private IEnumerator AnimatePanelSlideRoutine(ComicPanelItem item)
    {
        if (item == null || item.panelGroup == null) yield break;

        isAnimating = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
        }

        RectTransform rt = item.panelGroup.GetComponent<RectTransform>();
        Vector2 startPos = item.targetAnchoredPos + GetDirectionOffset(item.entryDirection);
        Vector2 endPos = item.targetAnchoredPos;

        rt.anchoredPosition = startPos;
        rt.localEulerAngles = Vector3.zero;
        item.panelGroup.alpha = 0f;

        float duration = Mathf.Max(0.01f, slideDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Ease-out kuat: bergerak cepat di awal lalu mengerem panjang & halus di akhir
            float easedT = 1f - Mathf.Pow(1f - t, easeOutPower);

            rt.anchoredPosition = Vector2.Lerp(startPos, endPos, easedT);
            item.panelGroup.alpha = easedT;

            yield return null;
        }

        rt.anchoredPosition = endPos;
        rt.localEulerAngles = Vector3.zero;
        item.panelGroup.alpha = 1f;
        isAnimating = false;
    }

    private IEnumerator SwitchToNextPageRoutine()
    {
        isAnimating = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
        }

        if (pages[currentPageIndex].pageContainer != null)
        {
            pages[currentPageIndex].pageContainer.SetActive(false);
        }

        currentPageIndex++;
        currentPanelIndex = 0;

        ComicPage nextPage = pages[currentPageIndex];
        if (nextPage.pageContainer != null)
        {
            nextPage.pageContainer.SetActive(true);
        }

        isAnimating = false;

        if (nextPage.panels.Count > 0)
        {
            yield return StartCoroutine(AnimatePanelSlideRoutine(nextPage.panels[0]));
        }
    }

    private IEnumerator FinishComicFadeOutRoutine()
    {
        isAnimating = true;
        isComicActive = false;

        if (comicPhaseGroup != null)
        {
            float startAlpha = comicPhaseGroup.alpha;
            float duration = Mathf.Max(0.01f, pageEndFadeOutDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                comicPhaseGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                yield return null;
            }

            comicPhaseGroup.alpha = 0f;
            comicPhaseGroup.gameObject.SetActive(false);
        }

        isAnimating = false;
        onComicFinished?.Invoke();
    }
}