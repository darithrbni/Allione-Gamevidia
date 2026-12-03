using UnityEngine;
using UnityEngine.UI;

public class UILoop : MonoBehaviour
{
    [Header("Frame Animasi UI")]
    public Sprite[] frames = new Sprite[3];
    public float frameDelay = 0.15f;

    [HideInInspector] public bool isPaused = false;

    private Image targetImage;
    private float timer;
    private int currentIndex = 0;

    void Awake()
    {
        targetImage = GetComponent<Image>();
        if (frames != null && frames.Length > 0 && frames[0] != null)
        {
            targetImage.sprite = frames[0];
        }
    }

    void Update()
    {
        if (isPaused || frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;
        if (timer >= frameDelay)
        {
            timer -= frameDelay;
            currentIndex = (currentIndex + 1) % frames.Length;
            if (frames[currentIndex] != null)
            {
                targetImage.sprite = frames[currentIndex];
            }
        }
    }

    public void ResumeCurrentFrame()
    {
        isPaused = false;
        if (targetImage != null && frames != null && frames.Length > 0 && frames[currentIndex] != null)
        {
            targetImage.sprite = frames[currentIndex];
        }
    }
}