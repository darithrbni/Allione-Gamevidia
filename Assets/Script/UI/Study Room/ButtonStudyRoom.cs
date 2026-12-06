using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonStudyRoom : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image targetImage;

    [Header("Sprite Idle (2 Frame)")]
    public Sprite idleFrame1;
    public Sprite idleFrame2;

    [Header("Sprite Hover (2 Frame)")]
    public Sprite hoverFrame1;
    public Sprite hoverFrame2;

    [Header("Pengaturan Kecepatan Ganti Frame (Detik)")]
    public float frameInterval = 0.15f;
    public bool useUnscaledTime = true;

    private Button button;
    private bool isHovered;
    private bool showSecondFrame;
    private float timer;

    void Awake()
    {
        button = GetComponent<Button>();

        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }
    }

    void OnEnable()
    {
        isHovered = false;
        showSecondFrame = false;
        timer = 0f;
        ApplyCurrentSprite();
    }

    void OnDisable()
    {
        isHovered = false;
    }

    void Update()
    {
        if (button != null && !button.interactable)
        {
            if (isHovered)
            {
                isHovered = false;
                ApplyCurrentSprite();
            }
            return;
        }

        timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if (timer >= frameInterval)
        {
            timer -= frameInterval;
            showSecondFrame = !showSecondFrame;
            ApplyCurrentSprite();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;

        isHovered = true;
        timer = 0f;
        ApplyCurrentSprite();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        timer = 0f;
        ApplyCurrentSprite();
    }

    private void ApplyCurrentSprite()
    {
        if (targetImage == null) return;

        Sprite chosenSprite;
        if (isHovered)
        {
            chosenSprite = showSecondFrame && hoverFrame2 != null ? hoverFrame2 : hoverFrame1;
        }
        else
        {
            chosenSprite = showSecondFrame && idleFrame2 != null ? idleFrame2 : idleFrame1;
        }

        if (chosenSprite != null)
        {
            targetImage.sprite = chosenSprite;
        }
    }
}