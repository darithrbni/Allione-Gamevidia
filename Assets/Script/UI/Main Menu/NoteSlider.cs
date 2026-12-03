using UnityEngine;
using UnityEngine.UI;

public class NoteSlider : MonoBehaviour
{
    [Header("Slide Settings")]
    public float hideOffsetY = -400f; // Jarak turun ke bawah luar layar saat sembunyi
    public float slideSpeed = 12f;

    private RectTransform rectTransform;
    private Image noteImage;

    private Vector2 shownPosition;
    private Vector2 hiddenPosition;
    private Vector2 targetPosition;
    private bool isShown = false; // <-- TAMBAHAN: Penanda agar suara slide tidak berulang-ulang

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        noteImage = GetComponent<Image>();

        // Simpan posisi yang sudah kamu atur di Scene sebagai posisi tampil
        shownPosition = rectTransform.anchoredPosition;
        hiddenPosition = new Vector2(shownPosition.x, shownPosition.y + hideOffsetY);

        // Mulai dalam kondisi tersembunyi di bawah layar
        rectTransform.anchoredPosition = hiddenPosition;
        targetPosition = hiddenPosition;
    }

    void Update()
    {
        rectTransform.anchoredPosition = Vector2.Lerp(
            rectTransform.anchoredPosition,
            targetPosition,
            Time.deltaTime * slideSpeed
        );
    }

    public void ShowNote(Sprite noteSprite)
    {
        if (noteSprite == null) return;

        noteImage.sprite = noteSprite;
        noteImage.SetNativeSize();
        targetPosition = shownPosition;

        // <-- TAMBAHAN: Bunyikan suara slide saat kertas naik
        if (!isShown)
        {
            isShown = true;
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
            }
        }
    }

    public void HideNote()
    {
        targetPosition = hiddenPosition;

        // <-- TAMBAHAN: Bunyikan suara slide saat kertas turun
        if (isShown)
        {
            isShown = false;
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
            }
        }
    }
}