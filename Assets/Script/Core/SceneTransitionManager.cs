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
    public Vector2 topRightOpenPos = new Vector2(1600f, 1100f);
    public Vector2 bottomLeftOpenPos = new Vector2(-1600f, -1100f);
    public float wipeDuration = 0.45f;

    [Header("UI Loading Screen (Di Atas Tirai)")]
    public GameObject loadingContentGroup;
    public TMP_Text loadingText;
    public Slider loadingBar; // Opsional: kosongkan jika tidak pakai progress bar
    public float minLoadingTime = 0.8f;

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

        // Pastikan tirai terbuka & loading tersembunyi saat awal game
        if (curtainTopRight != null) curtainTopRight.anchoredPosition = topRightOpenPos;
        if (curtainBottomLeft != null) curtainBottomLeft.anchoredPosition = bottomLeftOpenPos;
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

        // 1. Tutup layar dengan tirai dari kanan atas & kiri bawah
        yield return StartCoroutine(AnimateCurtains(
            topRightOpenPos, Vector2.zero,
            bottomLeftOpenPos, Vector2.zero,
            wipeDuration
        ));

        // 2. Tampilkan elemen Loading Screen
        if (loadingContentGroup != null) loadingContentGroup.SetActive(true);
        if (loadingBar != null) loadingBar.value = 0f;

        // 3. Mulai muat scene tujuan di latar belakang secara Asynchronous
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        float elapsedLoading = 0f;

        while (!asyncLoad.isDone)
        {
            elapsedLoading += Time.unscaledDeltaTime;

            // Unity berhenti di 0.9f sampai allowSceneActivation = true
            float rawProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsedLoading / minLoadingTime);
            float displayProgress = Mathf.Min(rawProgress, timeProgress);

            if (loadingBar != null) loadingBar.value = displayProgress;
            if (loadingText != null)
            {
                loadingText.text = $"Loading... {Mathf.RoundToInt(displayProgress * 100f)}%";
            }

            // Jika scene sudah 100% siap dimuat & durasi minimal terpenuhi
            if (asyncLoad.progress >= 0.9f && elapsedLoading >= minLoadingTime)
            {
                asyncLoad.allowSceneActivation = true;
            }

            yield return null;
        }

        // 4. Scene baru sudah aktif! Sembunyikan UI Loading & buka kembali tirai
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
            // Smooth cubic ease-in-out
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