using UnityEngine;

namespace SchoolTheTeach.Test
{
    // Memberi kebal ke Health selama dash berlangsung.
    // Dipisah dari CharacterDash2D supaya file itu tidak perlu diubah.
    [RequireComponent(typeof(Health))]
    public class DashImmunity : MonoBehaviour
    {
        [Tooltip("Tambahan waktu kebal setelah dash selesai, supaya tidak ada celah satu frame.")]
        [SerializeField] float buffer = 0.05f;

        [SerializeField] CharacterDash2D dash;
        Health health;

        void Awake()
        {
            health = GetComponent<Health>();
            if (dash == null) dash = GetComponent<CharacterDash2D>();
        }

        void Update()
        {
            if (dash != null && dash.IsDashing)
                health.SetInvulnerable(Time.deltaTime + buffer);
        }
    }
}
