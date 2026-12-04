using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class HealthBarUI : MonoBehaviour
{
    [Header("Referensi UI Health Bar")]
    public Image imgCharacterIcon;        // Objek Img_CharacterIcon yang akan bergetar & ganti sprite
    public Image imgHpFill;               // Bar merah utama (Image Type = Filled -> Horizontal -> Left)
    public Image imgHpDelayed;            // Opsional: bar putih/kuning yang turun menyusul
    public TMP_Text txtHpValue;           // Teks "HP 400/400"
    public TMP_Text txtTutorialHint;      // Teks "INI BUAT TUTORIAL"

    [Header("Sprite Ekspresi Karakter")]
    public Sprite normalIconSprite;       // Sprite potret Arizal normal
    public Sprite hurtIconSprite;         // Sprite potret Arizal saat terkena damage

    [Header("Statistik HP")]
    public float maxHP = 400f;
    public float currentHP = 400f;

    [Header("Pengaturan Animasi iTween")]
    public float fillAnimDuration = 0.25f;
    public float delayedBarDuration = 0.45f;
    public Vector2 iconShakeAmount = new Vector2(12f, 6f);
    public float iconShakeDuration = 0.3f;

    [Header("Event HP")]
    [Tooltip("Dipanggil setiap kali karakter terkena damage")]
    public UnityEvent onDamaged;
    [Tooltip("Dipanggil satu kali saat HP habis menyentuh 0")]
    public UnityEvent onHpDepleted;

    private float displayedFill = 1f;
    private float delayedFill = 1f;
    private Vector2 defaultIconAnchoredPos;
    private bool isIconPosInitialized = false;
    private bool isDepleted = false;

    void Awake()
    {
        CacheDefaultIconPosition();
    }

    private void CacheDefaultIconPosition()
    {
        if (imgCharacterIcon != null && !isIconPosInitialized)
        {
            defaultIconAnchoredPos = imgCharacterIcon.rectTransform.anchoredPosition;
            isIconPosInitialized = true;

            if (normalIconSprite == null && imgCharacterIcon.sprite != null)
            {
                normalIconSprite = imgCharacterIcon.sprite;
            }
        }
    }

    void Start()
    {
        CacheDefaultIconPosition();
        ResetHP();
    }

    public void ResetHP()
    {
        currentHP = maxHP;
        displayedFill = 1f;
        delayedFill = 1f;
        isDepleted = false;
        ApplyVisualImmediate();
    }

    private void ApplyVisualImmediate()
    {
        float ratio = Mathf.Clamp01(currentHP / maxHP);
        if (imgHpFill != null) imgHpFill.fillAmount = ratio;
        if (imgHpDelayed != null) imgHpDelayed.fillAmount = ratio;
        if (imgCharacterIcon != null)
        {
            imgCharacterIcon.rectTransform.anchoredPosition = defaultIconAnchoredPos;
            if (normalIconSprite != null) imgCharacterIcon.sprite = normalIconSprite;
        }
        UpdateHpText();
    }

    public void TestTakeDamage40()
    {
        TakeDamage(40f);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || isDepleted) return;

        currentHP = Mathf.Clamp(currentHP - amount, 0f, maxHP);
        float targetRatio = currentHP / maxHP;

        UpdateHpText();

        // 1. Animasikan bar merah utama
        iTween.StopByName(gameObject, "HPFillTween");
        iTween.ValueTo(gameObject, iTween.Hash(
            "name", "HPFillTween",
            "from", displayedFill,
            "to", targetRatio,
            "time", fillAnimDuration,
            "easetype", iTween.EaseType.easeOutQuad,
            "onupdate", "OnHpFillUpdate"
        ));

        // 2. Animasikan bar bayangan (delayed bar)
        if (imgHpDelayed != null)
        {
            iTween.StopByName(gameObject, "HPDelayedTween");
            iTween.ValueTo(gameObject, iTween.Hash(
                "name", "HPDelayedTween",
                "from", delayedFill,
                "to", targetRatio,
                "delay", 0.1f,
                "time", delayedBarDuration,
                "easetype", iTween.EaseType.easeOutCubic,
                "onupdate", "OnHpDelayedUpdate"
            ));
        }

        // 3. Getarkan ikon karakter dan ubah sprite ke versi hurt selama bergetar
        TriggerCharacterHurtShake();

        // 4. Jalankan event saat kena hit
        onDamaged?.Invoke();

        // 5. Cek apakah HP baru saja habis
        if (currentHP <= 0f)
        {
            isDepleted = true;
            onHpDepleted?.Invoke();
        }
    }

    private void TriggerCharacterHurtShake()
    {
        if (imgCharacterIcon == null) return;
        CacheDefaultIconPosition();

        iTween.StopByName(gameObject, "IconHurtShake");
        imgCharacterIcon.rectTransform.anchoredPosition = defaultIconAnchoredPos;

        if (hurtIconSprite != null)
        {
            imgCharacterIcon.sprite = hurtIconSprite;
        }

        iTween.ValueTo(gameObject, iTween.Hash(
            "name", "IconHurtShake",
            "from", 1f,
            "to", 0f,
            "time", iconShakeDuration,
            "easetype", iTween.EaseType.linear,
            "onupdate", "OnIconShakeUpdate",
            "oncomplete", "OnIconShakeComplete"
        ));
    }

    private void OnIconShakeUpdate(float damper)
    {
        if (imgCharacterIcon == null) return;

        Vector2 randomOffset = new Vector2(
            Random.Range(-iconShakeAmount.x, iconShakeAmount.x),
            Random.Range(-iconShakeAmount.y, iconShakeAmount.y)
        ) * damper;

        imgCharacterIcon.rectTransform.anchoredPosition = defaultIconAnchoredPos + randomOffset;
    }

    private void OnIconShakeComplete()
    {
        if (imgCharacterIcon == null) return;

        imgCharacterIcon.rectTransform.anchoredPosition = defaultIconAnchoredPos;
        if (normalIconSprite != null)
        {
            imgCharacterIcon.sprite = normalIconSprite;
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;

        currentHP = Mathf.Clamp(currentHP + amount, 0f, maxHP);
        if (currentHP > 0f)
        {
            isDepleted = false;
        }

        float targetRatio = currentHP / maxHP;

        UpdateHpText();

        iTween.StopByName(gameObject, "HPFillTween");
        iTween.ValueTo(gameObject, iTween.Hash(
            "name", "HPFillTween",
            "from", displayedFill,
            "to", targetRatio,
            "time", fillAnimDuration,
            "easetype", iTween.EaseType.easeOutQuad,
            "onupdate", "OnHpFillUpdate"
        ));

        if (imgHpDelayed != null)
        {
            delayedFill = targetRatio;
            imgHpDelayed.fillAmount = targetRatio;
        }
    }

    public void SetTutorialText(string message)
    {
        if (txtTutorialHint != null)
        {
            txtTutorialHint.text = message;
        }
    }

    private void OnHpFillUpdate(float val)
    {
        displayedFill = val;
        if (imgHpFill != null)
        {
            imgHpFill.fillAmount = val;
        }
    }

    private void OnHpDelayedUpdate(float val)
    {
        delayedFill = val;
        if (imgHpDelayed != null)
        {
            imgHpDelayed.fillAmount = val;
        }
    }

    private void UpdateHpText()
    {
        if (txtHpValue != null)
        {
            txtHpValue.text = $"HP {Mathf.CeilToInt(currentHP)}/{Mathf.CeilToInt(maxHP)}";
        }
    }
}