using UnityEngine;
using UnityEngine.UI;

public class FullscreenSettings : MonoBehaviour
{
    [Header("Referensi UI")]
    public Button checkboxButton;
    public Image checkboxImage;
    public Image labelImage;

    [Header("Sprite Checkbox (2 Frame per State)")]
    public Sprite[] uncheckedFrames;
    public Sprite[] checkedFrames;

    [Header("Sprite Teks Fullscreen (2 Frame)")]
    public Sprite[] labelFrames;

    [Header("Pengaturan Animasi & Default")]
    public float frameInterval = 0.2f;
    public bool defaultFullscreen = true;

    private const string FULLSCREEN_PREF_KEY = "Settings_Fullscreen";

    private bool isFullscreen;
    private int animFrameIndex;
    private float animTimer;

    void Awake()
    {
        if (PlayerPrefs.HasKey(FULLSCREEN_PREF_KEY))
        {
            isFullscreen = PlayerPrefs.GetInt(FULLSCREEN_PREF_KEY, 1) == 1;
        }
        else
        {
            isFullscreen = defaultFullscreen;
        }
    }

    void Start()
    {
        if (checkboxButton != null)
        {
            checkboxButton.onClick.AddListener(ToggleFullscreen);
        }

        ApplyFullscreen(isFullscreen);
        RefreshSprites();
    }

    void Update()
    {
        animTimer += Time.unscaledDeltaTime;
        if (animTimer >= frameInterval)
        {
            animTimer -= frameInterval;
            animFrameIndex = (animFrameIndex + 1) % 2;
            RefreshSprites();
        }
    }

    public void ToggleFullscreen()
    {
        isFullscreen = !isFullscreen;
        ApplyFullscreen(isFullscreen);
        RefreshSprites();
    }

    private void ApplyFullscreen(bool enabled)
    {
        Screen.fullScreen = enabled;
        PlayerPrefs.SetInt(FULLSCREEN_PREF_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void RefreshSprites()
    {
        ApplyFrame(checkboxImage, isFullscreen ? checkedFrames : uncheckedFrames);
        ApplyFrame(labelImage, labelFrames);
    }

    private void ApplyFrame(Image targetImage, Sprite[] frames)
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;

        int idx = animFrameIndex % frames.Length;
        if (frames[idx] != null)
        {
            targetImage.sprite = frames[idx];
        }
    }
}