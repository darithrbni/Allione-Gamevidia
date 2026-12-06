using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Pop up minigame Scientia: menampilkan soal, memeriksa jawaban, dan menghitung mundur.
    /// Tampilannya bebas diubah di Inspector; animasi selalu bergerak relatif terhadap desain itu.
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
        [SerializeField] private Image timerFill = null;
        [SerializeField] private TMP_Text timerText = null;

        [Header("Warna")]
        [SerializeField] private Color correctColor = new Color(0.6f, 1f, 0.65f);
        [SerializeField] private Color wrongColor = new Color(1f, 0.45f, 0.45f);
        [SerializeField] private Color timerFullColor = new Color(0.4f, 0.85f, 1f);
        [SerializeField] private Color timerEmptyColor = new Color(1f, 0.35f, 0.35f);

        [Header("Animasi")]
        [SerializeField, Min(0.01f)] private float openDuration = 0.35f;
        [SerializeField, Min(0.01f)] private float closeDuration = 0.25f;

        [Tooltip("Lama centang terlihat sebelum soal berikutnya muncul (detik).")]
        [SerializeField, Min(0f)] private float nextQuestionDelay = 0.25f;

        [Tooltip("Jarak getar kartu soal saat jawaban salah (pixel).")]
        [SerializeField, Min(0f)] private float shakeStrength = 14f;

        [Tooltip("Sisa detik saat angka timer mulai berdenyut merah.")]
        [SerializeField, Min(0f)] private float warningTime = 3f;

        public event Action AnsweredCorrectly;
        public event Action Finished;

        private CanvasGroup canvasGroup;
        private QuestionBankSO questionBank;
        private Question currentQuestion;
        private Coroutine feedback;
        private float duration;
        private float timeLeft;
        private bool isRunning;

        /// <summary>Dipakai GameUi untuk menolak pause selama minigame berjalan.</summary>
        public bool IsRunning => isRunning;
        private bool isChangingQuestion;

        // Desain dari Inspector, dicatat saat Awake supaya animasi tidak menimpanya.
        private Color cardColor;
        private Vector2 cardPosition;
        private Vector3 contentScale;
        private Vector3 questionTextScale;
        private float questionTextAlpha;
        private Vector3 checkMarkScale;
        private Color timerTextColor;
        private Vector3 timerTextScale;

        // ------------------------------------------------------------------
        // API publik
        // ------------------------------------------------------------------

        public void Open(QuestionBankSO bank, float seconds)
        {
            gameObject.SetActive(true);

            questionBank = bank;
            duration = seconds;
            timeLeft = seconds;
            isRunning = true;
            isChangingQuestion = false;
            answerInput.readOnly = false;

            StopAllCoroutines();
            ResetCard();
            ShowQuestion(bank.GetRandom());
            SetInteractable(true);
            StartCoroutine(PlayOpen());
        }

        // ------------------------------------------------------------------
        // Unity callbacks
        // ------------------------------------------------------------------

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            cardColor = questionCard.color;
            cardPosition = questionCard.rectTransform.anchoredPosition;
            contentScale = content.localScale;
            questionTextScale = questionText.rectTransform.localScale;
            questionTextAlpha = questionText.alpha;
            checkMarkScale = checkMark.rectTransform.localScale;
            timerTextColor = timerText.color;
            timerTextScale = timerText.rectTransform.localScale;

            answerInput.onSubmit.AddListener(Submit);
            canvasGroup.alpha = 0f;
            SetInteractable(false);
        }

        private void Update()
        {
            if (!isRunning)
                return;

            timeLeft = Mathf.Max(timeLeft - Time.unscaledDeltaTime, 0f);
            UpdateTimer();

            // Input lepas fokus setiap Enter ditekan; fokuskan lagi supaya player bisa langsung mengetik.
            if (!answerInput.isFocused)
                answerInput.ActivateInputField();

            if (timeLeft <= 0f)
                Finish();
        }

        // ------------------------------------------------------------------
        // Alur soal
        // ------------------------------------------------------------------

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

        private void UpdateTimer()
        {
            float ratio = timeLeft / duration;
            timerFill.fillAmount = ratio;
            timerFill.color = Color.Lerp(timerEmptyColor, timerFullColor, ratio);
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();

            // Saat waktu hampir habis, angka membesar di tiap pergantian detik lalu mengecil lagi.
            bool isWarning = timeLeft <= warningTime;
            float pulse = isWarning ? 1f + 0.3f * (timeLeft % 1f) : 1f;
            timerText.rectTransform.localScale = timerTextScale * pulse;
            timerText.color = isWarning ? timerEmptyColor : timerTextColor;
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
            yield return Tween.Run(openDuration, t =>
            {
                canvasGroup.alpha = Tween.EaseOutCubic(t);
                content.localScale = contentScale * Mathf.LerpUnclamped(0.6f, 1f, Tween.EaseOutBack(t));
            });
        }

        private IEnumerator PlayClose()
        {
            yield return Tween.Run(closeDuration, t =>
            {
                canvasGroup.alpha = 1f - t;
                content.localScale = contentScale * Mathf.Lerp(1f, 0.85f, t);
            });
        }

        private IEnumerator PlayCorrect()
        {
            isChangingQuestion = true;
            answerInput.readOnly = true;
            AnsweredCorrectly?.Invoke();

            yield return Tween.Run(0.3f, t =>
            {
                checkMark.rectTransform.localScale = checkMarkScale * Tween.EaseOutBack(t);
                questionCard.color = Color.Lerp(correctColor, cardColor, t);
            });
            yield return new WaitForSecondsRealtime(nextQuestionDelay);

            yield return Tween.Run(0.12f, t => questionText.alpha = questionTextAlpha * (1f - t));
            ShowQuestion(questionBank.GetRandom(currentQuestion));
            yield return Tween.Run(0.2f, t =>
            {
                questionText.alpha = questionTextAlpha * t;
                questionText.rectTransform.localScale = questionTextScale * Mathf.LerpUnclamped(0.8f, 1f, Tween.EaseOutBack(t));
            });

            answerInput.readOnly = false;
            isChangingQuestion = false;
        }

        private IEnumerator PlayWrong()
        {
            answerInput.text = string.Empty;

            yield return Tween.Run(0.45f, t =>
            {
                // Dua kali kedip merah, sambil bergetar yang makin lama makin reda.
                float blink = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f));
                float shake = Mathf.Sin(t * 60f) * shakeStrength * (1f - t);
                questionCard.color = Color.Lerp(cardColor, wrongColor, blink);
                questionCard.rectTransform.anchoredPosition = cardPosition + new Vector2(shake, 0f);
            });
        }

        private void ResetCard()
        {
            questionCard.color = cardColor;
            questionCard.rectTransform.anchoredPosition = cardPosition;
            questionText.alpha = questionTextAlpha;
            questionText.rectTransform.localScale = questionTextScale;
        }
    }
}
