using UnityEngine;
using System.Collections;

public class MenuFlow : MonoBehaviour
{
    [Header("Sliders")]
    public MenuSlider mainMenuAnimator;
    public MenuSlider gameModeAnimator;
    public MenuSlider inputNameAnimator;

    [Header("Jeda Transisi Antar Layar")]
    public float transitionDelay = 0.3f;

    // 1. Dipanggil setelah tombol New Game remuk
    public void GoToGameMode()
    {
        StartCoroutine(DelayedSlideIn(gameModeAnimator, transitionDelay));
    }

    // 2. Dipanggil setelah tombol Story Mode atau Endless Mode remuk
    public void GoToInputName()
    {
        StartCoroutine(DelayedSlideIn(inputNameAnimator, transitionDelay));
    }

    // (Bonus) Jika nanti ada tombol Back dari Input Name ke Game Mode:
    public void BackToGameMode()
    {
        inputNameAnimator.SlideOutAll();
        StartCoroutine(DelayedSlideIn(gameModeAnimator, transitionDelay));
    }

    // (Bonus) Jika nanti ada tombol Back dari Game Mode ke Main Menu:
    public void BackToMainMenu()
    {
        gameModeAnimator.SlideOutAll();
        StartCoroutine(DelayedSlideIn(mainMenuAnimator, transitionDelay));
    }

    private IEnumerator DelayedSlideIn(MenuSlider targetController, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (targetController != null)
        {
            targetController.SlideInAll();
        }
    }
}