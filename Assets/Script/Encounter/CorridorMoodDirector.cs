using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SchoolTheTeach.Encounter
{
    public class CorridorMoodDirector : MonoBehaviour
    {
        [Serializable]
        public struct MoodPreset
        {
            public Color colorFilter;
            public float contrast;
            public float saturation;
            public float postExposure;
            public float bloomThreshold;
            public float bloomIntensity;
            public float bloomScatter;
            public float vignetteIntensity;
            public float vignetteSmoothness;
            public Color vignetteColor;
            public Color globalLightColor;
            public float globalLightIntensity;
            public Color windowLightColor;

            public static MoodPreset Lerp(in MoodPreset a, in MoodPreset b, float t)
            {
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                return new MoodPreset
                {
                    colorFilter = Color.Lerp(a.colorFilter, b.colorFilter, s),
                    contrast = Mathf.Lerp(a.contrast, b.contrast, s),
                    saturation = Mathf.Lerp(a.saturation, b.saturation, s),
                    postExposure = Mathf.Lerp(a.postExposure, b.postExposure, s),
                    bloomThreshold = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, s),
                    bloomIntensity = Mathf.Lerp(a.bloomIntensity, b.bloomIntensity, s),
                    bloomScatter = Mathf.Lerp(a.bloomScatter, b.bloomScatter, s),
                    vignetteIntensity = Mathf.Lerp(a.vignetteIntensity, b.vignetteIntensity, s),
                    vignetteSmoothness = Mathf.Lerp(a.vignetteSmoothness, b.vignetteSmoothness, s),
                    vignetteColor = Color.Lerp(a.vignetteColor, b.vignetteColor, s),
                    globalLightColor = Color.Lerp(a.globalLightColor, b.globalLightColor, s),
                    globalLightIntensity = Mathf.Lerp(a.globalLightIntensity, b.globalLightIntensity, s),
                    windowLightColor = Color.Lerp(a.windowLightColor, b.windowLightColor, s),
                };
            }
        }

        [Header("Referensi")]
        [SerializeField] Volume globalVolume;
        [SerializeField] Light2D globalLight;
        [SerializeField] Transform player;
        [SerializeField, Min(1f)] float totalCorridorLength = 230.4f;

        [Tooltip("Nilai < 0 memakai posisi player secara otomatis. Nilai 0..1 memaksa progress mood untuk preview.")]
        [SerializeField, Range(-1f, 1f)] float debugOverrideProgress = -1f;

        [Header("Progresi Mood Kontinu (Awal B -> Tengah A -> Akhir C)")]
        [SerializeField] MoodPreset startCrispFluorescent = new MoodPreset
        {
            colorFilter = new Color(0.93f, 0.99f, 1.05f, 1f),
            contrast = 10f,
            saturation = 6f,
            postExposure = 0.02f,
            bloomThreshold = 0.88f,
            bloomIntensity = 0.36f,
            bloomScatter = 0.52f,
            vignetteIntensity = 0.17f,
            vignetteSmoothness = 0.35f,
            vignetteColor = new Color(0.06f, 0.08f, 0.14f, 1f),
            globalLightColor = new Color(0.91f, 0.96f, 1.02f, 1f),
            globalLightIntensity = 0.82f,
            windowLightColor = new Color(0.92f, 0.97f, 1.00f, 0.30f),
        };

        [SerializeField] MoodPreset midWarmAfternoon = new MoodPreset
        {
            colorFilter = new Color(1.05f, 0.98f, 0.89f, 1f),
            contrast = 12f,
            saturation = 11f,
            postExposure = 0.00f,
            bloomThreshold = 0.84f,
            bloomIntensity = 0.42f,
            bloomScatter = 0.56f,
            vignetteIntensity = 0.22f,
            vignetteSmoothness = 0.38f,
            vignetteColor = new Color(0.12f, 0.08f, 0.05f, 1f),
            globalLightColor = new Color(1.00f, 0.94f, 0.85f, 1f),
            globalLightIntensity = 0.81f,
            windowLightColor = new Color(1.00f, 0.85f, 0.48f, 0.27f),
        };

        [SerializeField] MoodPreset endTenseSunset = new MoodPreset
        {
            colorFilter = new Color(1.04f, 0.94f, 0.84f, 1f),
            contrast = 13f,
            saturation = 10f,
            postExposure = -0.03f,
            bloomThreshold = 0.82f,
            bloomIntensity = 0.44f,
            bloomScatter = 0.60f,
            vignetteIntensity = 0.26f,
            vignetteSmoothness = 0.42f,
            vignetteColor = new Color(0.14f, 0.06f, 0.08f, 1f),
            globalLightColor = new Color(0.99f, 0.87f, 0.75f, 1f),
            globalLightIntensity = 0.78f,
            windowLightColor = new Color(1.00f, 0.72f, 0.38f, 0.28f),
        };

        readonly List<SpriteRenderer> windowSunbeams = new List<SpriteRenderer>();
        VolumeProfile runtimeProfile;
        ColorAdjustments colorAdjustments;
        Bloom bloom;
        Vignette vignette;
        float nextSunbeamRefreshAt;

        public float CurrentProgress { get; private set; }

        void Awake()
        {
            if (globalVolume == null) globalVolume = GetComponent<Volume>();
            if (globalLight == null) globalLight = GetComponentInChildren<Light2D>();
            if (player == null)
            {
                var input = FindFirstObjectByType<PlayerMovementInput>();
                if (input != null) player = input.transform;
            }

            if (globalVolume == null) return;

            runtimeProfile = globalVolume.sharedProfile != null
                ? Instantiate(globalVolume.sharedProfile)
                : ScriptableObject.CreateInstance<VolumeProfile>();
            globalVolume.profile = runtimeProfile;

            colorAdjustments = EnsureComponent<ColorAdjustments>(runtimeProfile);
            bloom = EnsureComponent<Bloom>(runtimeProfile);
            vignette = EnsureComponent<Vignette>(runtimeProfile);

            RefreshWindowSunbeams();
            ApplyAt(0f);
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= nextSunbeamRefreshAt)
                RefreshWindowSunbeams();

            float t = debugOverrideProgress >= 0f
                ? Mathf.Clamp01(debugOverrideProgress)
                : (player != null ? Mathf.Clamp01(player.position.x / totalCorridorLength) : 0f);

            ApplyAt(t);
        }

        public void SetProgressOverride(float progress)
        {
            RefreshWindowSunbeams();
            debugOverrideProgress = progress;
            ApplyAt(progress >= 0f
                ? Mathf.Clamp01(progress)
                : (player != null ? Mathf.Clamp01(player.position.x / totalCorridorLength) : 0f));
        }

        void RefreshWindowSunbeams()
        {
            nextSunbeamRefreshAt = Time.unscaledTime + 0.35f;
            windowSunbeams.Clear();

            var all = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var sr = all[i];
                if (sr != null && sr.gameObject.name.StartsWith("WindowSunbeam_", StringComparison.Ordinal))
                    windowSunbeams.Add(sr);
            }
        }

        void ApplyAt(float t)
        {
            CurrentProgress = Mathf.Clamp01(t);

            MoodPreset p = CurrentProgress <= 0.5f
                ? MoodPreset.Lerp(startCrispFluorescent, midWarmAfternoon, CurrentProgress * 2f)
                : MoodPreset.Lerp(midWarmAfternoon, endTenseSunset, (CurrentProgress - 0.5f) * 2f);

            if (runtimeProfile != null)
            {
                colorAdjustments.colorFilter.Override(p.colorFilter);
                colorAdjustments.contrast.Override(p.contrast);
                colorAdjustments.saturation.Override(p.saturation);
                colorAdjustments.postExposure.Override(p.postExposure);

                bloom.threshold.Override(p.bloomThreshold);
                bloom.intensity.Override(p.bloomIntensity);
                bloom.scatter.Override(p.bloomScatter);

                vignette.intensity.Override(p.vignetteIntensity);
                vignette.smoothness.Override(p.vignetteSmoothness);
                vignette.color.Override(p.vignetteColor);
            }

            if (globalLight != null)
            {
                globalLight.color = p.globalLightColor;
                globalLight.intensity = p.globalLightIntensity;
            }

            for (int i = windowSunbeams.Count - 1; i >= 0; i--)
            {
                var sr = windowSunbeams[i];
                if (sr == null)
                {
                    windowSunbeams.RemoveAt(i);
                    continue;
                }
                sr.color = p.windowLightColor;
            }
        }

        static T EnsureComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T comp))
                comp = profile.Add<T>(true);
            comp.active = true;
            return comp;
        }

        [ContextMenu("Reset Default Presets")]
        public void ResetDefaultPresets()
        {
            startCrispFluorescent = new MoodPreset
            {
                colorFilter = new Color(0.93f, 0.99f, 1.05f, 1f),
                contrast = 10f,
                saturation = 6f,
                postExposure = 0.02f,
                bloomThreshold = 0.88f,
                bloomIntensity = 0.36f,
                bloomScatter = 0.52f,
                vignetteIntensity = 0.17f,
                vignetteSmoothness = 0.35f,
                vignetteColor = new Color(0.06f, 0.08f, 0.14f, 1f),
                globalLightColor = new Color(0.91f, 0.96f, 1.02f, 1f),
                globalLightIntensity = 0.82f,
                windowLightColor = new Color(0.92f, 0.97f, 1.00f, 0.30f),
            };
            midWarmAfternoon = new MoodPreset
            {
                colorFilter = new Color(1.05f, 0.98f, 0.89f, 1f),
                contrast = 12f,
                saturation = 11f,
                postExposure = 0.00f,
                bloomThreshold = 0.84f,
                bloomIntensity = 0.42f,
                bloomScatter = 0.56f,
                vignetteIntensity = 0.22f,
                vignetteSmoothness = 0.38f,
                vignetteColor = new Color(0.12f, 0.08f, 0.05f, 1f),
                globalLightColor = new Color(1.00f, 0.94f, 0.85f, 1f),
                globalLightIntensity = 0.81f,
                windowLightColor = new Color(1.00f, 0.85f, 0.48f, 0.27f),
            };
            endTenseSunset = new MoodPreset
            {
                colorFilter = new Color(1.04f, 0.94f, 0.84f, 1f),
                contrast = 13f,
                saturation = 10f,
                postExposure = -0.03f,
                bloomThreshold = 0.82f,
                bloomIntensity = 0.44f,
                bloomScatter = 0.60f,
                vignetteIntensity = 0.26f,
                vignetteSmoothness = 0.42f,
                vignetteColor = new Color(0.14f, 0.06f, 0.08f, 1f),
                globalLightColor = new Color(0.99f, 0.87f, 0.75f, 1f),
                globalLightIntensity = 0.78f,
                windowLightColor = new Color(1.00f, 0.72f, 0.38f, 0.28f),
            };
        }
    }
}
