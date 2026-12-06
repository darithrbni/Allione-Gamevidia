using UnityEngine;

namespace SchoolTheTeach.Combat
{
    /// <summary>Menghapus prefab VFX satu kali pakai secara otomatis setelah durasi animasinya selesai.</summary>
    public class OneShotVfx : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float lifetime = 0.35f;
        [SerializeField] private bool unscaledTime;

        private float remaining;

        private void Awake() => remaining = lifetime;

        private void Update()
        {
            remaining -= unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (remaining <= 0f)
                Destroy(gameObject);
        }
    }
}
