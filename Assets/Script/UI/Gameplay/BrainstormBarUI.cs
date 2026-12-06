using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class BrainstormBarUI : MonoBehaviour
{
    [Header("Referensi UI Brainstorm")]
    public RectTransform barContainer;          // Objek HUD_BottomCenter_Brainstorm untuk animasi skala
    public Image imgBrainstormFillMask;         // Objek Fill_Mask_Container (Image [Filled -> Horizontal -> Left] + Mask)
    public Image imgFluid;                      // Objek Img_Rainbow_Fluid (2000 x 1000) di dalam Fill_Mask_Container
    public Image imgBrainstormBorder;           // Objek border luar bar
    public Image imgBrainstormStatus;           // Objek Image untuk tulisan status di tengah bar
    public TMP_Text txtPressSpaceHint;          // Teks "Press Space to start thinking" di atas bar

    [Header("Layer & Dimmer Bypass")]
    [Tooltip("Otomatis mengangkat Brainstorm Bar ke atas Dimmer saat Brainstorm aktif, lalu mengembalikannya setelah selesai.")]
    public bool bringToFrontOnActivate = true;
    [Tooltip("Sort Order yang dipakai saat aktif (harus lebih tinggi dari Sort Order Dimmer).")]
    public int activeSortOrder = 60;

    [Header("Sprite Cairan (Grey -> Rainbow)")]
    public Sprite greyFluidSprite;              // Gambar cairan abu-abu saat masih charging
    public Sprite rainbowFluidSprite;           // Gambar cairan pelangi setelah bar penuh (charged)

    [Header("Sprite Border Saat Rainbow Menyala")]
    [Tooltip("Sprite pengganti border (misal: Brainstorm Borderless) saat bar penuh & saat menguras")]
    public Sprite activeRainbowBorderSprite;

    [Header("Sprite Tulisan Status")]
    public Sprite chargingTextSprite;           // Gambar tulisan saat mengisi ("Gathering Thoughts...")
    public Sprite readyTextSprite;              // Gambar tulisan saat penuh ("BRAINSTORM!!")
    public bool setNativeSizeOnSwap = true;     // Otomatis sesuaikan ukuran Image agar tidak gepeng saat ganti sprite

    [Header("Pengaturan Pengisian & Durasi Aktif")]
    [Tooltip("Durasi waktu hingga bar penuh (detik)")]
    public float chargeDuration = 10f;
    [Tooltip("Durasi waktu bar menyusut sampai 0 setelah Spasi dilepas (detik)")]
    public float activeDuration = 10f;
    public bool autoCharge = true;

    [Header("Animasi Skala Manual (Penuh, Tahan Spasi & Kosong)")]
    [Tooltip("Skala puncak saat bar baru saja penuh, saat Spasi ditekan, & saat bar habis (misal 1.04 = membesar 4%)")]
    public float readyPeakScale = 1.04f;
    [Tooltip("Total durasi animasi membesar-mengecil satu kali (detik)")]
    public float popAnimDuration = 0.24f;
    [Tooltip("Kecepatan transisi skala saat menahan & melepas Spasi")]
    public float holdScaleSpeed = 18f;

    [Header("Pengaturan Teks Press Space Hint")]
    public string pressSpaceMessage = "Press Space to start thinking";
    [Tooltip("Waktu tunggu (detik) setelah bar penuh sebelum teks mulai muncul")]
    public float hintShowDelay = 0.5f;
    [Tooltip("Durasi fade-in awal saat teks pertama kali muncul (detik)")]
    public float hintFadeInDuration = 0.4f;
    public float hintFadeSpeed = 3.0f;
    [Range(0f, 1f)] public float hintMinAlpha = 0.2f;
    [Range(0f, 1f)] public float hintMaxAlpha = 1.0f;

    [Header("Gerakan Melingkar Cairan")]
    [Tooltip("Kecepatan putaran cairan (radian/detik) saat sedang mengisi")]
    public float chargingOrbitSpeed = 1.2f;
    [Tooltip("Kecepatan putaran cairan saat bar sudah penuh / aktif (BRAINSTORM!!)")]
    public float readyOrbitSpeed = 2.4f;
    [Tooltip("Seberapa jauh gerakan melingkar memakai sisa ruang gambar (0.1 - 0.95)")]
    [Range(0.1f, 0.95f)] public float safeOrbitMargin = 0.85f;

    [Header("Efek Kelap-Kelip Pelangi Saat Penuh")]
    [Tooltip("Kecepatan perubahan warna pelangi pada border (lebih kecil = lebih lambat)")]
    public float borderGlowSpeed = 0.45f;
    [Range(0f, 1f)] public float borderGlowSaturation = 0.5f;

    [Header("Kontrol Tes Aktivasi")]
    public KeyCode activateKey = KeyCode.Space;
    public UnityEvent onBrainstormActivated;
    public UnityEvent onBrainstormEnded;

    private float currentChargeTime = 0f;
    private float currentActiveTime = 0f;
    private float readyElapsedTime = 0f;
    private bool isReady = false;
    private bool isActive = false;
    private bool isHoldingActivateKey = false;
    private float orbitAngle = 0f;
    private Vector2 maxSafeRadius;
    private RectTransform fluidRect;
    private Vector3 defaultContainerScale = Vector3.one;
    private Color defaultBorderColor = Color.white;
    private Sprite defaultBorderSprite;

    // Referensi sorting untuk menembus Dimmer
    private Canvas overrideCanvas;
    private bool addedCanvasAtRuntime = false;
    private bool prevOverrideSorting = false;
    private int prevSortingOrder = 0;

    // State animasi skala manual
    private bool isPlayingSinglePulse = false;
    private float singlePulseTimer = 0f;
    private float singlePulseTargetMult = 1f;

    void Awake()
    {
        if (barContainer == null)
        {
            barContainer = GetComponent<RectTransform>();
        }
        if (barContainer != null)
        {
            defaultContainerScale = barContainer.localScale;
        }
        if (imgFluid != null)
        {
            fluidRect = imgFluid.rectTransform;
        }
        if (imgBrainstormBorder != null)
        {
            defaultBorderColor = imgBrainstormBorder.color;
            defaultBorderSprite = imgBrainstormBorder.sprite;
        }
        if (txtPressSpaceHint != null)
        {
            txtPressSpaceHint.text = pressSpaceMessage;
        }

        if (bringToFrontOnActivate && barContainer != null)
        {
            overrideCanvas = barContainer.GetComponent<Canvas>();
            if (overrideCanvas == null)
            {
                overrideCanvas = barContainer.gameObject.AddComponent<Canvas>();
                addedCanvasAtRuntime = true;
            }
            else
            {
                prevOverrideSorting = overrideCanvas.overrideSorting;
                prevSortingOrder = overrideCanvas.sortingOrder;
            }
        }
    }

    void Start()
    {
        CalculateSafeOrbitRadius();
        ResetCharge(false);
    }

    public void CalculateSafeOrbitRadius()
    {
        if (imgBrainstormFillMask == null || fluidRect == null) return;

        RectTransform maskRect = imgBrainstormFillMask.rectTransform;
        float halfDiffX = Mathf.Max(0f, (fluidRect.rect.width - maskRect.rect.width) * 0.5f);
        float halfDiffY = Mathf.Max(0f, (fluidRect.rect.height - maskRect.rect.height) * 0.5f);

        maxSafeRadius = new Vector2(halfDiffX * safeOrbitMargin, halfDiffY * safeOrbitMargin);
    }

    void Update()
    {
        AnimateCircularFluid();
        UpdateManualScale();

        if (isHoldingActivateKey)
        {
            AnimateSlowRainbowBorder();
            UpdatePressSpaceHintLifecycle();

            if (Input.GetKeyUp(activateKey))
            {
                isHoldingActivateKey = false;
                StartDrainingBrainstorm();
            }
            return;
        }

        if (isActive)
        {
            AnimateSlowRainbowBorder();

            if (activeDuration > 0f)
            {
                // Menggunakan unscaledDeltaTime agar kebal terhadap efek slow-motion ScientiaAbility
                currentActiveTime -= Time.unscaledDeltaTime;
                float remainingRatio = Mathf.Clamp01(currentActiveTime / activeDuration);

                if (imgBrainstormFillMask != null)
                {
                    imgBrainstormFillMask.fillAmount = remainingRatio;
                }

                if (remainingRatio <= 0f)
                {
                    SetFrontLayer(false);
                    onBrainstormEnded?.Invoke();
                    ResetCharge(true);
                }
            }
            else
            {
                SetFrontLayer(false);
                onBrainstormEnded?.Invoke();
                ResetCharge(true);
            }
        }
        else if (!isReady)
        {
            if (autoCharge && chargeDuration > 0f)
            {
                // Menggunakan unscaledDeltaTime agar pengisian juga konsisten dengan waktu nyata
                currentChargeTime += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(currentChargeTime / chargeDuration);

                if (imgBrainstormFillMask != null)
                {
                    imgBrainstormFillMask.fillAmount = ratio;
                }

                if (ratio >= 1f)
                {
                    SetReadyState();
                }
            }
        }
        else
        {
            AnimateSlowRainbowBorder();
            UpdatePressSpaceHintLifecycle();

            if (Input.GetKeyDown(activateKey))
            {
                BeginHoldBrainstorm();
            }
        }
    }

    private void SetFrontLayer(bool inFront)
    {
        if (!bringToFrontOnActivate || overrideCanvas == null) return;

        if (inFront)
        {
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = activeSortOrder;
        }
        else
        {
            if (addedCanvasAtRuntime)
            {
                overrideCanvas.overrideSorting = false;
            }
            else
            {
                overrideCanvas.overrideSorting = prevOverrideSorting;
                overrideCanvas.sortingOrder = prevSortingOrder;
            }
        }
    }

    private void UpdateManualScale()
    {
        if (barContainer == null) return;

        // Prioritas 1: Saat Spasi ditahan, tahan skala di readyPeakScale
        if (isHoldingActivateKey)
        {
            isPlayingSinglePulse = false;
            Vector3 targetHoldScale = defaultContainerScale * readyPeakScale;
            barContainer.localScale = Vector3.Lerp(barContainer.localScale, targetHoldScale, Time.unscaledDeltaTime * holdScaleSpeed);
            return;
        }

        // Prioritas 2: Animasi membesar-mengecil satu kali (saat penuh atau baru habis)
        if (isPlayingSinglePulse)
        {
            singlePulseTimer += Time.unscaledDeltaTime;
            float duration = Mathf.Max(0.01f, popAnimDuration);
            float t = Mathf.Clamp01(singlePulseTimer / duration);

            float wave = Mathf.Sin(t * Mathf.PI);
            float currentMult = Mathf.Lerp(1f, singlePulseTargetMult, wave);
            barContainer.localScale = defaultContainerScale * currentMult;

            if (t >= 1f)
            {
                isPlayingSinglePulse = false;
                barContainer.localScale = defaultContainerScale;
            }
            return;
        }

        // Prioritas 3: Kembali mulus ke ukuran normal setelah melepas Spasi
        if (barContainer.localScale != defaultContainerScale)
        {
            barContainer.localScale = Vector3.Lerp(barContainer.localScale, defaultContainerScale, Time.unscaledDeltaTime * holdScaleSpeed);
            if ((barContainer.localScale - defaultContainerScale).sqrMagnitude < 0.000001f)
            {
                barContainer.localScale = defaultContainerScale;
            }
        }
    }

    private void TriggerSingleScalePulse(float peakMultiplier)
    {
        isPlayingSinglePulse = true;
        singlePulseTimer = 0f;
        singlePulseTargetMult = peakMultiplier;
    }

    private void AnimateCircularFluid()
    {
        if (fluidRect == null) return;

        float currentSpeed = (isReady || isActive || isHoldingActivateKey) ? readyOrbitSpeed : chargingOrbitSpeed;
        orbitAngle += currentSpeed * Time.unscaledDeltaTime;

        float offsetX = Mathf.Cos(orbitAngle) * maxSafeRadius.x;
        float offsetY = Mathf.Sin(orbitAngle) * maxSafeRadius.y;

        fluidRect.anchoredPosition = new Vector2(offsetX, offsetY);
        fluidRect.localRotation = Quaternion.identity;
    }

    private void SetFluidSprite(Sprite targetSprite)
    {
        if (imgFluid == null || targetSprite == null) return;

        imgFluid.sprite = targetSprite;
        CalculateSafeOrbitRadius();
    }

    private void SetBorderSprite(Sprite targetSprite)
    {
        if (imgBrainstormBorder == null || targetSprite == null) return;

        imgBrainstormBorder.sprite = targetSprite;
    }

    private void SetStatusSprite(Sprite targetSprite)
    {
        if (imgBrainstormStatus == null || targetSprite == null) return;

        imgBrainstormStatus.sprite = targetSprite;
        if (setNativeSizeOnSwap)
        {
            imgBrainstormStatus.SetNativeSize();
        }
    }

    private void HidePressSpaceHint()
    {
        if (txtPressSpaceHint == null) return;

        Color c = txtPressSpaceHint.color;
        c.a = 0f;
        txtPressSpaceHint.color = c;
        txtPressSpaceHint.gameObject.SetActive(false);
    }

    private void UpdatePressSpaceHintLifecycle()
    {
        if (txtPressSpaceHint == null) return;

        readyElapsedTime += Time.unscaledDeltaTime;

        if (readyElapsedTime < hintShowDelay)
        {
            if (txtPressSpaceHint.gameObject.activeSelf)
            {
                HidePressSpaceHint();
            }
            return;
        }

        if (!txtPressSpaceHint.gameObject.activeSelf)
        {
            txtPressSpaceHint.gameObject.SetActive(true);
        }

        float activeHintTime = readyElapsedTime - hintShowDelay;
        Color c = txtPressSpaceHint.color;

        if (hintFadeInDuration > 0f && activeHintTime < hintFadeInDuration)
        {
            float fadeInT = Mathf.Clamp01(activeHintTime / hintFadeInDuration);
            c.a = Mathf.Lerp(0f, hintMaxAlpha, fadeInT);
        }
        else
        {
            float loopTime = Mathf.Max(0f, activeHintTime - hintFadeInDuration);
            float t = (Mathf.Cos(loopTime * hintFadeSpeed) + 1f) * 0.5f;
            c.a = Mathf.Lerp(hintMinAlpha, hintMaxAlpha, t);
        }

        txtPressSpaceHint.color = c;
    }

    private void SetReadyState()
    {
        isReady = true;
        readyElapsedTime = 0f;
        SetFluidSprite(rainbowFluidSprite);
        SetBorderSprite(activeRainbowBorderSprite);
        SetStatusSprite(readyTextSprite);
        HidePressSpaceHint();
        TriggerSingleScalePulse(readyPeakScale);
    }

    private void AnimateSlowRainbowBorder()
    {
        if (imgBrainstormBorder != null)
        {
            float hue = Mathf.Repeat(Time.unscaledTime * borderGlowSpeed, 1f);
            imgBrainstormBorder.color = Color.HSVToRGB(hue, borderGlowSaturation, 1f);
        }
    }

    private void BeginHoldBrainstorm()
    {
        if (!isReady || isActive || isHoldingActivateKey) return;

        isReady = false;
        isHoldingActivateKey = true;
        SetFrontLayer(true);

        if (imgBrainstormFillMask != null)
        {
            imgBrainstormFillMask.fillAmount = 1f;
        }
    }

    private void StartDrainingBrainstorm()
    {
        isActive = true;
        currentActiveTime = activeDuration;
        HidePressSpaceHint();
        SetFrontLayer(true);

        if (imgBrainstormFillMask != null)
        {
            imgBrainstormFillMask.fillAmount = 1f;
        }

        onBrainstormActivated?.Invoke();
    }

    public void ActivateBrainstorm()
    {
        if (!isReady || isActive) return;

        isReady = false;
        isHoldingActivateKey = false;
        TriggerSingleScalePulse(readyPeakScale);
        StartDrainingBrainstorm();
    }

    public void ResetCharge(bool playEmptyAnim = false)
    {
        isReady = false;
        isActive = false;
        isHoldingActivateKey = false;
        currentChargeTime = 0f;
        currentActiveTime = 0f;
        readyElapsedTime = 0f;

        SetFrontLayer(false);
        HidePressSpaceHint();

        if (imgBrainstormFillMask != null)
        {
            imgBrainstormFillMask.fillAmount = 0f;
        }

        if (imgBrainstormBorder != null)
        {
            imgBrainstormBorder.color = defaultBorderColor;
            SetBorderSprite(defaultBorderSprite);
        }

        SetFluidSprite(greyFluidSprite);
        SetStatusSprite(chargingTextSprite);

        if (playEmptyAnim)
        {
            TriggerSingleScalePulse(readyPeakScale);
        }
        else
        {
            isPlayingSinglePulse = false;
            if (barContainer != null)
            {
                barContainer.localScale = defaultContainerScale;
            }
        }
    }
}