using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class VisualNovel : MonoBehaviour
{
    [System.Serializable]
    public class ExpressionSprite
    {
        public CharacterExpression expression;
        public Sprite sprite;
    }

    [Header("Data Naskah Dialog")]
    public PrologueDialogueData dialogueData;
    public string principalDisplayName = "Kepala Sekolah";
    public string narratorDisplayName = "";

    [Header("Container & UI Dialog")]
    public CanvasGroup dialoguePhaseGroup;
    public TMP_Text speakerNameText;
    public TMP_Text dialogueBodyText;
    public GameObject nextIndicator;

    [Header("Potret Karakter")]
    public Image studentPortrait;
    public Image principalPortrait;
    public List<ExpressionSprite> studentExpressions = new List<ExpressionSprite>();
    public List<ExpressionSprite> principalExpressions = new List<ExpressionSprite>();

    [Header("Visual Fokus Pembicara")]
    public Color activeSpeakerColor = Color.white;
    public Color inactiveSpeakerColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    public float activeScaleMultiplier = 1.03f;

    [Header("Pengaturan Typewriter & Audio")]
    public float charactersPerSecond = 45f;
    public int sfxEveryNCharacters = 3;
    public SfxID typeTickSfx = SfxID.UI_PaperHover;
    public float fadeInDuration = 0.35f;

    [Header("Event Setelah Semua Dialog Selesai")]
    public UnityEvent onDialogueFinished;

    private int currentLineIndex = 0;
    private bool isDialogueActive = false;
    private bool isTyping = false;
    private Coroutine typingCoroutine;

    private Vector3 studentBaseScale;
    private Vector3 principalBaseScale;

    void Awake()
    {
        if (studentPortrait != null) studentBaseScale = studentPortrait.rectTransform.localScale;
        if (principalPortrait != null) principalBaseScale = principalPortrait.rectTransform.localScale;

        // Sembunyikan saat awal scene (menunggu Fase 1 Komik selesai)
        if (dialoguePhaseGroup != null)
        {
            dialoguePhaseGroup.alpha = 0f;
            dialoguePhaseGroup.gameObject.SetActive(false);
        }

        if (nextIndicator != null) nextIndicator.SetActive(false);
    }

    // Hubungkan fungsi ini ke event On Comic Finished () milik ComicStripController
    public void StartDialoguePhase()
    {
        if (dialogueData == null || dialogueData.lines == null || dialogueData.lines.Count == 0)
        {
            Debug.LogWarning("[PrologueDialogueController] Data dialog masih kosong!");
            onDialogueFinished?.Invoke();
            return;
        }

        currentLineIndex = 0;
        StartCoroutine(BeginDialogueRoutine());
    }

    private IEnumerator BeginDialogueRoutine()
    {
        if (dialoguePhaseGroup != null)
        {
            dialoguePhaseGroup.gameObject.SetActive(true);
            dialoguePhaseGroup.alpha = 0f;

            // Tampilkan baris pertama lebih dulu sebelum fade-in
            DisplayLine(currentLineIndex);

            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                dialoguePhaseGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }
            dialoguePhaseGroup.alpha = 1f;
        }
        else
        {
            DisplayLine(currentLineIndex);
        }

        isDialogueActive = true;
    }

    void Update()
    {
        if (!isDialogueActive) return;
        if (UIHoverEffect.IsGlobalUIActionLocked) return;

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            HandleAdvanceInput();
        }
    }

    public void HandleAdvanceInput()
    {
        if (!isDialogueActive) return;

        // 1. Jika teks masih diketik -> langsung tampilkan semua teksnya
        if (isTyping)
        {
            CompleteCurrentTyping();
            return;
        }

        // 2. Jika teks sudah penuh -> lanjut ke dialog berikutnya
        currentLineIndex++;
        if (currentLineIndex < dialogueData.lines.Count)
        {
            DisplayLine(currentLineIndex);
        }
        else
        {
            isDialogueActive = false;
            if (nextIndicator != null) nextIndicator.SetActive(false);
            onDialogueFinished?.Invoke();
        }
    }

    private void DisplayLine(int index)
    {
        DialogueLine line = dialogueData.lines[index];

        UpdateSpeakerVisuals(line.speaker, line.expression);

        // Ganti {PLAYER_NAME} dengan nama yang diinput pemain di Main Menu
        string processedSentence = line.sentence.Replace("{PLAYER_NAME}", GameSessionData.PlayerName);

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeTextRoutine(processedSentence));
    }

    private IEnumerator TypeTextRoutine(string fullText)
    {
        isTyping = true;
        if (nextIndicator != null) nextIndicator.SetActive(false);

        dialogueBodyText.text = fullText;
        dialogueBodyText.maxVisibleCharacters = 0;
        dialogueBodyText.ForceMeshUpdate();

        int totalVisibleChars = dialogueBodyText.textInfo.characterCount;
        float visibleCount = 0f;
        int lastPlayedCharIndex = 0;

        while (dialogueBodyText.maxVisibleCharacters < totalVisibleChars)
        {
            visibleCount += Time.deltaTime * charactersPerSecond;
            int currentTarget = Mathf.Clamp(Mathf.FloorToInt(visibleCount), 0, totalVisibleChars);

            if (currentTarget > dialogueBodyText.maxVisibleCharacters)
            {
                dialogueBodyText.maxVisibleCharacters = currentTarget;

                if (sfxEveryNCharacters > 0 && currentTarget - lastPlayedCharIndex >= sfxEveryNCharacters)
                {
                    lastPlayedCharIndex = currentTarget;
                    if (SoundManager.Instance != null)
                    {
                        SoundManager.Instance.PlaySFX(typeTickSfx);
                    }
                }
            }

            yield return null;
        }

        dialogueBodyText.maxVisibleCharacters = totalVisibleChars;
        isTyping = false;
        if (nextIndicator != null) nextIndicator.SetActive(true);
    }

    private void CompleteCurrentTyping()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);

        dialogueBodyText.ForceMeshUpdate();
        dialogueBodyText.maxVisibleCharacters = dialogueBodyText.textInfo.characterCount;

        isTyping = false;
        if (nextIndicator != null) nextIndicator.SetActive(true);
    }

    private void UpdateSpeakerVisuals(PrologueSpeaker speaker, CharacterExpression expression)
    {
        if (speaker == PrologueSpeaker.Student)
        {
            if (speakerNameText != null) speakerNameText.text = GameSessionData.PlayerName;
            SetPortraitState(studentPortrait, true, GetExpressionSprite(studentExpressions, expression), studentBaseScale);
            SetPortraitState(principalPortrait, false, null, principalBaseScale);
        }
        else if (speaker == PrologueSpeaker.Principal)
        {
            if (speakerNameText != null) speakerNameText.text = principalDisplayName;
            SetPortraitState(principalPortrait, true, GetExpressionSprite(principalExpressions, expression), principalBaseScale);
            SetPortraitState(studentPortrait, false, null, studentBaseScale);
        }
        else
        {
            if (speakerNameText != null) speakerNameText.text = narratorDisplayName;
            SetPortraitState(studentPortrait, false, null, studentBaseScale);
            SetPortraitState(principalPortrait, false, null, principalBaseScale);
        }
    }

    private void SetPortraitState(Image portrait, bool isActive, Sprite newSprite, Vector3 baseScale)
    {
        if (portrait == null) return;

        if (isActive && newSprite != null)
        {
            portrait.sprite = newSprite;
        }

        portrait.color = isActive ? activeSpeakerColor : inactiveSpeakerColor;
        portrait.rectTransform.localScale = isActive ? baseScale * activeScaleMultiplier : baseScale;
    }

    private Sprite GetExpressionSprite(List<ExpressionSprite> list, CharacterExpression target)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].expression == target && list[i].sprite != null)
            {
                return list[i].sprite;
            }
        }
        // Fallback ke sprite pertama jika ekspresi spesifik belum diisi
        return (list.Count > 0) ? list[0].sprite : null;
    }

    public void LoadNextScene(string targetSceneName)
    {
        isDialogueActive = false;

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadSceneWithTransition(targetSceneName);
        }
        else
        {
            Debug.LogWarning("[PrologueDialogueController] SceneTransitionManager tidak ditemukan! Memuat scene secara langsung.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetSceneName);
        }
    }
}