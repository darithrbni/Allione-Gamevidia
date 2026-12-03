using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class BrainstormBarUI : MonoBehaviour
{
    [Header("Referensi UI Brainstorm")]
    public RectTransform barContainer;          // Objek HUD_BottomCenter_Brainstorm untuk efek animasi skala
    public Image imgBrainstormFill;             // Isi bar gradien (Image Type = Filled -> Horizontal -> Left)
    public Image imgBrainstormBorder;           // Opsional: border putih agar ikut menyala pelangi saat penuh
    public Image imgBrainstormStatus;           // Objek Image untuk tulisan status di tengah bar

    [Header("Sprite Tulisan Status")]
    public Sprite chargingTextSprite;           // Gambar tulisan saat mengisi ("Gathering Thoughts...")
    public Sprite readyTextSprite;              // Gambar tulisan saat penuh ("BRAINSTORM!!")
    public bool setNativeSizeOnSwap = true;     // Otomatis sesuaikan ukuran Image agar tidak gepeng saat ganti sprite

    [Header("Pengaturan Pengisian")]
    [Tooltip("Durasi waktu hingga bar penuh (detik)")]
    public float chargeDuration = 10f;
    public bool autoCharge = true;

    [Header("Efek Menyala Pelangi Saat Penuh")]
    public float rainbowCycleSpeed = 1.8f;
    [Range(0f, 1f)] public float rainbowSaturation = 0.65f;
    public float readyPulseScale = 1.04f;
    public float readyPulseSpeed = 4f;

    [Header("Kontrol Tes Aktivasi")]
    public KeyCode activateKey = KeyCode.Space;
    public UnityEvent onBrainstormActivated;

    private float currentChargeTime = 0f;
    private bool isReady = false;
    private Vector3 defaultContainerScale = Vector3.one;
    private Color defaultFillColor = Color.white;
    private Color defaultBorderColor = Color.white;

    void Awake()
    {
        if (barContainer != null)
        {
            defaultContainerScale = barContainer.localScale;
        }
        if (imgBrainstormFill != null)
        {
            defaultFillColor = imgBrainstormFill.color;
        }
        if (imgBrainstormBorder != null)
        {
            defaultBorderColor = imgBrainstormBorder.color;
        }
    }

    void Start()
    {
        ResetCharge();
    }

    void Update()
    {
        if (!isReady)
        {
            if (autoCharge && chargeDuration > 0f)
            {
                currentChargeTime += Time.deltaTime;
                float ratio = Mathf.Clamp01(currentChargeTime / chargeDuration);

                if (imgBrainstormFill != null)
                {
                    imgBrainstormFill.fillAmount = ratio;
                }

                if (ratio >= 1f)
                {
                    SetReadyState();
                }
            }
        }
        else
        {
            AnimateRainbowGlow();

            if (Input.GetKeyDown(activateKey))
            {
                ActivateBrainstorm();
            }
        }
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

    private void SetReadyState()
    {
        isReady = true;
        SetStatusSprite(readyTextSprite);

        // Efek hentakan skala sekali saat bar baru saja penuh
        if (barContainer != null)
        {
            iTween.StopByName(gameObject, "BrainstormReadyPunch");
            barContainer.localScale = defaultContainerScale;
            iTween.PunchScale(barContainer.gameObject, iTween.Hash(
                "name", "BrainstormReadyPunch",
                "amount", new Vector3(0.08f, 0.14f, 0f),
                "time", 0.4f
            ));
        }
    }

    private void AnimateRainbowGlow()
    {
        float hue = Mathf.Repeat(Time.unscaledTime * rainbowCycleSpeed, 1f);
        Color rainbowColor = Color.HSVToRGB(hue, rainbowSaturation, 1f);

        if (imgBrainstormFill != null)
        {
            imgBrainstormFill.color = rainbowColor;
        }

        if (imgBrainstormBorder != null)
        {
            float borderHue = Mathf.Repeat(hue + 0.15f, 1f);
            imgBrainstormBorder.color = Color.HSVToRGB(borderHue, 0.45f, 1f);
        }

        if (barContainer != null)
        {
            float pulse = Mathf.Lerp(1f, readyPulseScale, (Mathf.Sin(Time.unscaledTime * readyPulseSpeed) + 1f) * 0.5f);
            barContainer.localScale = defaultContainerScale * pulse;
        }
    }

    public void ActivateBrainstorm()
    {
        if (!isReady) return;

        onBrainstormActivated?.Invoke();
        ResetCharge();
    }

    public void ResetCharge()
    {
        isReady = false;
        currentChargeTime = 0f;

        if (imgBrainstormFill != null)
        {
            imgBrainstormFill.fillAmount = 0f;
            imgBrainstormFill.color = defaultFillColor;
        }

        if (imgBrainstormBorder != null)
        {
            imgBrainstormBorder.color = defaultBorderColor;
        }

        SetStatusSprite(chargingTextSprite);

        if (barContainer != null)
        {
            barContainer.localScale = defaultContainerScale;
        }
    }
}