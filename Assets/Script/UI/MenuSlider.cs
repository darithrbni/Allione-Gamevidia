using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public enum SlideOrderMode
{
    FIFO, // Masuk: 0 -> Akhir | Keluar: 0 -> Akhir (Queue)
    LIFO  // Masuk: 0 -> Akhir | Keluar: Akhir -> 0 (Stack)
}

public class MenuSlider : MonoBehaviour
{
    [Header("Urutan Elemen UI (Atas ke Bawah = Urutan Muncul)")]
    public List<RectTransform> uiElements = new List<RectTransform>();

    [Header("Mode Urutan Slide Out")]
    [Tooltip("FIFO: Keluar dari urutan pertama | LIFO: Keluar terbalik dari urutan terakhir")]
    public SlideOrderMode slideOutOrder = SlideOrderMode.FIFO;

    [Header("Pengaturan Posisi Offscreen")]
    [Tooltip("Main Menu (kiri): X = -800, Y = 0 | Sub-Menu (atas): X = 0, Y = 800")]
    public Vector2 offscreenOffset = new Vector2(-800f, 0f);

    [Header("Kecepatan Masuk (Slide In)")]
    public float slideInDuration = 0.35f;
    public float slideInDelay = 0.08f;

    [Header("Kecepatan Keluar (Slide Out)")]
    public float slideOutDuration = 0.22f;
    public float slideOutDelay = 0.04f;

    [Header("Opsi Otomatis")]
    public bool playSlideInOnStart = true;

    private List<Vector2> shownPositions = new List<Vector2>();
    private List<Vector2> hiddenPositions = new List<Vector2>();
    private Coroutine activeSequence;
    private bool isInitialized = false;

    void Awake()
    {
        InitializePositions();
    }

    private void InitializePositions()
    {
        if (isInitialized) return;

        shownPositions.Clear();
        hiddenPositions.Clear();

        foreach (RectTransform item in uiElements)
        {
            if (item != null)
            {
                Vector2 originalPos = item.anchoredPosition;
                shownPositions.Add(originalPos);

                Vector2 hiddenPos = originalPos + offscreenOffset;
                hiddenPositions.Add(hiddenPos);

                item.anchoredPosition = hiddenPos;
            }
            else
            {
                shownPositions.Add(Vector2.zero);
                hiddenPositions.Add(Vector2.zero);
            }
        }

        isInitialized = true;
    }

    void Start()
    {
        if (playSlideInOnStart)
        {
            SlideInAll();
        }
    }

    public void LockAllInteractions()
    {
        for (int i = 0; i < uiElements.Count; i++)
        {
            if (uiElements[i] == null) continue;

            UIHoverEffect btnEffect = uiElements[i].GetComponent<UIHoverEffect>();
            if (btnEffect != null)
            {
                btnEffect.SetSlidingState(true);
            }
        }
    }

    public void UnlockAllInteractions()
    {
        for (int i = 0; i < uiElements.Count; i++)
        {
            if (uiElements[i] == null) continue;

            UIHoverEffect btnEffect = uiElements[i].GetComponent<UIHoverEffect>();
            if (btnEffect != null)
            {
                btnEffect.SetSlidingState(false);
            }
        }
    }

    public void SlideInAll()
    {
        SlideInAllWithCallback(null);
    }

    public void SlideInAllWithCallback(UnityAction onComplete)
    {
        if (!isInitialized) InitializePositions();

        // Buka kunci global untuk layar baru yang akan masuk
        UIHoverEffect.IsGlobalUIActionLocked = false;

        for (int i = 0; i < uiElements.Count; i++)
        {
            if (uiElements[i] == null) continue;

            UIHoverEffect btnEffect = uiElements[i].GetComponent<UIHoverEffect>();
            if (btnEffect != null)
            {
                btnEffect.SetSlidingState(true);

                if (btnEffect.IsCrumpled)
                {
                    btnEffect.ResetButton();
                    uiElements[i].anchoredPosition = hiddenPositions[i];
                }
            }
        }

        if (activeSequence != null) StopCoroutine(activeSequence);
        activeSequence = StartCoroutine(AnimateSequence(true, null, onComplete));
    }

    public void SlideOutAll()
    {
        SlideOutAllExcept(null, null);
    }

    public void SlideOutAllExcept(RectTransform excludedElement, UnityAction onComplete = null)
    {
        if (!isInitialized) InitializePositions();

        LockAllInteractions();

        if (activeSequence != null) StopCoroutine(activeSequence);
        activeSequence = StartCoroutine(AnimateSequence(false, excludedElement, onComplete));
    }

    private IEnumerator AnimateSequence(bool isSlidingIn, RectTransform excludedElement, UnityAction onComplete)
    {
        float duration = isSlidingIn ? slideInDuration : slideOutDuration;
        float delay = isSlidingIn ? slideInDelay : slideOutDelay;

        bool reverseOrder = !isSlidingIn && slideOutOrder == SlideOrderMode.LIFO;

        for (int step = 0; step < uiElements.Count; step++)
        {
            int i = reverseOrder ? (uiElements.Count - 1 - step) : step;

            RectTransform item = uiElements[i];
            if (item == null) continue;

            if (!isSlidingIn && item == excludedElement) continue;

            Vector2 targetPos = isSlidingIn ? shownPositions[i] : hiddenPositions[i];

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
            }

            StartCoroutine(MoveSingleElement(item, targetPos, duration, isSlidingIn));
            yield return new WaitForSeconds(delay);
        }

        yield return new WaitForSeconds(duration);
        onComplete?.Invoke();
    }

    private IEnumerator MoveSingleElement(RectTransform item, Vector2 targetPos, float duration, bool unlockHoverOnFinish)
    {
        Vector2 startPos = item.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            item.anchoredPosition = Vector2.Lerp(startPos, targetPos, easedT);
            yield return null;
        }

        item.anchoredPosition = targetPos;

        if (unlockHoverOnFinish)
        {
            UIHoverEffect btnEffect = item.GetComponent<UIHoverEffect>();
            if (btnEffect != null)
            {
                btnEffect.SetSlidingState(false);
            }
        }
    }
}