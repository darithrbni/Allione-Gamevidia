using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class AudioSettings : MonoBehaviour
{
    [Header("Referensi UI - Music")]
    public Slider musicSlider;
    public Button musicIconButton;
    public Image musicIconImage;
    public Image musicFillImage;
    public Image musicHandleImage;

    [Header("Referensi UI - Sound (SFX)")]
    public Slider soundSlider;
    public Button soundIconButton;
    public Image soundIconImage;
    public Image soundFillImage;
    public Image soundHandleImage;

    [Header("Sprite Music (2 Frame per State)")]
    public Sprite[] musicOnIdle;
    public Sprite[] musicOnHover;
    public Sprite[] musicMuteIdle;
    public Sprite[] musicMuteHover;

    [Header("Sprite Sound (2 Frame per State)")]
    public Sprite[] soundFullIdle;
    public Sprite[] soundFullHover;
    public Sprite[] soundHalfIdle;
    public Sprite[] soundHalfHover;
    public Sprite[] soundMuteIdle;
    public Sprite[] soundMuteHover;

    [Header("Sprite Persegi Handle (2 Frame Idle)")]
    public Sprite[] handleIdleFrames;

    [Header("Pengaturan Animasi 2-Frame")]
    public float frameInterval = 0.2f;

    private const string BGM_PREF_KEY = "BGMVolume";
    private const string SFX_PREF_KEY = "SFXVolume";

    private float musicVolume = 1f;
    private float soundVolume = 1f;
    private float lastNonZeroMusic = 1f;
    private float lastNonZeroSound = 1f;

    private bool isMusicHovered;
    private bool isSoundHovered;
    private int animFrameIndex;
    private float animTimer;

    void Awake()
    {
        musicVolume = PlayerPrefs.GetFloat(BGM_PREF_KEY, 1f);
        soundVolume = PlayerPrefs.GetFloat(SFX_PREF_KEY, 1f);

        if (musicVolume > 0f) lastNonZeroMusic = musicVolume;
        if (soundVolume > 0f) lastNonZeroSound = soundVolume;
    }

    void Start()
    {
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.wholeNumbers = false;
            musicSlider.SetValueWithoutNotify(musicVolume);
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }

        if (soundSlider != null)
        {
            soundSlider.minValue = 0f;
            soundSlider.maxValue = 1f;
            soundSlider.wholeNumbers = false;
            soundSlider.SetValueWithoutNotify(soundVolume);
            soundSlider.onValueChanged.AddListener(OnSoundSliderChanged);
        }

        if (musicIconButton != null)
        {
            musicIconButton.onClick.AddListener(ToggleMusicMute);
            AttachHoverEvents(musicIconButton.gameObject, hovered =>
            {
                isMusicHovered = hovered;
                RefreshSprites();
            });
        }

        if (soundIconButton != null)
        {
            soundIconButton.onClick.AddListener(ToggleSoundMute);
            AttachHoverEvents(soundIconButton.gameObject, hovered =>
            {
                isSoundHovered = hovered;
                RefreshSprites();
            });
        }

        ApplyMusicVolume(musicVolume);
        ApplySoundVolume(soundVolume);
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

    private void OnMusicSliderChanged(float value)
    {
        ApplyMusicVolume(value);
        RefreshSprites();
    }

    private void OnSoundSliderChanged(float value)
    {
        ApplySoundVolume(value);
        RefreshSprites();
    }

    public void ToggleMusicMute()
    {
        if (musicVolume > 0.001f)
        {
            lastNonZeroMusic = musicVolume;
            ApplyMusicVolume(0f);
        }
        else
        {
            float restore = lastNonZeroMusic > 0.001f ? lastNonZeroMusic : 1f;
            ApplyMusicVolume(restore);
        }

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(musicVolume);
        RefreshSprites();
    }

    public void ToggleSoundMute()
    {
        if (soundVolume > 0.001f)
        {
            lastNonZeroSound = soundVolume;
            ApplySoundVolume(0f);
        }
        else
        {
            float restore = lastNonZeroSound > 0.001f ? lastNonZeroSound : 1f;
            ApplySoundVolume(restore);
        }

        if (soundSlider != null) soundSlider.SetValueWithoutNotify(soundVolume);
        RefreshSprites();
    }

    private void ApplyMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        if (musicVolume > 0.001f) lastNonZeroMusic = musicVolume;
        if (musicFillImage != null) musicFillImage.fillAmount = musicVolume;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetBGMVolume(musicVolume);
        }
        else
        {
            PlayerPrefs.SetFloat(BGM_PREF_KEY, musicVolume);
        }
    }

    private void ApplySoundVolume(float value)
    {
        soundVolume = Mathf.Clamp01(value);
        if (soundVolume > 0.001f) lastNonZeroSound = soundVolume;
        if (soundFillImage != null) soundFillImage.fillAmount = soundVolume;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSFXVolume(soundVolume);
        }
        else
        {
            PlayerPrefs.SetFloat(SFX_PREF_KEY, soundVolume);
        }
    }

    private void RefreshSprites()
    {
        if (musicIconImage != null)
        {
            bool isMuted = musicVolume <= 0.001f;
            Sprite[] targetMusicSet = isMuted
                ? (isMusicHovered ? musicMuteHover : musicMuteIdle)
                : (isMusicHovered ? musicOnHover : musicOnIdle);
            ApplyFrame(musicIconImage, targetMusicSet);
        }

        if (soundIconImage != null)
        {
            int percent = Mathf.RoundToInt(soundVolume * 100f);
            Sprite[] targetSoundSet;

            if (percent <= 0)
            {
                targetSoundSet = isSoundHovered ? soundMuteHover : soundMuteIdle;
            }
            else if (percent <= 50)
            {
                targetSoundSet = isSoundHovered ? soundHalfHover : soundHalfIdle;
            }
            else
            {
                targetSoundSet = isSoundHovered ? soundFullHover : soundFullIdle;
            }

            ApplyFrame(soundIconImage, targetSoundSet);
        }

        ApplyFrame(musicHandleImage, handleIdleFrames);
        ApplyFrame(soundHandleImage, handleIdleFrames);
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

    private void AttachHoverEvents(GameObject target, System.Action<bool> onHoverChanged)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.AddComponent<EventTrigger>();

        EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener(_ => onHoverChanged(true));
        trigger.triggers.Add(enterEntry);

        EventTrigger.Entry exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener(_ => onHoverChanged(false));
        trigger.triggers.Add(exitEntry);
    }
}