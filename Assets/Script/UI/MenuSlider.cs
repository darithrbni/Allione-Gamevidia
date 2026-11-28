using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MenuSlider : MonoBehaviour
{
    [Header("Urutan Elemen UI (Atas ke Bawah = Urutan Muncul)")]
    [Tooltip("Masukkan berurutan: New Game -> Settings -> Credits -> Exit -> Judul Game")]
    public List<RectTransform> uiElements = new List<RectTransform>();

    [Header("Pengaturan Posisi & Kecepatan")]
    [Tooltip("Jarak geser ke luar kiri layar (negatif)")]
    public float offscreenOffsetX = -800f;
    [Tooltip("Durasi meluncur per satu elemen (detik)")]
    public float slideDuration = 0.35f;
    [Tooltip("Jeda waktu antar elemen berikutnya (detik)")]
    public float delayBetweenItems = 0.08f;

    [Header("Opsi Otomatis")]
    public bool playSlideInOnStart = true;

    private List<Vector2> shownPositions = new List<Vector2>();
    private List<Vector2> hiddenPositions = new List<Vector2>();
    private Coroutine activeSequence;

    void Awake()
    {
        shownPositions.Clear();
        hiddenPositions.Clear();

        foreach (RectTransform item in uiElements)
        {
            if (item != null)
            {
                Vector2 originalPos = item.anchoredPosition;
                shownPositions.Add(originalPos);

                Vector2 hiddenPos = new Vector2(originalPos.x + offscreenOffsetX, originalPos.y);
                hiddenPositions.Add(hiddenPos);

                item.anchoredPosition = hiddenPos;
            }
            else
            {
                shownPositions.Add(Vector2.zero);
                hiddenPositions.Add(Vector2.zero);
            }
        }
    }

    void Start()
    {
        if (playSlideInOnStart)
        {
            SlideInAll();
        }
    }

    // Panggil fungsi ini untuk memunculkan semua UI dari kiri layar
    public void SlideInAll()
    {
        // Pulihkan tombol yang sempat diremukkan sebelum masuk kembali
        for (int i = 0; i < uiElements.Count; i++)
        {
            if (uiElements[i] == null) continue;

            UIHoverEffect btnEffect = uiElements[i].GetComponent<UIHoverEffect>();
            if (btnEffect != null && btnEffect.IsCrumpled)
            {
                btnEffect.ResetButton();
                uiElements[i].anchoredPosition = hiddenPositions[i];
            }
        }

        if (activeSequence != null) StopCoroutine(activeSequence);
        activeSequence = StartCoroutine(AnimateSequence(true, null));
    }

    // Panggil fungsi ini untuk menarik semua UI tanpa pengecualian
    public void SlideOutAll()
    {
        SlideOutAllExcept(null);
    }

    // Dipanggil oleh tombol yang baru saja diremukkan agar dirinya dilewati
    public void SlideOutAllExcept(RectTransform excludedElement)
    {
        if (activeSequence != null) StopCoroutine(activeSequence);
        activeSequence = StartCoroutine(AnimateSequence(false, excludedElement));
    }

    private IEnumerator AnimateSequence(bool isSlidingIn, RectTransform excludedElement)
    {
        for (int i = 0; i < uiElements.Count; i++)
        {
            RectTransform item = uiElements[i];
            if (item == null) continue;

            // Lewati tombol yang sudah hancur diremukkan
            if (!isSlidingIn && item == excludedElement) continue;

            Vector2 targetPos = isSlidingIn ? shownPositions[i] : hiddenPositions[i];

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
            }

            StartCoroutine(MoveSingleElement(item, targetPos, slideDuration));

            yield return new WaitForSeconds(delayBetweenItems);
        }
    }

    private IEnumerator MoveSingleElement(RectTransform item, Vector2 targetPos, float duration)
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
    }
}