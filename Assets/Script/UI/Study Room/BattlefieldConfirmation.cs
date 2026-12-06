using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class BattlefieldConfirmation : MonoBehaviour
{
    [System.Serializable]
    public class AnimatedImageButton
    {
        public Button button;
        public Image targetImage;
        public Sprite[] idleFrames;
        public Sprite[] hoverFrames;

        [HideInInspector] public bool isHovered;
    }

    [Header("Tujuan Scene Gameplay")]
    public string gameplaySceneName = "Gameplay";

    [Header("Referensi Pop-up & Overlay")]
    public GameObject confirmationGroup;
    public Button overlayCloseButton;
    public Image overlayImage;
    public RectTransform popupCardRect;

    [Header("Tombol-Tombol 2-Frame")]
    public AnimatedImageButton headToBattlefieldBtn;
    public AnimatedImageButton yesReadyBtn;
    public AnimatedImageButton prepareMoreBtn;

    [Header("Animasi Geser Idle (Head To The Battlefield)")]
    public float swayDistance = 14f;
    public float moveLeftDuration = 0.5f;
    public float moveRightDuration = 1.0f;

    [Header("Animasi Keluar/Masuk Tombol Saat Pop-up")]
    public float slideOutOffsetX = 500f;
    public float buttonSlideDuration = 0.22f;

    [Header("Pengaturan Animasi Umum")]
    public float frameInterval = 0.2f;
    public float popupAnimDuration = 0.22f;
    [Range(0f, 1f)] public float overlayTargetAlpha = 0.65f;

    private Coroutine popupRoutine;
    private Coroutine buttonSlideRoutine;
    private RectTransform headBtnRect;
    private Vector2 headBtnInitialPos;

    private bool isOpen;
    private bool isLoadingScene;
    private int animFrameIndex;
    private float animTimer;
    private float swayTimer;

    void Awake()
    {
        if (headToBattlefieldBtn != null && headToBattlefieldBtn.button != null)
        {
            headBtnRect = headToBattlefieldBtn.button.GetComponent<RectTransform>();
            if (headBtnRect != null)
            {
                headBtnInitialPos = headBtnRect.anchoredPosition;
            }
        }

        if (confirmationGroup != null)
        {
            confirmationGroup.SetActive(false);
        }

        if (overlayImage != null)
        {
            Color c = overlayImage.color;
            c.a = 0f;
            overlayImage.color = c;
        }
    }

    void Start()
    {
        SetupButton(headToBattlefieldBtn, OpenConfirmation);
        SetupButton(yesReadyBtn, ConfirmStartGameplay);
        SetupButton(prepareMoreBtn, CloseConfirmation);

        if (overlayCloseButton != null)
        {
            overlayCloseButton.onClick.AddListener(CloseConfirmation);
        }

        RefreshAllButtonSprites();
    }

    void Update()
    {
        animTimer += Time.unscaledDeltaTime;
        if (animTimer >= frameInterval)
        {
            animTimer -= frameInterval;
            animFrameIndex = (animFrameIndex + 1) % 2;
            RefreshAllButtonSprites();
        }

        UpdateHeadButtonSway();
    }

    private void UpdateHeadButtonSway()
    {
        if (headBtnRect == null || isOpen || isLoadingScene || buttonSlideRoutine != null) return;

        float leftDur = Mathf.Max(0.05f, moveLeftDuration);
        float rightDur = Mathf.Max(0.05f, moveRightDuration);
        float cycleDuration = leftDur + rightDur;

        swayTimer = (swayTimer + Time.unscaledDeltaTime) % cycleDuration;

        float offsetX;
        if (swayTimer < leftDur)
        {
            float t = swayTimer / leftDur;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            offsetX = Mathf.Lerp(0f, -swayDistance, eased);
        }
        else
        {
            float t = (swayTimer - leftDur) / rightDur;
            float eased = Mathf.SmoothStep(0f, 1f, t);
            offsetX = Mathf.Lerp(-swayDistance, 0f, eased);
        }

        headBtnRect.anchoredPosition = headBtnInitialPos + new Vector2(offsetX, 0f);
    }

    public void OpenConfirmation()
    {
        if (isOpen || isLoadingScene) return;
        isOpen = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
        }

        if (buttonSlideRoutine != null) StopCoroutine(buttonSlideRoutine);
        buttonSlideRoutine = StartCoroutine(SlideHeadButton(true));

        if (popupRoutine != null) StopCoroutine(popupRoutine);
        popupRoutine = StartCoroutine(AnimatePopup(true));
    }

    public void CloseConfirmation()
    {
        if (!isOpen || isLoadingScene) return;
        isOpen = false;
        swayTimer = 0f;

        ResetHoverStates();

        if (buttonSlideRoutine != null) StopCoroutine(buttonSlideRoutine);
        buttonSlideRoutine = StartCoroutine(SlideHeadButton(false));

        if (popupRoutine != null) StopCoroutine(popupRoutine);
        popupRoutine = StartCoroutine(AnimatePopup(false));
    }

    public void ConfirmStartGameplay()
    {
        if (isLoadingScene) return;
        isLoadingScene = true;

        SetButtonsInteractable(false);

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadSceneWithTransition(gameplaySceneName);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameplaySceneName);
        }
    }

    private IEnumerator SlideHeadButton(bool slideOut)
    {
        if (headBtnRect == null)
        {
            buttonSlideRoutine = null;
            yield break;
        }

        Vector2 startPos = headBtnRect.anchoredPosition;
        Vector2 endPos = slideOut
            ? headBtnInitialPos + new Vector2(slideOutOffsetX, 0f)
            : headBtnInitialPos;

        float elapsed = 0f;
        while (elapsed < buttonSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / buttonSlideDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            headBtnRect.anchoredPosition = Vector2.Lerp(startPos, endPos, easedT);
            yield return null;
        }

        headBtnRect.anchoredPosition = endPos;
        buttonSlideRoutine = null;
    }

    private IEnumerator AnimatePopup(bool show)
    {
        if (show && confirmationGroup != null)
        {
            confirmationGroup.SetActive(true);
        }

        float startAlpha = overlayImage != null ? overlayImage.color.a : 0f;
        float endAlpha = show ? overlayTargetAlpha : 0f;

        Vector3 startScale = show ? Vector3.one * 0.85f : Vector3.one;
        Vector3 endScale = show ? Vector3.one : Vector3.one * 0.85f;

        if (popupCardRect != null) popupCardRect.localScale = startScale;

        float elapsed = 0f;
        while (elapsed < popupAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / popupAnimDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            if (overlayImage != null)
            {
                Color c = overlayImage.color;
                c.a = Mathf.Lerp(startAlpha, endAlpha, easedT);
                overlayImage.color = c;
            }

            if (popupCardRect != null)
            {
                popupCardRect.localScale = Vector3.Lerp(startScale, endScale, easedT);
            }

            yield return null;
        }

        if (overlayImage != null)
        {
            Color c = overlayImage.color;
            c.a = endAlpha;
            overlayImage.color = c;
        }

        if (popupCardRect != null)
        {
            popupCardRect.localScale = endScale;
        }

        if (!show && confirmationGroup != null)
        {
            confirmationGroup.SetActive(false);
        }
    }

    private void SetupButton(AnimatedImageButton btnData, UnityEngine.Events.UnityAction onClickAction)
    {
        if (btnData == null || btnData.button == null) return;

        btnData.button.onClick.AddListener(onClickAction);

        EventTrigger trigger = btnData.button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btnData.button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener(_ =>
        {
            btnData.isHovered = true;
            RefreshSingleButtonSprite(btnData);
        });
        trigger.triggers.Add(enterEntry);

        EventTrigger.Entry exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener(_ =>
        {
            btnData.isHovered = false;
            RefreshSingleButtonSprite(btnData);
        });
        trigger.triggers.Add(exitEntry);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (headToBattlefieldBtn?.button != null) headToBattlefieldBtn.button.interactable = interactable;
        if (yesReadyBtn?.button != null) yesReadyBtn.button.interactable = interactable;
        if (prepareMoreBtn?.button != null) prepareMoreBtn.button.interactable = interactable;
        if (overlayCloseButton != null) overlayCloseButton.interactable = interactable;
    }

    private void ResetHoverStates()
    {
        if (headToBattlefieldBtn != null) headToBattlefieldBtn.isHovered = false;
        if (yesReadyBtn != null) yesReadyBtn.isHovered = false;
        if (prepareMoreBtn != null) prepareMoreBtn.isHovered = false;
        RefreshAllButtonSprites();
    }

    private void RefreshAllButtonSprites()
    {
        RefreshSingleButtonSprite(headToBattlefieldBtn);
        RefreshSingleButtonSprite(yesReadyBtn);
        RefreshSingleButtonSprite(prepareMoreBtn);
    }

    private void RefreshSingleButtonSprite(AnimatedImageButton btnData)
    {
        if (btnData == null || btnData.targetImage == null) return;

        Sprite[] frames = (btnData.isHovered && btnData.hoverFrames != null && btnData.hoverFrames.Length > 0)
            ? btnData.hoverFrames
            : btnData.idleFrames;

        if (frames == null || frames.Length == 0) return;

        int idx = animFrameIndex % frames.Length;
        if (frames[idx] != null)
        {
            btnData.targetImage.sprite = frames[idx];
        }
    }
}