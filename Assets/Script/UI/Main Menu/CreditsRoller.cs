using UnityEngine;
using UnityEngine.EventSystems;

public class CreditsRoller : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Referensi UI Credits")]
    public RectTransform viewportRect;
    public RectTransform creditsImageRect;

    [Header("Pengaturan Posisi Awal & Kecepatan")]
    [Range(0f, 0.5f)]
    public float startOffsetRatio = 0.25f;
    public float autoScrollSpeed = 65f;
    public float dragMultiplier = 1f;
    public bool loopWhenFinished = false;

    private bool isPlaying;
    private bool isDragging;
    private float minY;
    private float maxY;
    private bool boundsInitialized;

    void Awake()
    {
        StopAndResetCredits();
    }

    public void StartCredits()
    {
        StopAndResetCredits();
        isPlaying = true;
    }

    public void StopAndResetCredits()
    {
        isPlaying = false;
        isDragging = false;

        if (creditsImageRect == null) return;

        CalculateBounds();
        Vector2 pos = creditsImageRect.anchoredPosition;
        pos.y = minY;
        creditsImageRect.anchoredPosition = pos;
    }

    private void CalculateBounds()
    {
        if (creditsImageRect == null) return;

        float viewportHeight = viewportRect != null ? viewportRect.rect.height : 1080f;
        float contentHeight = creditsImageRect.rect.height;

        minY = -viewportHeight * startOffsetRatio;
        maxY = Mathf.Max(minY, contentHeight - viewportHeight);
        boundsInitialized = true;
    }

    void Update()
    {
        if (!isPlaying || creditsImageRect == null) return;
        if (!boundsInitialized) CalculateBounds();

        Vector2 pos = creditsImageRect.anchoredPosition;

        if (!isDragging)
        {
            pos.y += autoScrollSpeed * Time.unscaledDeltaTime;
        }

        if (loopWhenFinished && pos.y > maxY)
        {
            pos.y = minY;
        }
        else
        {
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
        }

        creditsImageRect.anchoredPosition = pos;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isPlaying) return;
        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isPlaying || creditsImageRect == null) return;

        float deltaY = eventData.delta.y * dragMultiplier;
        Vector2 pos = creditsImageRect.anchoredPosition;
        pos.y = Mathf.Clamp(pos.y + deltaY, minY, maxY);
        creditsImageRect.anchoredPosition = pos;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPlaying) return;
        isDragging = false;
    }
}