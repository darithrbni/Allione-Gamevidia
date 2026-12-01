using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public enum PanelEntryDirection
{
    TopLeft,      // Kiri Atas
    TopRight,     // Kanan Atas
    BottomRight,  // Kanan Bawah
    BottomLeft    // Kiri Bawah
}

public class ComicStripController : MonoBehaviour
{
    [System.Serializable]
    public class ComicPanelItem
    {
        public CanvasGroup panelGroup;
        public PanelEntryDirection entryDirection = PanelEntryDirection.TopLeft;

        [Tooltip("Sudut kemiringan awal saat dilempar dari luar layar (derajat)")]
        public float startTiltAngle = 18f;

        [HideInInspector] public Vector2 targetAnchoredPos;
        [HideInInspector] public float targetZRotation;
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

    [Header("Pengaturan Lemparan Kertas (iTween)")]
    public float throwDuration = 0.45f;
    public Vector2 offscreenOffset = new Vector2(1400f, 950f);
    public iTween.EaseType throwEaseType = iTween.EaseType.easeOutCubic;
    public float pageEndFadeOutDuration = 0.35f;

    [Header("Event Setelah Komik Selesai")]
    public UnityEvent onComicFinished;

    private int currentPageIndex = 0;
    private int currentPanelIndex = -1;
    private bool isAnimating = false;
    private bool isComicActive = false;

    // Variabel state untuk callback string iTween
    private ComicPanelItem activeThrowItem;
    private RectTransform activeThrowRect;
    private Vector2 activeStartPos;
    private Vector2 activeEndPos;
    private float activeStartAngle;
    private float activeEndAngle;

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
                    item.targetZRotation = rt.localEulerAngles.z;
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
                ResetPanelOffscreen(item);
            }
        }

        AdvanceComic();
    }

    private void ResetPanelOffscreen(ComicPanelItem item)
    {
        if (item == null || item.panelGroup == null) return;

        RectTransform rt = item.panelGroup.GetComponent<RectTransform>();
        rt.anchoredPosition = item.targetAnchoredPos + GetDirectionOffset(item.entryDirection);
        rt.localEulerAngles = new Vector3(0f, 0f, GetStartAngle(item));
        item.panelGroup.alpha = 0f;
    }

    private Vector2 GetDirectionOffset(PanelEntryDirection dir)
    {
        switch (dir)
        {
            case PanelEntryDirection.TopLeft:
                return new Vector2(-offscreenOffset.x, offscreenOffset.y);
            case PanelEntryDirection.TopRight:
                return new Vector2(offscreenOffset.x, offscreenOffset.y);
            case PanelEntryDirection.BottomRight:
                return new Vector2(offscreenOffset.x, -offscreenOffset.y);
            case PanelEntryDirection.BottomLeft:
                return new Vector2(-offscreenOffset.x, -offscreenOffset.y);
            default:
                return Vector2.zero;
        }
    }

    private float GetStartAngle(ComicPanelItem item)
    {
        float sign = (item.entryDirection == PanelEntryDirection.TopLeft || item.entryDirection == PanelEntryDirection.BottomRight) ? 1f : -1f;
        return item.targetZRotation + (item.startTiltAngle * sign);
    }

    void Update()
    {
        if (!isComicActive || isAnimating) return;
        if (UIHoverEffect.IsGlobalUIActionLocked) return;

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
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
            AnimatePanelThrow(activePage.panels[currentPanelIndex]);
        }
        else if (currentPageIndex + 1 < pages.Count)
        {
            StartCoroutine(SwitchToNextPageRoutine());
        }
        else
        {
            StartFinishComicFadeOut();
        }
    }

    private void AnimatePanelThrow(ComicPanelItem item)
    {
        if (item == null || item.panelGroup == null) return;

        isAnimating = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
        }

        activeThrowItem = item;
        activeThrowRect = item.panelGroup.GetComponent<RectTransform>();
        activeStartPos = activeThrowRect.anchoredPosition;
        activeEndPos = item.targetAnchoredPos;
        activeStartAngle = GetStartAngle(item);
        activeEndAngle = item.targetZRotation;

        iTween.ValueTo(gameObject, iTween.Hash(
            "from", 0f,
            "to", 1f,
            "time", throwDuration,
            "easetype", throwEaseType,
            "onupdate", "OnPanelThrowUpdate",
            "oncomplete", "OnPanelThrowComplete"
        ));
    }

    private void OnPanelThrowUpdate(float t)
    {
        if (activeThrowRect == null || activeThrowItem == null) return;

        activeThrowRect.anchoredPosition = Vector2.LerpUnclamped(activeStartPos, activeEndPos, t);
        activeThrowRect.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(activeStartAngle, activeEndAngle, t));
        activeThrowItem.panelGroup.alpha = Mathf.Clamp01(t * 2.5f);
    }

    private void OnPanelThrowComplete()
    {
        if (activeThrowRect != null && activeThrowItem != null)
        {
            activeThrowRect.anchoredPosition = activeEndPos;
            activeThrowRect.localEulerAngles = new Vector3(0f, 0f, activeEndAngle);
            activeThrowItem.panelGroup.alpha = 1f;
        }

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
            AnimatePanelThrow(nextPage.panels[0]);
        }

        yield break;
    }

    private void StartFinishComicFadeOut()
    {
        isAnimating = true;
        isComicActive = false;

        if (comicPhaseGroup != null)
        {
            iTween.ValueTo(gameObject, iTween.Hash(
                "from", comicPhaseGroup.alpha,
                "to", 0f,
                "time", pageEndFadeOutDuration,
                "easetype", iTween.EaseType.easeOutQuad,
                "onupdate", "OnComicFadeOutUpdate",
                "oncomplete", "OnComicFadeOutComplete"
            ));
        }
        else
        {
            isAnimating = false;
            onComicFinished?.Invoke();
        }
    }

    private void OnComicFadeOutUpdate(float alpha)
    {
        if (comicPhaseGroup != null)
        {
            comicPhaseGroup.alpha = alpha;
        }
    }

    private void OnComicFadeOutComplete()
    {
        if (comicPhaseGroup != null)
        {
            comicPhaseGroup.alpha = 0f;
            comicPhaseGroup.gameObject.SetActive(false);
        }

        isAnimating = false;
        onComicFinished?.Invoke();
    }
}