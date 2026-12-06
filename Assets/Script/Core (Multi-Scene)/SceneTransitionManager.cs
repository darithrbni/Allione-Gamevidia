using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Tirai Diagonal (Kanan Atas & Kiri Bawah)")]
    public RectTransform curtainTopRight;
    public RectTransform curtainBottomLeft;
    public float wipeDuration = 0.45f;

    [Header("UI Loading Screen (Di Atas Tirai)")]
    public GameObject loadingContentGroup;
    public TMP_Text loadingText;
    public RectTransform spinnerIcon;
    public float dotInterval = 0.35f;      // Kecepatan perubahan titik (Loading -> Loading...)
    public float spinSpeed = 300f;         // Kecepatan putar lingkaran (derajat per detik)
    public float minLoadingTime = 1.0f;

    private Vector2 topRightOpenPos;
    private Vector2 bottomLeftOpenPos;
    private bool isTransitioning = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (curtainTopRight != null) topRightOpenPos = curtainTopRight.anchoredPosition;
        if (curtainBottomLeft != null) bottomLeftOpenPos = curtainBottomLeft.anchoredPosition;
        if (loadingContentGroup != null) loadingContentGroup.SetActive(false);
    }

    public void LoadSceneWithTransition(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        isTransitioning = true;

        // 1. Tutup layar dengan tirai diagonal
        yield return StartCoroutine(AnimateCurtains(
            topRightOpenPos, Vector2.zero,
            bottomLeftOpenPos, Vector2.zero,
            wipeDuration
        ));

        AudioListener.pause = true;

        // 2. Tampilkan Loading Screen & mulai animasi titik + putaran
        if (loadingContentGroup != null) loadingContentGroup.SetActive(true);
        if (spinnerIcon != null) spinnerIcon.localRotation = Quaternion.identity;

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        float elapsedLoading = 0f;
        float dotTimer = 0f;
        int dotCount = 0;

        if (loadingText != null) loadingText.text = "LOADING";

        while (!asyncLoad.isDone)
        {
            float dt = Time.unscaledDeltaTime;
            elapsedLoading += dt;
            dotTimer += dt;

            // Putar lingkaran searah jarum jam (-Z)
            if (spinnerIcon != null)
            {
                spinnerIcon.Rotate(0f, 0f, -spinSpeed * dt);
            }

            // Ganti teks: Loading -> Loading. -> Loading.. -> Loading...
            if (loadingText != null && dotTimer >= dotInterval)
            {
                dotTimer = 0f;
                dotCount = (dotCount + 1) % 5;
                loadingText.text = "LOADING" + new string('.', dotCount);
            }

            if (asyncLoad.progress >= 0.9f && elapsedLoading >= minLoadingTime)
            {
                asyncLoad.allowSceneActivation = true;
            }

            yield return null;
        }

        // 3. Scene baru siap -> hidupkan audio, sembunyikan loading, buka tirai
        AudioListener.pause = false;
        if (loadingContentGroup != null) loadingContentGroup.SetActive(false);
        UIHoverEffect.IsGlobalUIActionLocked = false;

        yield return StartCoroutine(AnimateCurtains(
            Vector2.zero, topRightOpenPos,
            Vector2.zero, bottomLeftOpenPos,
            wipeDuration
        ));

        isTransitioning = false;
    }

    private IEnumerator AnimateCurtains(
        Vector2 trStart, Vector2 trEnd,
        Vector2 blStart, Vector2 blEnd,
        float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

            if (curtainTopRight != null)
                curtainTopRight.anchoredPosition = Vector2.Lerp(trStart, trEnd, easedT);
            if (curtainBottomLeft != null)
                curtainBottomLeft.anchoredPosition = Vector2.Lerp(blStart, blEnd, easedT);

            yield return null;
        }

        if (curtainTopRight != null) curtainTopRight.anchoredPosition = trEnd;
        if (curtainBottomLeft != null) curtainBottomLeft.anchoredPosition = blEnd;
    }
}