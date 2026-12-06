using SchoolTheTeach.Core;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Ultimate "Scientia potentia est": dunia melambat, player menjawab soal sampai waktu habis,
    /// tiap jawaban benar menambah satu Wonder Orb, lalu orb ditembakkan ke musuh.
    /// </summary>
    public class ScientiaAbility : MonoBehaviour
    {
        [SerializeField] private KeyCode activationKey = KeyCode.Space;
        [SerializeField, Min(1f)] private float duration = 10f;

        [Tooltip("Mulai dihitung setelah minigame selesai.")]
        [SerializeField, Min(0f)] private float cooldown = 8f;

        [Tooltip("Kecepatan waktu dunia selama menjawab. 0.1 berarti 10% dari normal.")]
        [SerializeField, Range(0.01f, 1f)] private float slowMotionScale = 0.1f;

        [Header("Referensi")]
        [SerializeField] private QuestionBankSO questionBank = null;
        [SerializeField] private TriviaPanel triviaPanel = null;
        [SerializeField] private WonderOrbRing orbRing = null;

        [Tooltip("Kontrol yang dimatikan selama menjawab, mis. PlayerMovementInput dan PlayerAttackInput.")]
        [SerializeField] private Behaviour[] controlsToDisable = null;

        private float readyTime;

        public bool IsActive { get; private set; }
        public bool IsReady => !IsActive && Time.time >= readyTime;

        public float Duration => duration;
        public float Cooldown => cooldown;

        /// <summary>Dipicu dari luar, mis. oleh UI. Sama dengan menekan tombol aktivasi.</summary>
        public void Trigger()
        {
            if (IsReady) Begin();
        }

        private void OnEnable()
        {
            triviaPanel.AnsweredCorrectly += orbRing.SpawnOrb;
            triviaPanel.Finished += End;
        }

        private void OnDisable()
        {
            triviaPanel.AnsweredCorrectly -= orbRing.SpawnOrb;
            triviaPanel.Finished -= End;

            // Jangan sampai dunia tertinggal dalam keadaan slowmo, mis. saat scene berganti.
            if (IsActive)
            {
                IsActive = false;
                TimeDirector.ResetTimeScale();
            }
        }

        private void Update()
        {
            if (IsReady && Input.GetKeyDown(activationKey))
                Begin();
        }

        private void Begin()
        {
            if (questionBank == null || questionBank.IsEmpty)
            {
                Debug.LogWarning("ScientiaAbility: Question Bank belum diisi.", this);
                return;
            }

            IsActive = true;
            SoundManager.Play(SfxID.BrainstormStart);
            SetControlsEnabled(false);
            orbRing.HoldFire();
            TimeDirector.SetTimeScale(slowMotionScale);
            triviaPanel.Open(questionBank, duration);
        }

        private void End()
        {
            IsActive = false;
            TimeDirector.ResetTimeScale();
            SetControlsEnabled(true);
            orbRing.OpenFire();
            readyTime = Time.time + cooldown;
        }

        private void SetControlsEnabled(bool isEnabled)
        {
            foreach (Behaviour control in controlsToDisable)
            {
                if (control != null)
                    control.enabled = isEnabled;
            }
        }
    }
}
