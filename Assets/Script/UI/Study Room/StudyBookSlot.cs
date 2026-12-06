using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class StudyBookSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public StudyBookData bookData;
    public Image bookImage;

    private RectTransform rectTransform;
    private StudyBookManager manager;
    private Vector2 initialAnchoredPos;
    private Vector3 initialScale;
    private Quaternion initialRotation;
    private Coroutine moveCoroutine;
    private bool isHovered;
    private bool isCurrentlyOpen;

    public RectTransform RectTransform => rectTransform;

    public void Initialize(StudyBookManager bookManager)
    {
        manager = bookManager;
        rectTransform = GetComponent<RectTransform>();

        if (bookImage == null)
        {
            bookImage = GetComponent<Image>();
        }

        initialAnchoredPos = rectTransform.anchoredPosition;
        initialScale = rectTransform.localScale;
        initialRotation = rectTransform.localRotation;
        ApplyVisualState();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isCurrentlyOpen) return;
        isHovered = true;
        ApplyVisualState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        ApplyVisualState();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null)
        {
            manager.OpenBook(this);
        }
    }

    public void SetOpenHiddenState(bool hidden)
    {
        isCurrentlyOpen = hidden;
        isHovered = false;

        if (bookImage != null)
        {
            bookImage.enabled = !hidden;
            bookImage.raycastTarget = !hidden;
        }

        if (!hidden)
        {
            ApplyVisualState();
        }
    }

    public void SnapTo(Vector2 targetPos, float targetUniformScale, Quaternion targetRotation)
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }

        rectTransform.anchoredPosition = targetPos;
        rectTransform.localScale = Vector3.one * targetUniformScale;
        rectTransform.localRotation = targetRotation;
    }

    public void AnimateTo(Vector2 targetPos, float targetUniformScale, Quaternion targetRotation, float duration)
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveAndScaleRoutine(targetPos, Vector3.one * targetUniformScale, targetRotation, duration));
    }

    public void AnimateToInitial(float duration)
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveAndScaleRoutine(initialAnchoredPos, initialScale, initialRotation, duration));
    }

    public void SnapToInitial()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }

        rectTransform.anchoredPosition = initialAnchoredPos;
        rectTransform.localScale = initialScale;
        rectTransform.localRotation = initialRotation;
    }

    private void ApplyVisualState()
    {
        if (bookImage == null || bookData == null || isCurrentlyOpen) return;

        if (isHovered && bookData.hoverSprite != null)
        {
            bookImage.sprite = bookData.hoverSprite;
        }
        else if (bookData.closedSprite != null)
        {
            bookImage.sprite = bookData.closedSprite;
        }
    }

    private IEnumerator MoveAndScaleRoutine(Vector2 targetPos, Vector3 targetScale, Quaternion targetRot, float duration)
    {
        Vector2 startPos = rectTransform.anchoredPosition;
        Vector3 startScale = rectTransform.localScale;
        Quaternion startRot = rectTransform.localRotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, eased);
            rectTransform.localScale = Vector3.LerpUnclamped(startScale, targetScale, eased);
            rectTransform.localRotation = Quaternion.SlerpUnclamped(startRot, targetRot, eased);
            yield return null;
        }

        rectTransform.anchoredPosition = targetPos;
        rectTransform.localScale = targetScale;
        rectTransform.localRotation = targetRot;
        moveCoroutine = null;
    }
}