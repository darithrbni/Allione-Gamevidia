using UnityEngine;

namespace SchoolTheTeach.Actor
{
    public class CombatStats : MonoBehaviour
    {
        [SerializeField] int baseDamage = 100;

        int bonusDamage;
        float bonusUntil;

        public int Damage => Time.time < bonusUntil ? baseDamage + bonusDamage : baseDamage;

        public void SetBaseDamage(int value) => baseDamage = value;

        public void AddDamageBuff(int amount, float duration)
        {
            bonusDamage = Mathf.Max(bonusDamage, amount);
            bonusUntil = Mathf.Max(bonusUntil, Time.time + duration);
        }
    }
}
