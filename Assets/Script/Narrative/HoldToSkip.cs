using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HoldToSkip : MonoBehaviour
{
    [Header("Referensi Script Fase")]
    public ComicStrip comicStrip;
    public VisualNovel visualNovel;

    [Header("UI Hold to Skip (Kanan Atas)")]
    public GameObject skipContainer;
    public TMP_Text skipPromptText;
    public Image radialFillRing;
    public float holdDuration = 3f;
    public float releaseDrainMultiplier = 2f;

    [Header("Pengaturan Teks & Kedip")]
    public string idleText = "Hold space to skip";
    public string holdingText = "Skipping...";
    public float blinkSpeed = 6f;
    [Range(0f, 1f)] public float minBlinkAlpha = 0.25f;

    private float currentHoldTime = 0f;
    private float blinkTimer = 0f;
    private bool requireKeyRelease = false;
    private bool isCurrentlyHolding = false;
    private bool hasFinishedAllPhases = false;

    void Start()
    {
        SetIdleTextState();

        if (radialFillRing != null)
        {
            radialFillRing.type = Image.Type.Filled;
            radialFillRing.fillMethod = Image.FillMethod.Radial360;
            radialFillRing.fillOrigin = (int)Image.Origin360.Top;
            radialFillRing.fillClockwise = true;
            radialFillRing.fillAmount = 0f;
        }
    }

    void Update()
    {
        if (hasFinishedAllPhases) return;
        if (UIHoverEffect.IsGlobalUIActionLocked) return;

        bool canSkipComic = comicStrip != null && comicStrip.IsComicActive;
        bool canSkipVN = visualNovel != null && visualNovel.IsDialogueActive;

        bool comicStillRunning = comicStrip != null && comicStrip.IsComicBusy;
        bool vnStillRunning = visualNovel != null && visualNovel.IsDialogueBusy;
        bool shouldShowSkipUI = comicStillRunning || vnStillRunning;

        if (skipContainer != null && skipContainer.activeSelf != shouldShowSkipUI)
        {
            skipContainer.SetActive(shouldShowSkipUI);
        }

        if (!canSkipComic && !canSkipVN)
        {
            if (requireKeyRelease && !Input.GetKey(KeyCode.Space))
            {
                requireKeyRelease = false;
            }
            SetIdleTextState();
            UpdateRingVisual();
            return;
        }

        if (requireKeyRelease)
        {
            if (!Input.GetKey(KeyCode.Space))
            {
                requireKeyRelease = false;
            }
            SetIdleTextState();
            UpdateRingVisual();
            return;
        }

        if (Input.GetKey(KeyCode.Space))
        {
            currentHoldTime += Time.deltaTime;
            UpdateHoldingTextState();

            if (currentHoldTime >= holdDuration)
            {
                currentHoldTime = 0f;
                requireKeyRelease = true;
                SetIdleTextState();
                UpdateRingVisual();
                TriggerSkip(canSkipComic, canSkipVN);
                return;
            }
        }
        else
        {
            SetIdleTextState();

            if (currentHoldTime > 0f)
            {
                currentHoldTime = Mathf.Max(0f, currentHoldTime - (Time.deltaTime * releaseDrainMultiplier));
            }
        }

        UpdateRingVisual();
    }

    private void TriggerSkip(bool canSkipComic, bool canSkipVN)
    {
        if (canSkipComic)
        {
            comicStrip.SkipComic();
        }
        else if (canSkipVN)
        {
            hasFinishedAllPhases = true;

            if (skipContainer != null)
            {
                skipContainer.SetActive(false);
            }

            visualNovel.SkipDialogue();
        }
    }

    private void UpdateHoldingTextState()
    {
        if (skipPromptText == null) return;

        if (!isCurrentlyHolding)
        {
            isCurrentlyHolding = true;
            blinkTimer = 0f;
            skipPromptText.text = holdingText;
        }

        blinkTimer += Time.deltaTime * blinkSpeed;
        float t = (Mathf.Cos(blinkTimer) + 1f) * 0.5f;
        Color c = skipPromptText.color;
        c.a = Mathf.Lerp(minBlinkAlpha, 1f, t);
        skipPromptText.color = c;
    }

    private void SetIdleTextState()
    {
        if (skipPromptText == null) return;

        if (isCurrentlyHolding || skipPromptText.text != idleText)
        {
            isCurrentlyHolding = false;
            blinkTimer = 0f;
            skipPromptText.text = idleText;
        }

        Color c = skipPromptText.color;
        if (!Mathf.Approximately(c.a, 1f))
        {
            c.a = 1f;
            skipPromptText.color = c;
        }
    }

    private void UpdateRingVisual()
    {
        if (radialFillRing != null)
        {
            radialFillRing.fillAmount = Mathf.Clamp01(currentHoldTime / holdDuration);
        }
    }
}