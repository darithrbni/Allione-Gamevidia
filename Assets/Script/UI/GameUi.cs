using SchoolTheTeach.Core;
using SchoolTheTeach.Encounter;
using SchoolTheTeach.Scientia;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SchoolTheTeach.UI
{
    // Mengatur panel pause dan panel hasil. Isi tombolnya ada di ActionPanel masing-masing.
    public class GameUi : MonoBehaviour
    {
        [SerializeField] BlockRunner runner;
        [SerializeField] ActionPanel pausePanel;
        [SerializeField] ActionPanel winPanel;
        [SerializeField] ActionPanel losePanel;

        [Tooltip("Kosongkan untuk mencari otomatis. Pause ditolak selama minigame Scientia berjalan.")]
        [SerializeField] TriviaPanel triviaPanel;

        [Tooltip("Kalau catatan sedang terbuka, Escape menutup catatan dulu, bukan membuka pause.")]
        [SerializeField] CheatsheetUI cheatsheet;

        [SerializeField] KeyCode pauseKey = KeyCode.Escape;

        [Tooltip("Jeda sebelum panel kalah muncul, supaya animasi mati player sempat terlihat.")]
        [SerializeField, Min(0f)] float loseDelay = 1.2f;

        [Tooltip("TODO: isi nama scene main menu setelah scene-nya masuk build settings. Kosong berarti tombolnya cuma menulis log.")]
        [SerializeField] string mainMenuScene = "";

        bool resultShown;
        float scaleBeforePause = 1f;
        float loseAt = -1f;

        void Awake()
        {
            Wire(pausePanel);
            Wire(winPanel);
            Wire(losePanel);
            if (triviaPanel == null) triviaPanel = FindObjectOfType<TriviaPanel>(true);
            TimeDirector.ResetTimeScale();
        }

        void Start()
        {
            if (pausePanel != null) pausePanel.Hide();
            if (winPanel != null) winPanel.Hide();
            if (losePanel != null) losePanel.Hide();
        }

        void OnDestroy()
        {
            if (pausePanel != null) pausePanel.ActionPressed -= Handle;
            if (winPanel != null) winPanel.ActionPressed -= Handle;
            if (losePanel != null) losePanel.ActionPressed -= Handle;
        }

        void Wire(ActionPanel panel)
        {
            if (panel != null) panel.ActionPressed += Handle;
        }

        void Update()
        {
            if (resultShown || runner == null) return;

            if (runner.HasWon)
            {
                ShowResult(winPanel);
                return;
            }

            if (runner.HasLost)
            {
                if (loseAt < 0f) loseAt = Time.unscaledTime + loseDelay;
                if (Time.unscaledTime >= loseAt) ShowResult(losePanel);
                return;
            }

            if (cheatsheet != null && cheatsheet.overlayContainer != null && cheatsheet.overlayContainer.activeInHierarchy)
                return;

            if (Input.GetKeyDown(pauseKey)) TogglePause();
        }

        public void TogglePause()
        {
            if (pausePanel == null) return;

            if (pausePanel.gameObject.activeSelf) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (pausePanel == null) return;

            // minigame Scientia memakai unscaled time, jadi pause di tengahnya bikin timer jalan terus
            if (triviaPanel != null && triviaPanel.IsRunning)
            {
                Debug.Log("[UI] Pause ditolak selama Scientia berjalan.");
                return;
            }

            scaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;

            pausePanel.Show();
            SetPlayerInput(false);
            TimeDirector.SetTimeScale(0f);
        }

        public void Resume()
        {
            if (pausePanel != null) pausePanel.Hide();

            SetPlayerInput(true);
            TimeDirector.SetTimeScale(scaleBeforePause);
        }

        void ShowResult(ActionPanel panel)
        {
            resultShown = true;

            if (pausePanel != null) pausePanel.Hide();
            if (panel != null) panel.Show();

            SetPlayerInput(false);
            TimeDirector.SetTimeScale(0f);
        }

        void Handle(PanelAction action)
        {
            switch (action)
            {
                case PanelAction.Resume:
                    Resume();
                    break;

                case PanelAction.Retry:
                    Restart();
                    break;

                case PanelAction.MainMenu:
                    GoMainMenu();
                    break;

                case PanelAction.Settings:
                    // TODO: sambungkan ke panel settings kalau sudah ada
                    Debug.Log("[UI] Settings belum ada, tombolnya masih placeholder.");
                    break;
            }
        }

        void Restart()
        {
            TimeDirector.ResetTimeScale();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void GoMainMenu()
        {
            if (string.IsNullOrEmpty(mainMenuScene))
            {
                // TODO: isi Main Menu Scene di Inspector GameUi
                Debug.Log("[UI] Main Menu belum disambungkan. Isi field Main Menu Scene di GameUi.");
                return;
            }

            TimeDirector.ResetTimeScale();
            SceneManager.LoadScene(mainMenuScene);
        }

        void SetPlayerInput(bool value)
        {
            foreach (var input in FindObjectsOfType<PlayerMovementInput>()) input.enabled = value;
            foreach (var input in FindObjectsOfType<PlayerAttackInput>()) input.enabled = value;
        }
    }
}
