using UnityEngine;

namespace SchoolTheTeach.Test
{
    // Menyambungkan HP player ke HealthBarUI milik Darith, yang punya HP sendiri.
    // Nilai di bar tetap dipakai untuk animasi, tapi sumber angkanya Health.
    public class PlayerHealthLink : MonoBehaviour
    {
        [SerializeField] Health health;
        [SerializeField] HealthBarUI bar;

        int lastHealth;

        void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (health != null) health.HealthChanged += Sync;
        }

        void OnDestroy()
        {
            if (health != null) health.HealthChanged -= Sync;
        }

        void Start() => StartCoroutine(InitNextFrame());

        // Ditunda satu frame supaya HealthBarUI.Start (ResetHP) sudah jalan lebih dulu.
        System.Collections.IEnumerator InitNextFrame()
        {
            yield return null;

            if (bar == null || health == null) yield break;

            bar.maxHP = health.MaxHealth;
            bar.ResetHP();
            lastHealth = health.MaxHealth;

            if (health.CurrentHealth < health.MaxHealth)
                bar.TakeDamage(health.MaxHealth - health.CurrentHealth);

            lastHealth = health.CurrentHealth;
        }

        void Sync()
        {
            if (bar == null || health == null) return;

            bar.maxHP = health.MaxHealth;

            int delta = lastHealth - health.CurrentHealth;
            lastHealth = health.CurrentHealth;

            if (delta > 0) bar.TakeDamage(delta);
            else if (delta < 0) bar.Heal(-delta);
        }
    }
}
