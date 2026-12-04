using SchoolTheTeach.Encounter;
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

        [SerializeField] KeyCode pauseKey = KeyCode.Escape;

        [Tooltip("TODO: isi nama scene main menu setelah scene-nya masuk build settings. Kosong berarti tombolnya cuma menulis log.")]
        [SerializeField] string mainMenuScene = "";

        bool resultShown;

        void Awake()
        {
            Wire(pausePanel);
            Wire(winPanel);
            Wire(losePanel);
            Time.timeScale = 1f;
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
                ShowResult(losePanel);
                return;
            }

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

            pausePanel.Show();
            SetPlayerInput(false);
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (pausePanel != null) pausePanel.Hide();

            SetPlayerInput(true);
            Time.timeScale = 1f;
        }

        void ShowResult(ActionPanel panel)
        {
            resultShown = true;

            if (pausePanel != null) pausePanel.Hide();
            if (panel != null) panel.Show();

            SetPlayerInput(false);
            Time.timeScale = 0f;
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
            Time.timeScale = 1f;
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

            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }

        void SetPlayerInput(bool value)
        {
            foreach (var input in FindObjectsOfType<PlayerMovementInput>()) input.enabled = value;
            foreach (var input in FindObjectsOfType<PlayerAttackInput>()) input.enabled = value;
        }
    }
}
