using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Fog
{
    /// <summary>
    /// Data-only profile describing how a season's fog density should evolve over time.
    /// Reusable for any custom season that wants dynamic fog behavior.
    /// </summary>
    public sealed class SeasonFogDynamicsProfile
    {
        public float MinDensity { get; set; } = 0.05f;
        public float MaxDensity { get; set; } = 0.22f;
        public float MinStep { get; set; } = 0.015f;
        public float MaxStep { get; set; } = 0.06f;
        public float TransitionMinSeconds { get; set; } = 18f;
        public float TransitionMaxSeconds { get; set; } = 45f;
        public float PulseChance { get; set; } = 0.2f;
        public float PulseMin { get; set; } = 0.06f;
        public float PulseMax { get; set; } = 0.12f;
        public int SwingMinSteps { get; set; } = 2;
        public int SwingMaxSteps { get; set; } = 3;

        public void Sanitize()
        {
            MinDensity = Clamp01Finite(MinDensity, 0.05f);
            MaxDensity = Clamp01Finite(MaxDensity, 0.22f);
            if (MaxDensity < MinDensity)
                MaxDensity = MinDensity;

            MinStep = ClampFinite(MinStep, 0.015f, 0f, 1f);
            MaxStep = ClampFinite(MaxStep, 0.06f, 0f, 1f);
            if (MaxStep < MinStep)
                MaxStep = MinStep;

            TransitionMinSeconds = ClampFinite(TransitionMinSeconds, 18f, 0.1f, 600f);
            TransitionMaxSeconds = ClampFinite(TransitionMaxSeconds, 45f, 0.1f, 600f);
            if (TransitionMaxSeconds < TransitionMinSeconds)
                TransitionMaxSeconds = TransitionMinSeconds;

            PulseChance = ClampFinite(PulseChance, 0.2f, 0f, 1f);
            PulseMin = ClampFinite(PulseMin, 0.06f, 0f, 1f);
            PulseMax = ClampFinite(PulseMax, 0.12f, 0f, 1f);
            if (PulseMax < PulseMin)
                PulseMax = PulseMin;

            if (SwingMinSteps < 1) SwingMinSteps = 1;
            if (SwingMaxSteps < 1) SwingMaxSteps = 1;
            if (SwingMaxSteps < SwingMinSteps) SwingMaxSteps = SwingMinSteps;
        }

        private static float Clamp01Finite(float value, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                value = fallback;
            return Mathf.Clamp01(value);
        }

        private static float ClampFinite(float value, float fallback, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                value = fallback;
            return Mathf.Clamp(value, min, max);
        }
    }
}
