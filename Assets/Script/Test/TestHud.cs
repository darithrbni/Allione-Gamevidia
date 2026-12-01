using SchoolTheTeach.Actor;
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
        [SerializeField] HealthComponent playerTarget;
        [SerializeField] float debugDamage = 500f;

        void Awake()
        {
            if (killButton != null && runner != null)
                killButton.onClick.AddListener(runner.KillEnemiesInCurrentBlock);
        }

        void Update()
        {
            if (runner == null || runner.CurrentBlock == null) return;

            if (playerTarget != null && Input.GetKeyDown(KeyCode.H))
                playerTarget.TakeDamage(new DamageInfo(debugDamage, gameObject, playerTarget.transform.position, Vector2.zero));

            if (blockLabel != null)
            {
                if (runner.HasWon) blockLabel.text = "WIN";
                else if (runner.HasLost) blockLabel.text = "LOSE";
                else blockLabel.text = $"Block {runner.CurrentIndex + 1}/{runner.BlockCount}";
            }

            if (enemyLabel != null)
            {
                float hp = playerTarget != null ? playerTarget.Current : 0f;
                enemyLabel.text = $"Enemies {runner.AliveInCurrent}   HP {Mathf.CeilToInt(hp)}";
            }
        }
    }
}
