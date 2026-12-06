using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Pop up minigame Scientia: menampilkan soal, memeriksa jawaban, dan menghitung mundur.
    /// Semua animasi memakai unscaled time karena panel ini tampil saat dunia slowmo.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class TriviaPanel : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private RectTransform content = null;
        [SerializeField] private Image questionCard = null;
        [SerializeField] private TMP_Text questionText = null;
        [SerializeField] private TMP_InputField answerInput = null;
        [SerializeField] private Graphic checkMark = null;

        [Header("Warna")]
        [SerializeField] private Color correctColor = new Color(0.6f, 1f, 0.65f);
        [SerializeField] private Color wrongColor = new Color(1f, 0.45f, 0.45f);

        public event Action AnsweredCorrectly;
        public event Action Finished;

        private CanvasGroup canvasGroup;
        private Color cardColor;
        private Vector2 cardPosition;
        private QuestionBankSO questionBank;
        private Question currentQuestion;
        private Coroutine feedback;
        private float timeLeft;
        private bool isRunning;
        private bool isChangingQuestion;
        private bool isInitialized;

        /// <summary>Dipakai GameUi untuk menolak pause selama minigame berjalan.</summary>
        public bool IsRunning => isRunning;

        // ------------------------------------------------------------------
        // API publik
        // ------------------------------------------------------------------

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            canvasGroup = GetComponent<CanvasGroup>();
            cardColor = questionCard.color;
            cardPosition = questionCard.rectTransform.anchoredPosition;

            answerInput.lineType = TMP_InputField.LineType.SingleLine;
            answerInput.onSubmit.RemoveListener(Submit);
            answerInput.onSubmit.AddListener(Submit);
        }

        public void Open(QuestionBankSO bank, float seconds)
        {
            EnsureInitialized();
            gameObject.SetActive(true);

            questionBank = bank;
            timeLeft = seconds;
            isRunning = true;
            isChangingQuestion = false;
            answerInput.readOnly = false;

            StopAllCoroutines();
            ResetCard();
            ShowQuestion(bank.GetRandom());
            SetInteractable(true);
            FocusInput();
            StartCoroutine(PlayOpen());
        }

        // ------------------------------------------------------------------
        // Unity callbacks
        // ------------------------------------------------------------------

        private void Awake()
        {
            EnsureInitialized();
            if (!isRunning)
            {
                canvasGroup.alpha = 0f;
                SetInteractable(false);
            }
        }

        private void Update()
        {
            if (!isRunning)
                return;

            timeLeft = Mathf.Max(timeLeft - Time.unscaledDeltaTime, 0f);

            // Input lepas fokus setiap Enter ditekan; fokuskan lagi supaya player bisa langsung mengetik.
            if (!answerInput.isFocused)
                FocusInput();

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Submit(answerInput.text);
            }

            if (timeLeft <= 0f)
                Finish();
        }

        // ------------------------------------------------------------------
        // Alur soal
        // ------------------------------------------------------------------

        private void FocusInput()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(answerInput.gameObject);
            }
            answerInput.Select();
            answerInput.ActivateInputField();
        }

        private void Submit(string answer)
        {
            if (!isRunning || isChangingQuestion || string.IsNullOrWhiteSpace(answer))
                return;

            PlayFeedback(currentQuestion.IsCorrect(answer) ? PlayCorrect() : PlayWrong());
        }

        private void ShowQuestion(Question question)
        {
            currentQuestion = question;
            questionText.text = question.Text;
            answerInput.text = string.Empty;
            checkMark.rectTransform.localScale = Vector3.zero;
        }

        private void Finish()
        {
            isRunning = false;
            StopAllCoroutines();
            ResetCard();
            SetInteractable(false);
            answerInput.DeactivateInputField();
            StartCoroutine(PlayClose());
            Finished?.Invoke();
        }

        private void SetInteractable(bool value)
        {
            canvasGroup.interactable = value;
            canvasGroup.blocksRaycasts = value;
        }

        // ------------------------------------------------------------------
        // Animasi
        // ------------------------------------------------------------------

        private void PlayFeedback(IEnumerator animation)
        {
            if (feedback != null)
                StopCoroutine(feedback);

            ResetCard();
            feedback = StartCoroutine(animation);
        }

        private IEnumerator PlayOpen()
        {
            yield return Tween.Run(0.35f, t =>
            {
                canvasGroup.alpha = Tween.EaseOutCubic(t);
                content.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Tween.EaseOutBack(t));
            });
            FocusInput();
        }

        private IEnumerator PlayClose()
        {
            yield return Tween.Run(0.25f, t =>
            {
                canvasGroup.alpha = 1f - t;
                content.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t);
            });
        }

        private IEnumerator PlayCorrect()
        {
            isChangingQuestion = true;
            answerInput.readOnly = true;
            SoundManager.Play(SfxID.AnswerCorrect);
            AnsweredCorrectly?.Invoke();

            yield return Tween.Run(0.3f, t =>
            {
                checkMark.rectTransform.localScale = Vector3.one * Tween.EaseOutBack(t);
                questionCard.color = Color.Lerp(correctColor, cardColor, t);
            });
            yield return new WaitForSecondsRealtime(0.25f);

            yield return Tween.Run(0.12f, t => questionText.alpha = 1f - t);
            ShowQuestion(questionBank.GetRandom(currentQuestion));
            yield return Tween.Run(0.2f, t =>
            {
                questionText.alpha = t;
                questionText.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, Tween.EaseOutBack(t));
            });

            answerInput.readOnly = false;
            isChangingQuestion = false;
            FocusInput();
        }

        private IEnumerator PlayWrong()
        {
            answerInput.text = string.Empty;
            SoundManager.Play(SfxID.AnswerWrong);

            yield return Tween.Run(0.45f, t =>
            {
                // Dua kali kedip merah, sambil bergetar yang makin lama makin reda.
                float blink = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f));
                float shake = Mathf.Sin(t * 60f) * 14f * (1f - t);
                questionCard.color = Color.Lerp(cardColor, wrongColor, blink);
                questionCard.rectTransform.anchoredPosition = cardPosition + new Vector2(shake, 0f);
            });
            FocusInput();
        }

        private void ResetCard()
        {
            questionCard.color = cardColor;
            questionCard.rectTransform.anchoredPosition = cardPosition;
            questionText.alpha = 1f;
            questionText.rectTransform.localScale = Vector3.one;
        }
    }
}