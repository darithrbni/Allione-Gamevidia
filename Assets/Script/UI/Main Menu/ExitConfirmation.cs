using UnityEngine;

public class ExitConfirmation : MonoBehaviour
{
    [Header("Referensi UI Overlay")]
    public GameObject exitOverlayPanel;
    public MenuSlider mainMenuSlider;
    public UIHoverEffect exitButtonEffect;

    [Header("Blokir Alt + F4 Saat Overlay Aktif")]
    public bool blockAltF4WhenOpen = true;

    private bool isConfirmingQuit = false;

    void OnEnable()
    {
        Application.wantsToQuit += OnWantsToQuit;
    }

    void OnDisable()
    {
        Application.wantsToQuit -= OnWantsToQuit;
    }

    void Start()
    {
        if (exitOverlayPanel != null)
        {
            exitOverlayPanel.SetActive(false);
        }
    }

    // Otomatis dipanggil Unity saat Alt + F4 atau tombol X jendela ditekan
    private bool OnWantsToQuit()
    {
        // Izinkan keluar jika tombol "Yes" sudah berhasil diklik
        if (isConfirmingQuit) return true;

        // Blokir Alt + F4 jika ExitOverlay sedang terbuka
        if (blockAltF4WhenOpen && exitOverlayPanel != null && exitOverlayPanel.activeInHierarchy)
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SfxID.UI_PaperSlide);
            }
            return false;
        }

        return true;
    }

    // Hubungkan ke On Crumble Complete milik tombol Exit di Main Menu
    public void OpenExitOverlay()
    {
        isConfirmingQuit = false;
        UIHoverEffect.IsGlobalUIActionLocked = true;

        if (mainMenuSlider != null)
        {
            mainMenuSlider.LockAllInteractions();
        }

        if (exitOverlayPanel != null)
        {
            exitOverlayPanel.SetActive(true);
        }
    }

    // Hubungkan ke On Crumble Complete milik tombol "Nvm"
    public void CloseExitOverlay()
    {
        if (exitOverlayPanel != null)
        {
            exitOverlayPanel.SetActive(false);
        }

        UIHoverEffect.IsGlobalUIActionLocked = false;

        if (mainMenuSlider != null)
        {
            mainMenuSlider.UnlockAllInteractions();
        }

        if (exitButtonEffect != null)
        {
            exitButtonEffect.ResetButton();
        }
    }

    // Hubungkan ke On Crumble Complete milik tombol "Yes"
    public void ConfirmQuitGame()
    {
        isConfirmingQuit = true;
        Debug.Log("[ExitConfirmation] Keluar dari game...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}