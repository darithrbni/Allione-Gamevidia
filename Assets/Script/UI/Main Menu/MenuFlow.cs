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

    private Coroutine activeTransition;
    private bool isTransitioning = false;

    public void GoToGameMode()
    {
        if (isTransitioning) return;
        activeTransition = StartCoroutine(DelayedSlideIn(gameModeAnimator, transitionDelay));
    }

    public void GoToInputName()
    {
        if (isTransitioning) return;
        activeTransition = StartCoroutine(DelayedSlideIn(inputNameAnimator, transitionDelay));
    }

    public void BackToGameMode()
    {
        if (isTransitioning) return;
        if (inputNameAnimator != null) inputNameAnimator.SlideOutAll();
        activeTransition = StartCoroutine(DelayedSlideIn(gameModeAnimator, transitionDelay));
    }

    public void BackToMainMenu()
    {
        if (isTransitioning) return;
        if (gameModeAnimator != null) gameModeAnimator.SlideOutAll();
        activeTransition = StartCoroutine(DelayedSlideIn(mainMenuAnimator, transitionDelay));
    }

    private IEnumerator DelayedSlideIn(MenuSlider targetController, float delay)
    {
        isTransitioning = true;
        yield return new WaitForSeconds(delay);
        isTransitioning = false;

        if (targetController != null)
        {
            targetController.SlideInAll();
        }
    }
}