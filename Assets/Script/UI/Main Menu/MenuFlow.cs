using UnityEngine;
using System.Collections;

public class MenuFlow : MonoBehaviour
{
    [Header("Sliders")]
    public MenuSlider mainMenuAnimator;
    public MenuSlider gameModeAnimator;
    public MenuSlider inputNameAnimator;
    public MenuSlider creditsViewportAnimator;
    public MenuSlider creditsBackAnimator;
    public MenuSlider settingsAnimator;

    [Header("Komponen Tambahan")]
    public CreditsRoller creditsRoller;

    [Header("Jeda Transisi Antar Layar")]
    public float transitionDelay = 0.3f;
    public float creditsElementDelay = 0.12f;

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

    public void GoToCredits()
    {
        if (isTransitioning) return;
        if (creditsRoller != null) creditsRoller.StartCredits();
        activeTransition = StartCoroutine(DelayedCreditsSlideIn(transitionDelay));
    }

    public void GoToSettings()
    {
        if (isTransitioning) return;
        activeTransition = StartCoroutine(DelayedSlideIn(settingsAnimator, transitionDelay));
    }

    public void BackToGameMode()
    {
        BackFromInputNameToMainMenu();
    }

    public void BackFromInputNameToMainMenu()
    {
        if (isTransitioning) return;
        if (inputNameAnimator != null) inputNameAnimator.SlideOutAll();
        activeTransition = StartCoroutine(DelayedSlideIn(mainMenuAnimator, transitionDelay));
    }

    public void BackToMainMenu()
    {
        if (isTransitioning) return;
        if (gameModeAnimator != null) gameModeAnimator.SlideOutAll();
        activeTransition = StartCoroutine(DelayedSlideIn(mainMenuAnimator, transitionDelay));
    }

    public void BackFromCreditsToMainMenu()
    {
        if (isTransitioning) return;
        activeTransition = StartCoroutine(DelayedCreditsSlideOut());
    }

    public void BackFromSettingsToMainMenu()
    {
        if (isTransitioning) return;
        if (settingsAnimator != null) settingsAnimator.SlideOutAll();
        activeTransition = StartCoroutine(DelayedSlideIn(mainMenuAnimator, transitionDelay));
    }

    private IEnumerator DelayedCreditsSlideIn(float delay)
    {
        isTransitioning = true;
        yield return new WaitForSeconds(delay);

        if (creditsViewportAnimator != null) creditsViewportAnimator.SlideInAll();

        yield return new WaitForSeconds(creditsElementDelay);

        if (creditsBackAnimator != null) creditsBackAnimator.SlideInAll();
        isTransitioning = false;
    }

    private IEnumerator DelayedCreditsSlideOut()
    {
        isTransitioning = true;

        if (creditsBackAnimator != null) creditsBackAnimator.SlideOutAll();

        yield return new WaitForSeconds(creditsElementDelay);

        if (creditsViewportAnimator != null)
        {
            creditsViewportAnimator.SlideOutAllExcept(null, () =>
            {
                if (creditsRoller != null) creditsRoller.StopAndResetCredits();
            });
        }
        else if (creditsRoller != null)
        {
            creditsRoller.StopAndResetCredits();
        }

        yield return new WaitForSeconds(transitionDelay);
        isTransitioning = false;

        if (mainMenuAnimator != null)
        {
            mainMenuAnimator.SlideInAll();
        }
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