using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

[RequireComponent(typeof(RectTransform))]
public class DodgeButton : MonoBehaviour, IPointerEnterHandler
{
    [Header("Pengaturan Gerak Menghindar")]
    [Tooltip("Jarak lompatan tombol dalam satuan piksel UI")]
    public float dodgeDistance = 260f;
    [Tooltip("Durasi gerakan meluncur cepat (detik)")]
    public float dodgeDuration = 0.14f;
    [Tooltip("Jarak aman minimal dari pinggir layar (piksel)")]
    public float screenMargin = 80f;

    [Header("Audio (Opsional)")]
    public bool playSlideSfx = true;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private Vector2 initialAnchoredPos;
    private bool isDodging = false;
    private Coroutine moveCoroutine;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = rectTransform.parent as RectTransform;
        initialAnchoredPos = rectTransform.anchoredPosition;
    }

    void OnEnable()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        rectTransform.anchoredPosition = initialAnchoredPos;
        isDodging = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDodging) return;

        if (playSlideSfx && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
        }

        Vector2 targetPos = FindValidRandomPosition();

        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(DodgeRoutine(targetPos));
    }

    private Vector2 FindValidRandomPosition()
    {
        Vector2 currentPos = rectTransform.anchoredPosition;

        if (parentRect == null) return currentPos;

        float halfParentW = parentRect.rect.width * 0.5f;
        float halfParentH = parentRect.rect.height * 0.5f;
        float halfBtnW = rectTransform.rect.width * rectTransform.localScale.x * 0.5f;
        float halfBtnH = rectTransform.rect.height * rectTransform.localScale.y * 0.5f;

        float minX = -halfParentW + halfBtnW + screenMargin;
        float maxX = halfParentW - halfBtnW - screenMargin;
        float minY = -halfParentH + halfBtnH + screenMargin;
        float maxY = halfParentH - halfBtnH - screenMargin;

        for (int i = 0; i < 25; i++)
        {
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(randomAngle), Mathf.Sin(randomAngle));
            Vector2 candidate = currentPos + dir * dodgeDistance;

            if (candidate.x >= minX && candidate.x <= maxX &&
                candidate.y >= minY && candidate.y <= maxY)
            {
                return candidate;
            }
        }

        Vector2 toCenter = (-currentPos).normalized;
        Vector2 fallback = currentPos + toCenter * dodgeDistance;
        fallback.x = Mathf.Clamp(fallback.x, minX, maxX);
        fallback.y = Mathf.Clamp(fallback.y, minY, maxY);
        return fallback;
    }

    private IEnumerator DodgeRoutine(Vector2 targetPos)
    {
        isDodging = true;
        Vector2 startPos = rectTransform.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < dodgeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dodgeDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPos, easedT);
            yield return null;
        }

        rectTransform.anchoredPosition = targetPos;
        isDodging = false;
    }
}