using UnityEngine;

namespace SchoolTheTeach.Core
{
    /// <summary>Satu-satunya tempat yang mengubah Time.timeScale, sesuai ARCHITECTURE.md.</summary>
    public static class TimeDirector
    {
        private static readonly float normalFixedDeltaTime = Time.fixedDeltaTime;

        public static void SetTimeScale(float scale)
        {
            Time.timeScale = scale;

            // Langkah fisika ikut diperkecil supaya gerakan tetap mulus saat slowmo.
            if (scale > 0f)
                Time.fixedDeltaTime = normalFixedDeltaTime * scale;
        }

        public static void ResetTimeScale() => SetTimeScale(1f);
    }
}
