using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class VisualNovel : MonoBehaviour
{
    [System.Serializable]
    public class StudentExpressionSprite
    {
        public StudentExpression expression;
        public Sprite sprite;
    }

    [System.Serializable]
    public class PrincipalExpressionSprite
    {
        public PrincipalExpression expression;
        public Sprite sprite;
    }

    [Header("Data Naskah Dialog")]
    public PrologueDialogueData dialogueData;
    public string principalDisplayName = "Principal";
    public string fallbackPlayerName = "{PLAYER_NAME}";

    [Header("Container & UI Dialog")]
    public CanvasGroup dialoguePhaseGroup;
    public TMP_Text speakerNameText;
    public TMP_Text dialogueBodyText;
    public GameObject nextIndicator;

    [Header("Potret Karakter")]
    public Image studentPortrait;
    public Image principalPortrait;
    public List<StudentExpressionSprite> studentExpressions = new List<StudentExpressionSprite>();
    public List<PrincipalExpressionSprite> principalExpressions = new List<PrincipalExpressionSprite>();

    [Header("Visual Fokus & Animasi Bicara")]
    public Color activeSpeakerColor = Color.white;
    public Color inactiveSpeakerColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    public float activeScaleMultiplier = 1.03f;
    public float bounceHeight = 14f;
    public float bounceDuration = 0.22f;
    public bool bounceOnlyOnSpeakerChange = true;

    [Header("Pengaturan Typewriter & Audio")]
    public float charactersPerSecond = 45f;
    public int sfxEveryNCharacters = 3;
    public SfxID typeTickSfx = SfxID.UI_PaperHover;
    public float fadeInDuration = 0.35f;

    [Header("Event Setelah Semua Dialog Selesai")]
    public UnityEvent onDialogueFinished;

    private int currentLineIndex = 0;
    private bool isDialogueActive = false;
    public bool IsDialogueBusy => isDialogueActive || (dialoguePhaseGroup != null && dialoguePhaseGroup.gameObject.activeInHierarchy);
    private bool isTyping = false;
    private Coroutine typingCoroutine;

    private Vector3 studentBaseScale;
    private Vector3 principalBaseScale;
    private Vector2 studentBasePos;
    private Vector2 principalBasePos;
    private Coroutine studentBounceCoroutine;
    private Coroutine principalBounceCoroutine;
    private PrologueSpeaker? lastSpeaker = null;

    public bool IsDialogueActive => isDialogueActive;

    void Awake()
    {
        if (studentPortrait != null)
        {
            studentBaseScale = studentPortrait.rectTransform.localScale;
            studentBasePos = studentPortrait.rectTransform.anchoredPosition;
            Sprite defaultStudent = GetStudentExpressionSprite(StudentExpression.Flat);
            if (defaultStudent != null) studentPortrait.sprite = defaultStudent;
        }

        if (principalPortrait != null)
        {
            principalBaseScale = principalPortrait.rectTransform.localScale;
            principalBasePos = principalPortrait.rectTransform.anchoredPosition;
            Sprite defaultPrincipal = GetPrincipalExpressionSprite(PrincipalExpression.Smile);
            if (defaultPrincipal != null) principalPortrait.sprite = defaultPrincipal;
        }

        if (dialoguePhaseGroup != null)
        {
            dialoguePhaseGroup.alpha = 0f;
            dialoguePhaseGroup.gameObject.SetActive(false);
        }

        if (nextIndicator != null) nextIndicator.SetActive(false);
    }

    public void StartDialoguePhase()
    {
        if (dialogueData == null || dialogueData.lines == null || dialogueData.lines.Count == 0)
        {
            Debug.LogWarning("[VisualNovel] Data dialog masih kosong!");
            onDialogueFinished?.Invoke();
            return;
        }

        currentLineIndex = 0;
        lastSpeaker = null;
        StartCoroutine(BeginDialogueRoutine());
    }

    private IEnumerator BeginDialogueRoutine()
    {
        if (dialoguePhaseGroup != null)
        {
            dialoguePhaseGroup.gameObject.SetActive(true);
            dialoguePhaseGroup.alpha = 0f;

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

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return))
        {
            HandleAdvanceInput();
        }
    }

    public void HandleAdvanceInput()
    {
        if (!isDialogueActive) return;

        if (isTyping)
        {
            CompleteCurrentTyping();
            return;
        }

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

    public void SkipDialogue()
    {
        if (!isDialogueActive) return;

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        if (studentBounceCoroutine != null) StopCoroutine(studentBounceCoroutine);
        if (principalBounceCoroutine != null) StopCoroutine(principalBounceCoroutine);

        isTyping = false;
        isDialogueActive = false;

        if (nextIndicator != null) nextIndicator.SetActive(false);

        onDialogueFinished?.Invoke();
    }

    private string GetResolvedPlayerName()
    {
        return string.IsNullOrWhiteSpace(GameSessionData.PlayerName)
            ? fallbackPlayerName
            : GameSessionData.PlayerName;
    }

    private void DisplayLine(int index)
    {
        DialogueLine line = dialogueData.lines[index];

        UpdateSpeakerVisuals(line);

        string processedSentence = line.sentence.Replace("{PLAYER_NAME}", GetResolvedPlayerName());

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

    private void UpdateSpeakerVisuals(DialogueLine line)
    {
        bool isStudentSpeaking = (line.speaker == PrologueSpeaker.Student);
        bool speakerChanged = !lastSpeaker.HasValue || lastSpeaker.Value != line.speaker;
        lastSpeaker = line.speaker;

        if (speakerNameText != null)
        {
            speakerNameText.text = isStudentSpeaking ? GetResolvedPlayerName() : principalDisplayName;
        }

        Sprite nextStudentSprite = isStudentSpeaking ? GetStudentExpressionSprite(line.studentExpression) : null;
        Sprite nextPrincipalSprite = !isStudentSpeaking ? GetPrincipalExpressionSprite(line.principalExpression) : null;

        SetPortraitState(studentPortrait, isStudentSpeaking, nextStudentSprite, studentBaseScale);
        SetPortraitState(principalPortrait, !isStudentSpeaking, nextPrincipalSprite, principalBaseScale);

        if (!bounceOnlyOnSpeakerChange || speakerChanged)
        {
            if (isStudentSpeaking && studentPortrait != null)
            {
                if (studentBounceCoroutine != null) StopCoroutine(studentBounceCoroutine);
                studentBounceCoroutine = StartCoroutine(BouncePortraitRoutine(studentPortrait.rectTransform, studentBasePos));
            }
            else if (!isStudentSpeaking && principalPortrait != null)
            {
                if (principalBounceCoroutine != null) StopCoroutine(principalBounceCoroutine);
                principalBounceCoroutine = StartCoroutine(BouncePortraitRoutine(principalPortrait.rectTransform, principalBasePos));
            }
        }
    }

    private IEnumerator BouncePortraitRoutine(RectTransform target, Vector2 basePos)
    {
        if (bounceDuration <= 0f || Mathf.Approximately(bounceHeight, 0f))
        {
            target.anchoredPosition = basePos;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < bounceDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / bounceDuration);
            float offset = Mathf.Sin(t * Mathf.PI) * bounceHeight;
            target.anchoredPosition = basePos + new Vector2(0f, offset);
            yield return null;
        }

        target.anchoredPosition = basePos;
    }

    private void SetPortraitState(Image portrait, bool isActive, Sprite newSprite, Vector3 baseScale)
    {
        if (portrait == null) return;

        if (newSprite != null)
        {
            portrait.sprite = newSprite;
        }

        portrait.color = isActive ? activeSpeakerColor : inactiveSpeakerColor;
        portrait.rectTransform.localScale = isActive ? baseScale * activeScaleMultiplier : baseScale;
    }

    private Sprite GetStudentExpressionSprite(StudentExpression target)
    {
        if (target == StudentExpression.NoChange) return null;

        for (int i = 0; i < studentExpressions.Count; i++)
        {
            if (studentExpressions[i].expression == target && studentExpressions[i].sprite != null)
            {
                return studentExpressions[i].sprite;
            }
        }
        return (studentExpressions.Count > 0) ? studentExpressions[0].sprite : null;
    }

    private Sprite GetPrincipalExpressionSprite(PrincipalExpression target)
    {
        if (target == PrincipalExpression.NoChange) return null;

        for (int i = 0; i < principalExpressions.Count; i++)
        {
            if (principalExpressions[i].expression == target && principalExpressions[i].sprite != null)
            {
                return principalExpressions[i].sprite;
            }
        }
        return (principalExpressions.Count > 0) ? principalExpressions[0].sprite : null;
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
            Debug.LogWarning("[VisualNovel] SceneTransitionManager tidak ditemukan! Memuat scene secara langsung.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetSceneName);
        }
    }
}