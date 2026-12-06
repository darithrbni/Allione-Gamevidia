using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StudyBookManager : MonoBehaviour
{
    [Header("Daftar 4 Slot Buku di Meja")]
    public List<StudyBookSlot> bookSlots = new List<StudyBookSlot>();

    [Header("Urutan Horizontal Saat Mengecil (Kiri ke Kanan)")]
    public List<StudyBookSlot> horizontalOrderPriority = new List<StudyBookSlot>();

    [Header("Interaksi Meja (Klik Luar untuk Close)")]
    public Button deskBackgroundButton;

    [Header("UI Buku Open (Mengikuti Posisi Panel di Scene)")]
    public RectTransform openBookContainer;
    public Image openBookImage;
    public TMP_Text leftPageContentText;
    public TMP_Text rightPageContentText;
    public TMP_Text leftPageNumberText;
    public TMP_Text rightPageNumberText;
    public TMP_Text spreadIndicatorText;
    public Button prevSpreadButton;
    public Button nextSpreadButton;
    public Button closeBookButton;

    [Header("Pengaturan Posisi Barisan Bawah & Animasi")]
    public float minimizedScale = 0.45f;
    public float edgeMargin = 35f;
    public float minimizedGapX = 16f;
    [Range(0.1f, 1f)]
    public float openBookStartScaleFactor = 0.75f;
    public float transitionDuration = 0.35f;
    public float firstOpenDuration = 0.4f;
    public float closeOpenBookDuration = 0.15f;
    public float swapTransitionDuration = 0.3f;
    public float swapIncomingDelay = 0.05f;

    private StudyBookSlot activeBookSlot;
    private int currentSpreadIndex;
    private Coroutine openBookRoutine;
    private Image movingBookGhost;
    private Vector2 targetOpenBookPos;
    private Vector3 targetOpenBookScale;
    private bool isTransitioning;

    void Start()
    {
        for (int i = 0; i < bookSlots.Count; i++)
        {
            if (bookSlots[i] != null)
            {
                bookSlots[i].Initialize(this);
            }
        }

        if (deskBackgroundButton != null)
        {
            deskBackgroundButton.onClick.AddListener(CloseActiveBook);
        }

        if (prevSpreadButton != null)
        {
            prevSpreadButton.onClick.AddListener(PreviousSpread);
        }

        if (nextSpreadButton != null)
        {
            nextSpreadButton.onClick.AddListener(NextSpread);
        }

        if (closeBookButton != null)
        {
            closeBookButton.onClick.AddListener(CloseActiveBook);
        }

        if (openBookContainer != null)
        {
            targetOpenBookPos = openBookContainer.anchoredPosition;
            targetOpenBookScale = openBookContainer.localScale;
            openBookContainer.gameObject.SetActive(false);
            CreateMovingBookGhost();
        }
    }

    private void CreateMovingBookGhost()
    {
        GameObject ghostObj = new GameObject("MovingBookGhost", typeof(RectTransform), typeof(Image));
        ghostObj.transform.SetParent(openBookContainer.parent, false);
        ghostObj.transform.SetSiblingIndex(openBookContainer.GetSiblingIndex());

        movingBookGhost = ghostObj.GetComponent<Image>();
        movingBookGhost.raycastTarget = false;
        movingBookGhost.preserveAspect = true;
        ghostObj.SetActive(false);
    }

    public void OpenBook(StudyBookSlot targetSlot)
    {
        if (targetSlot == null || targetSlot.bookData == null) return;
        if (isTransitioning) return;
        if (activeBookSlot == targetSlot) return;

        bool wasAlreadyOpen = activeBookSlot != null;
        StudyBookSlot previousBookSlot = activeBookSlot;

        activeBookSlot = targetSlot;
        currentSpreadIndex = 0;

        if (openBookRoutine != null)
        {
            StopCoroutine(openBookRoutine);
            openBookRoutine = null;
        }

        if (!wasAlreadyOpen)
        {
            activeBookSlot.SetOpenHiddenState(true);

            if (openBookImage != null && activeBookSlot.bookData.openSprite != null)
            {
                openBookImage.sprite = activeBookSlot.bookData.openSprite;
            }

            RefreshSpreadContent();

            if (openBookContainer != null)
            {
                openBookContainer.anchoredPosition = targetOpenBookPos;
                openBookContainer.gameObject.SetActive(true);
                openBookRoutine = StartCoroutine(PopOpenBookRoutine());
            }

            ArrangeOtherBooksHorizontally(transitionDuration);
        }
        else
        {
            openBookRoutine = StartCoroutine(SwapToOpenBookRoutine(
                previousBookSlot,
                activeBookSlot
            ));
        }
    }

    public void CloseActiveBook()
    {
        if (activeBookSlot == null) return;

        if (openBookRoutine != null)
        {
            StopCoroutine(openBookRoutine);
            openBookRoutine = null;
        }

        isTransitioning = false;

        if (movingBookGhost != null)
        {
            movingBookGhost.gameObject.SetActive(false);
        }

        if (openBookContainer != null)
        {
            openBookContainer.gameObject.SetActive(false);
        }

        activeBookSlot.SnapTo(targetOpenBookPos, targetOpenBookScale.x, Quaternion.identity);
        activeBookSlot.SetOpenHiddenState(false);
        activeBookSlot = null;

        for (int i = 0; i < bookSlots.Count; i++)
        {
            if (bookSlots[i] != null)
            {
                bookSlots[i].AnimateToInitial(transitionDuration);
            }
        }
    }

    public void NextSpread()
    {
        if (activeBookSlot == null || activeBookSlot.bookData == null) return;

        int totalSpreads = activeBookSlot.bookData.spreads.Count;
        if (currentSpreadIndex < totalSpreads - 1)
        {
            currentSpreadIndex++;
            RefreshSpreadContent();
        }
    }

    public void PreviousSpread()
    {
        if (activeBookSlot == null || activeBookSlot.bookData == null) return;

        if (currentSpreadIndex > 0)
        {
            currentSpreadIndex--;
            RefreshSpreadContent();
        }
    }

    private void ArrangeOtherBooksHorizontally(float duration)
    {
        List<StudyBookSlot> orderedList = GetOrderedBookList();
        List<StudyBookSlot> minimizedBooks = new List<StudyBookSlot>();
        float totalWidth = 0f;

        for (int i = 0; i < orderedList.Count; i++)
        {
            StudyBookSlot slot = orderedList[i];
            if (slot == null || slot == activeBookSlot) continue;

            minimizedBooks.Add(slot);
            totalWidth += slot.RectTransform.rect.width * minimizedScale;
        }

        if (minimizedBooks.Count == 0) return;

        totalWidth += minimizedGapX * (minimizedBooks.Count - 1);

        float centerX = openBookContainer != null ? targetOpenBookPos.x : (-960f + edgeMargin + totalWidth * 0.5f);
        float leftEdgeX = centerX - (totalWidth * 0.5f);
        float bottomEdgeY = -540f + edgeMargin;

        for (int i = 0; i < minimizedBooks.Count; i++)
        {
            StudyBookSlot slot = minimizedBooks[i];
            float scaledWidth = slot.RectTransform.rect.width * minimizedScale;
            float scaledHeight = slot.RectTransform.rect.height * minimizedScale;

            float targetX = leftEdgeX + (scaledWidth * 0.5f);
            float targetY = bottomEdgeY + (scaledHeight * 0.5f);

            slot.AnimateTo(new Vector2(targetX, targetY), minimizedScale, Quaternion.identity, duration);
            leftEdgeX += (scaledWidth + minimizedGapX);
        }
    }

    private List<StudyBookSlot> GetOrderedBookList()
    {
        List<StudyBookSlot> result = new List<StudyBookSlot>();

        for (int i = 0; i < horizontalOrderPriority.Count; i++)
        {
            StudyBookSlot slot = horizontalOrderPriority[i];
            if (slot != null && bookSlots.Contains(slot) && !result.Contains(slot))
            {
                result.Add(slot);
            }
        }

        for (int i = 0; i < bookSlots.Count; i++)
        {
            StudyBookSlot slot = bookSlots[i];
            if (slot != null && !result.Contains(slot))
            {
                result.Add(slot);
            }
        }

        return result;
    }

    private void RefreshSpreadContent()
    {
        if (activeBookSlot == null || activeBookSlot.bookData == null) return;

        List<BookSpread> spreads = activeBookSlot.bookData.spreads;
        int totalSpreads = spreads.Count;
        bool hasValidSpread = totalSpreads > 0 && currentSpreadIndex >= 0 && currentSpreadIndex < totalSpreads;

        if (leftPageContentText != null)
        {
            leftPageContentText.text = hasValidSpread ? spreads[currentSpreadIndex].leftPage : string.Empty;
        }

        if (rightPageContentText != null)
        {
            rightPageContentText.text = hasValidSpread ? spreads[currentSpreadIndex].rightPage : string.Empty;
        }

        int leftPageNumber = (currentSpreadIndex * 2) + 1;
        int rightPageNumber = (currentSpreadIndex * 2) + 2;

        if (leftPageNumberText != null)
        {
            leftPageNumberText.text = hasValidSpread ? leftPageNumber.ToString() : string.Empty;
        }

        if (rightPageNumberText != null)
        {
            rightPageNumberText.text = hasValidSpread ? rightPageNumber.ToString() : string.Empty;
        }

        if (spreadIndicatorText != null)
        {
            spreadIndicatorText.text = totalSpreads > 0 ? $"{currentSpreadIndex + 1} / {totalSpreads}" : "0 / 0";
        }

        if (prevSpreadButton != null)
        {
            prevSpreadButton.gameObject.SetActive(currentSpreadIndex > 0);
        }

        if (nextSpreadButton != null)
        {
            nextSpreadButton.gameObject.SetActive(currentSpreadIndex < totalSpreads - 1);
        }
    }

    private IEnumerator SwapToOpenBookRoutine(StudyBookSlot previousSlot, StudyBookSlot incomingSlot)
    {
        isTransitioning = true;

        if (openBookContainer != null && openBookContainer.gameObject.activeSelf)
        {
            Vector3 shrinkStartScale = openBookContainer.localScale;
            Vector3 shrinkEndScale = targetOpenBookScale * openBookStartScaleFactor;
            float shrinkElapsed = 0f;

            while (shrinkElapsed < closeOpenBookDuration)
            {
                shrinkElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(shrinkElapsed / closeOpenBookDuration);
                float eased = t * t;
                openBookContainer.localScale = Vector3.LerpUnclamped(shrinkStartScale, shrinkEndScale, eased);
                yield return null;
            }

            openBookContainer.gameObject.SetActive(false);
            openBookContainer.localScale = targetOpenBookScale;
        }

        if (previousSlot != null)
        {
            previousSlot.SetOpenHiddenState(false);
            previousSlot.SnapTo(targetOpenBookPos, targetOpenBookScale.x * openBookStartScaleFactor, Quaternion.identity);
        }

        ArrangeOtherBooksHorizontally(swapTransitionDuration);

        if (swapIncomingDelay > 0f)
        {
            yield return new WaitForSeconds(swapIncomingDelay);
        }

        Vector2 incomingStartPos = incomingSlot.RectTransform.anchoredPosition;
        float incomingStartScale = incomingSlot.RectTransform.localScale.x;
        Quaternion incomingStartRot = incomingSlot.RectTransform.localRotation;

        incomingSlot.SetOpenHiddenState(true);

        if (movingBookGhost != null && openBookContainer != null && incomingSlot.bookData != null)
        {
            RectTransform ghostRect = movingBookGhost.rectTransform;
            ghostRect.sizeDelta = openBookContainer.rect.size;
            ghostRect.anchoredPosition = incomingStartPos;
            ghostRect.localScale = Vector3.one * incomingStartScale;
            ghostRect.localRotation = incomingStartRot;

            movingBookGhost.sprite = incomingSlot.bookData.openSprite != null
                ? incomingSlot.bookData.openSprite
                : incomingSlot.bookData.closedSprite;
            movingBookGhost.gameObject.SetActive(true);

            float elapsed = 0f;
            while (elapsed < swapTransitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / swapTransitionDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                ghostRect.anchoredPosition = Vector2.LerpUnclamped(incomingStartPos, targetOpenBookPos, eased);
                ghostRect.localScale = Vector3.LerpUnclamped(Vector3.one * incomingStartScale, targetOpenBookScale, eased);
                ghostRect.localRotation = Quaternion.SlerpUnclamped(incomingStartRot, Quaternion.identity, eased);
                yield return null;
            }

            movingBookGhost.gameObject.SetActive(false);
        }

        if (openBookImage != null && incomingSlot.bookData != null && incomingSlot.bookData.openSprite != null)
        {
            openBookImage.sprite = incomingSlot.bookData.openSprite;
        }

        RefreshSpreadContent();

        if (openBookContainer != null)
        {
            openBookContainer.anchoredPosition = targetOpenBookPos;
            openBookContainer.localScale = targetOpenBookScale;
            openBookContainer.gameObject.SetActive(true);
        }

        isTransitioning = false;
        openBookRoutine = null;
    }

    private IEnumerator PopOpenBookRoutine()
    {
        isTransitioning = true;
        Vector3 startScale = targetOpenBookScale * openBookStartScaleFactor;
        Vector3 endScale = targetOpenBookScale;
        float elapsed = 0f;

        openBookContainer.localScale = startScale;

        while (elapsed < firstOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / firstOpenDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            openBookContainer.localScale = Vector3.LerpUnclamped(startScale, endScale, eased);
            yield return null;
        }

        openBookContainer.localScale = endScale;
        isTransitioning = false;
        openBookRoutine = null;
    }
}