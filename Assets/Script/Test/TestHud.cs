using SchoolTheTeach.Combat;
using SchoolTheTeach.Encounter;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolTheTeach.Test
{
    public class TestHud : MonoBehaviour
    {
        [SerializeField] BlockRunner runner;
        [SerializeField] Text blockLabel;
        [SerializeField] Text enemyLabel;
        [SerializeField] Button killButton;
        [Tooltip("Kosongkan untuk mencari Health player di scene. Musuh memakai HealthComponent, jadi yang ketemu pasti player.")]
        [SerializeField] Health playerTarget;
        [SerializeField] float debugDamage = 500f;

        void Awake()
        {
            if (killButton != null && runner != null)
                killButton.onClick.AddListener(runner.KillEnemiesInCurrentBlock);
        }

        void Start()
        {
            if (playerTarget == null) playerTarget = FindObjectOfType<Health>();

            // label HP lebih panjang dari kotak bawaan, jadi teksnya dibiarkan melebar
            if (enemyLabel != null)
            {
                enemyLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

                if (enemyLabel.transform.parent is RectTransform panel)
                    panel.sizeDelta = new Vector2(430f, panel.sizeDelta.y);
            }
        }

        void Update()
        {
            if (runner == null || runner.CurrentBlock == null) return;

            if (playerTarget != null && Input.GetKeyDown(KeyCode.H))
                playerTarget.TakeDamage(Mathf.RoundToInt(debugDamage));

            if (blockLabel != null)
            {
                if (runner.HasWon) blockLabel.text = "WIN";
                else if (runner.HasLost) blockLabel.text = "LOSE";
                else blockLabel.text = $"Block {runner.CurrentIndex + 1}/{runner.BlockCount}";
            }

            if (enemyLabel != null)
            {
                string hp = playerTarget != null ? $"{playerTarget.CurrentHealth}/{playerTarget.MaxHealth}" : "-";
                enemyLabel.text = $"Enemies {runner.AliveInCurrent}   HP {hp}";
            }
        }
    }
}
