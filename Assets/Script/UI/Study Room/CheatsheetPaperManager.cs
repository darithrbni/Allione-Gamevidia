using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CheatsheetPaperManager : MonoBehaviour
{
    [Header("Daftar 5 Slot Kertas di Meja")]
    public List<CheatsheetPaperSlot> paperSlots = new List<CheatsheetPaperSlot>();

    [Header("Urutan Horizontal Saat Mengecil (Kanan ke Kiri)")]
    public List<CheatsheetPaperSlot> horizontalOrderPriority = new List<CheatsheetPaperSlot>();

    [Header("Sprite State Kertas")]
    public Sprite paperIdleSprite;
    public Sprite paperHoverSprite;
    public Sprite paperOpenSprite;
    public Sprite paperIdleTypedSprite;
    public Sprite paperHoverTypedSprite;

    [Header("Interaksi Meja (Klik Luar untuk Close)")]
    public Button deskBackgroundButton;

    [Header("UI Kertas Open (Mengikuti Posisi & Skala Panel di Scene)")]
    public RectTransform openPaperContainer;
    public Image openPaperImage;
    public TMP_InputField noteInputField;
    public TMP_Text paperTitleText;
    public Button closePaperButton;

    [Header("Pengaturan Posisi Barisan Bawah Kanan & Animasi")]
    public float minimizedScale = 0.6f;
    public float edgeMargin = 35f;
    public float minimizedGapX = 16f;
    [Range(0.1f, 1f)]
    public float openPaperStartScaleFactor = 0.6f;
    public float transitionDuration = 0.35f;
    public float firstOpenDuration = 0.35f;
    public float swapTransitionDuration = 0.28f;

    private CheatsheetPaperSlot activePaperSlot;
    private Coroutine openPaperRoutine;
    private Image movingPaperGhost;
    private Vector2 targetOpenPaperPos;
    private Vector3 targetOpenPaperScale;

    void Start()
    {
        for (int i = 0; i < paperSlots.Count; i++)
        {
            if (paperSlots[i] != null)
            {
                paperSlots[i].Initialize(this, i);
            }
        }

        if (deskBackgroundButton != null)
        {
            deskBackgroundButton.onClick.AddListener(CloseActivePaper);
        }

        if (closePaperButton != null)
        {
            closePaperButton.onClick.AddListener(CloseActivePaper);
        }

        if (noteInputField != null)
        {
            noteInputField.lineType = TMP_InputField.LineType.MultiLineNewline;
            noteInputField.onValueChanged.AddListener(OnNoteInputChanged);
        }

        if (openPaperContainer != null)
        {
            targetOpenPaperPos = openPaperContainer.anchoredPosition;
            targetOpenPaperScale = openPaperContainer.localScale;
            openPaperContainer.gameObject.SetActive(false);
            CreateMovingPaperGhost();
        }
    }

    private void CreateMovingPaperGhost()
    {
        GameObject ghostObj = new GameObject("MovingPaperGhost", typeof(RectTransform), typeof(Image));
        ghostObj.transform.SetParent(openPaperContainer.parent, false);
        ghostObj.transform.SetSiblingIndex(openPaperContainer.GetSiblingIndex());

        movingPaperGhost = ghostObj.GetComponent<Image>();
        movingPaperGhost.raycastTarget = false;
        movingPaperGhost.preserveAspect = true;
        ghostObj.SetActive(false);
    }

    public void OpenPaper(CheatsheetPaperSlot targetSlot)
    {
        if (targetSlot == null) return;
        if (activePaperSlot == targetSlot) return;

        bool wasAlreadyOpen = activePaperSlot != null;
        CheatsheetPaperSlot previousPaperSlot = activePaperSlot;

        Vector2 clickedSlotStartPos = targetSlot.RectTransform.anchoredPosition;
        float clickedSlotStartScale = targetSlot.RectTransform.localScale.x;
        Vector2 clickedSlotSize = targetSlot.RectTransform.sizeDelta;
        Quaternion clickedSlotStartRot = targetSlot.RectTransform.localRotation;

        activePaperSlot = targetSlot;
        activePaperSlot.SetOpenHiddenState(true);

        if (openPaperRoutine != null)
        {
            StopCoroutine(openPaperRoutine);
            openPaperRoutine = null;
        }

        if (!wasAlreadyOpen)
        {
            ApplyOpenPaperContent();

            if (openPaperContainer != null)
            {
                openPaperContainer.anchoredPosition = targetOpenPaperPos;
                openPaperContainer.gameObject.SetActive(true);
                openPaperRoutine = StartCoroutine(PopOpenPaperRoutine());
            }

            ArrangeOtherPapersHorizontally(transitionDuration);
            FocusNoteInput();
        }
        else
        {
            if (openPaperContainer != null)
            {
                openPaperContainer.gameObject.SetActive(false);
            }

            previousPaperSlot.SetOpenHiddenState(false);
            previousPaperSlot.SnapTo(targetOpenPaperPos, targetOpenPaperScale.x, Quaternion.identity);

            ArrangeOtherPapersHorizontally(swapTransitionDuration);

            openPaperRoutine = StartCoroutine(SwapToOpenPaperRoutine(
                activePaperSlot,
                clickedSlotStartPos,
                clickedSlotStartScale,
                clickedSlotSize,
                clickedSlotStartRot
            ));
        }
    }

    public void CloseActivePaper()
    {
        if (activePaperSlot == null) return;

        if (openPaperRoutine != null)
        {
            StopCoroutine(openPaperRoutine);
            openPaperRoutine = null;
        }

        if (movingPaperGhost != null)
        {
            movingPaperGhost.gameObject.SetActive(false);
        }

        if (noteInputField != null)
        {
            noteInputField.DeactivateInputField();
        }

        if (openPaperContainer != null)
        {
            openPaperContainer.gameObject.SetActive(false);
        }

        activePaperSlot.SnapTo(targetOpenPaperPos, targetOpenPaperScale.x, Quaternion.identity);
        activePaperSlot.SetOpenHiddenState(false);
        activePaperSlot = null;

        for (int i = 0; i < paperSlots.Count; i++)
        {
            if (paperSlots[i] != null)
            {
                paperSlots[i].AnimateToInitial(transitionDuration);
            }
        }
    }

    private void OnNoteInputChanged(string currentText)
    {
        if (activePaperSlot == null) return;

        int index = activePaperSlot.paperIndex;
        CheatsheetSessionData.SetNote(index, currentText);
        activePaperSlot.UpdateTypedStatus(currentText.Length > 0);
    }

    private void ApplyOpenPaperContent()
    {
        if (activePaperSlot == null) return;

        if (openPaperImage != null)
        {
            Sprite targetOpenSprite = paperOpenSprite != null ? paperOpenSprite : paperIdleSprite;
            if (targetOpenSprite != null)
            {
                openPaperImage.sprite = targetOpenSprite;
            }
        }

        if (paperTitleText != null)
        {
            paperTitleText.text = $"Cheatsheet #{activePaperSlot.paperIndex + 1}";
        }

        if (noteInputField != null)
        {
            string savedNote = CheatsheetSessionData.GetNote(activePaperSlot.paperIndex);
            noteInputField.SetTextWithoutNotify(savedNote);
        }
    }

    private void FocusNoteInput()
    {
        if (noteInputField == null) return;
        noteInputField.ActivateInputField();
        noteInputField.caretPosition = noteInputField.text.Length;
    }

    private void ArrangeOtherPapersHorizontally(float duration)
    {
        List<CheatsheetPaperSlot> orderedList = GetOrderedPaperList();
        float rightEdgeX = 960f - edgeMargin;
        float bottomEdgeY = -540f + edgeMargin;

        for (int i = 0; i < orderedList.Count; i++)
        {
            CheatsheetPaperSlot slot = orderedList[i];
            if (slot == null || slot == activePaperSlot) continue;

            float scaledWidth = slot.RectTransform.rect.width * minimizedScale;
            float scaledHeight = slot.RectTransform.rect.height * minimizedScale;

            float targetX = rightEdgeX - (scaledWidth * 0.5f);
            float targetY = bottomEdgeY + (scaledHeight * 0.5f);

            slot.AnimateTo(new Vector2(targetX, targetY), minimizedScale, Quaternion.identity, duration);
            rightEdgeX -= (scaledWidth + minimizedGapX);
        }
    }

    private List<CheatsheetPaperSlot> GetOrderedPaperList()
    {
        List<CheatsheetPaperSlot> result = new List<CheatsheetPaperSlot>();

        for (int i = 0; i < horizontalOrderPriority.Count; i++)
        {
            CheatsheetPaperSlot slot = horizontalOrderPriority[i];
            if (slot != null && paperSlots.Contains(slot) && !result.Contains(slot))
            {
                result.Add(slot);
            }
        }

        for (int i = 0; i < paperSlots.Count; i++)
        {
            CheatsheetPaperSlot slot = paperSlots[i];
            if (slot != null && !result.Contains(slot))
            {
                result.Add(slot);
            }
        }

        return result;
    }

    private IEnumerator SwapToOpenPaperRoutine(CheatsheetPaperSlot incomingSlot, Vector2 startPos, float startScale, Vector2 baseSize, Quaternion startRot)
    {
        if (movingPaperGhost != null && openPaperContainer != null)
        {
            RectTransform ghostRect = movingPaperGhost.rectTransform;
            ghostRect.sizeDelta = openPaperContainer.rect.size;
            ghostRect.anchoredPosition = startPos;

            Vector2 targetSize = openPaperContainer.rect.size;
            float initialRatioX = targetSize.x > 0f ? (baseSize.x * startScale) / targetSize.x : startScale;
            float initialRatioY = targetSize.y > 0f ? (baseSize.y * startScale) / targetSize.y : startScale;
            Vector3 ghostStartScale = new Vector3(initialRatioX, initialRatioY, 1f);

            ghostRect.localScale = ghostStartScale;
            ghostRect.localRotation = startRot;

            movingPaperGhost.sprite = paperOpenSprite != null
                ? paperOpenSprite
                : incomingSlot.GetCurrentIdleSprite();
            movingPaperGhost.gameObject.SetActive(true);

            float elapsed = 0f;

            while (elapsed < swapTransitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / swapTransitionDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                ghostRect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetOpenPaperPos, eased);
                ghostRect.localScale = Vector3.LerpUnclamped(ghostStartScale, targetOpenPaperScale, eased);
                ghostRect.localRotation = Quaternion.SlerpUnclamped(startRot, Quaternion.identity, eased);
                yield return null;
            }

            movingPaperGhost.gameObject.SetActive(false);
        }

        ApplyOpenPaperContent();

        if (openPaperContainer != null)
        {
            openPaperContainer.anchoredPosition = targetOpenPaperPos;
            openPaperContainer.localScale = targetOpenPaperScale;
            openPaperContainer.gameObject.SetActive(true);
        }

        FocusNoteInput();
        openPaperRoutine = null;
    }

    private IEnumerator PopOpenPaperRoutine()
    {
        Vector3 startScale = targetOpenPaperScale * openPaperStartScaleFactor;
        Vector3 endScale = targetOpenPaperScale;
        float elapsed = 0f;

        openPaperContainer.localScale = startScale;

        while (elapsed < firstOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / firstOpenDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            openPaperContainer.localScale = Vector3.LerpUnclamped(startScale, endScale, eased);
            yield return null;
        }

        openPaperContainer.localScale = endScale;
        openPaperRoutine = null;
    }
}