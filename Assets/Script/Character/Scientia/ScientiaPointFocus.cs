using System.Collections;
using SchoolTheTeach.Character;
using SchoolTheTeach.Core;
using SchoolTheTeach.Encounter;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Efek dramatis saat Wonder Orb mengunci target:
    /// dunia melambat, kamera zoom fokus ke player sebelum animasi menunjuk,
    /// input player dinonaktifkan sementara, dan animator player tetap berjalan unscaled.
    /// </summary>
    public class ScientiaPointFocus : MonoBehaviour
    {
        [Header("Referensi (kosongkan untuk cari otomatis)")]
        [SerializeField] private WonderOrbRing orbRing;
        [SerializeField] private ScientiaAbility scientia;
        [SerializeField] private ActorAnimator actorAnimator;
        [SerializeField] private Animator playerAnimator;
        [SerializeField] private CharacterMovement2D movement;
        [SerializeField] private PlayerMovementInput movementInput;
        [SerializeField] private PlayerAttackInput attackInput;
        [SerializeField] private Health health;
        [SerializeField] private CameraFollow cameraFollow;

        [Header("Timing & Slow-Mo (detik unscaled)")]
        [SerializeField, Min(0f)] private float prePointLead = 0.15f;
        [SerializeField, Min(0.1f)] private float pointDuration = 1.18f;
        [SerializeField, Range(0.01f, 1f)] private float slowMotionScale = 0.12f;

        [Header("Fokus Kamera")]
        [SerializeField, Min(0.5f)] private float zoomOrthoSize = 2.5f;
        [SerializeField] private Vector2 focusOffset = new Vector2(0f, 0.8f);
        [SerializeField, Min(0.01f)] private float zoomInSmoothTime = 0.12f;
        [SerializeField, Min(0.01f)] private float zoomOutSmoothTime = 0.18f;

        private Coroutine focusRoutine;
        private bool isFocusing;
        private bool savedMovementEnabled;
        private bool savedAttackEnabled;
        private AnimatorUpdateMode savedUpdateMode = AnimatorUpdateMode.Normal;
        private bool hasSavedState;

        private void Awake()
        {
            if (orbRing == null) orbRing = GetComponentInChildren<WonderOrbRing>(true);
            if (scientia == null) scientia = GetComponent<ScientiaAbility>();
            if (actorAnimator == null) actorAnimator = GetComponentInChildren<ActorAnimator>(true);
            if (playerAnimator == null && actorAnimator != null) playerAnimator = actorAnimator.GetComponent<Animator>();
            if (playerAnimator == null) playerAnimator = GetComponentInChildren<Animator>(true);
            if (movement == null) movement = GetComponent<CharacterMovement2D>();
            if (movementInput == null) movementInput = GetComponent<PlayerMovementInput>();
            if (attackInput == null) attackInput = GetComponent<PlayerAttackInput>();
            if (health == null) health = GetComponent<Health>();
            if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();
        }

        private void OnEnable()
        {
            if (orbRing != null) orbRing.TargetLocked += OnTargetLocked;
            if (health != null) health.Died += OnPlayerDied;
        }

        private void OnDisable()
        {
            if (orbRing != null) orbRing.TargetLocked -= OnTargetLocked;
            if (health != null) health.Died -= OnPlayerDied;

            RestoreImmediately();
        }

        private void OnPlayerDied() => RestoreImmediately();

        private void OnTargetLocked(Vector2 targetPosition)
        {
            if (isFocusing) return;
            if (health != null && health.IsDead) return;
            if (scientia != null && scientia.IsActive) return;

            if (cameraFollow == null)
                cameraFollow = FindObjectOfType<CameraFollow>();

            focusRoutine = StartCoroutine(PlayDramaticPoint(targetPosition));
        }

        private IEnumerator PlayDramaticPoint(Vector2 targetPosition)
        {
            isFocusing = true;
            BeginFocusState(targetPosition);

            if (prePointLead > 0f)
                yield return new WaitForSecondsRealtime(prePointLead);

            if (playerAnimator != null)
            {
                savedUpdateMode = playerAnimator.updateMode;
                playerAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }

            actorAnimator?.TriggerPoint();

            if (pointDuration > 0f)
                yield return new WaitForSecondsRealtime(pointDuration);

            focusRoutine = null;
            RestoreImmediately();
        }

        private void BeginFocusState(Vector2 targetPosition)
        {
            savedMovementEnabled = movementInput != null && movementInput.enabled;
            savedAttackEnabled = attackInput != null && attackInput.enabled;
            savedUpdateMode = playerAnimator != null ? playerAnimator.updateMode : AnimatorUpdateMode.Normal;
            hasSavedState = true;

            attackInput?.CancelAim();
            if (movementInput != null) movementInput.enabled = false;
            if (attackInput != null) attackInput.enabled = false;
            movement?.Stop();

            float horizontalDir = targetPosition.x - transform.position.x;
            actorAnimator?.FaceDirection(horizontalDir);

            TimeDirector.SetTimeScale(slowMotionScale);
            cameraFollow?.SetFocus(transform, focusOffset, zoomOrthoSize, zoomInSmoothTime);
        }

        private void RestoreImmediately()
        {
            if (focusRoutine != null)
            {
                StopCoroutine(focusRoutine);
                focusRoutine = null;
            }

            if (!isFocusing && !hasSavedState)
                return;

            isFocusing = false;

            if (playerAnimator != null)
                playerAnimator.updateMode = hasSavedState ? savedUpdateMode : AnimatorUpdateMode.Normal;

            cameraFollow?.ClearFocus(zoomOutSmoothTime);

            if (scientia == null || !scientia.IsActive)
            {
                TimeDirector.ResetTimeScale();

                bool canRestoreInput = health == null || !health.IsDead;
                if (canRestoreInput && hasSavedState)
                {
                    if (movementInput != null) movementInput.enabled = savedMovementEnabled;
                    if (attackInput != null) attackInput.enabled = savedAttackEnabled;
                }
            }

            hasSavedState = false;
        }
    }
}
