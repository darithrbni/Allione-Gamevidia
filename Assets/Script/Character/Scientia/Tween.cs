using System;
using System.Collections;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>Animasi kecil berbasis unscaled time, supaya tetap jalan saat dunia slowmo.</summary>
    public static class Tween
    {
        public static IEnumerator Run(float duration, Action<float> step)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                step(elapsed / duration);
                yield return null;
            }

            step(1f);
        }

        /// <summary>Melewati target sedikit lalu kembali, memberi kesan "memantul".</summary>
        public static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            float u = t - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        public static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }
    }
}
