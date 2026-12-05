using SchoolTheTeach.Scientia;
using UnityEngine;

namespace SchoolTheTeach.Test
{
    // Bar brainstorm jadi tampilan dari ScientiaAbility, bukan pemilik mekanik.
    // Input Spasi di bar dimatikan, jadi tidak ada dua sistem yang berebut tombol yang sama.
    public class ScientiaBarLink : MonoBehaviour
    {
        [SerializeField] ScientiaAbility ability;
        [SerializeField] BrainstormBarUI bar;

        bool wasActive;

        void Start()
        {
            if (bar == null || ability == null) return;

            bar.activateKey = KeyCode.None;
            bar.autoCharge = true;
            bar.chargeDuration = ability.Cooldown;
            bar.activeDuration = ability.Duration;
        }

        void Update()
        {
            if (bar == null || ability == null) return;

            bool active = ability.IsActive;
            if (active && !wasActive) bar.ActivateBrainstorm();
            wasActive = active;
        }
    }
}
