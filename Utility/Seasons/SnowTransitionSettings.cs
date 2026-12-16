using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
            public sealed class SnowTransitionSettings
        {
            public float DurationSeconds = 20f;
            public bool UseSmoothStep = true;
            public float SnapThreshold = 0.001f;

            public static SnowTransitionSettings Default => new SnowTransitionSettings();

            public void Sanitize()
            {
                if (float.IsNaN(DurationSeconds) || float.IsInfinity(DurationSeconds) || DurationSeconds < 0.1f)
                    DurationSeconds = 0.1f;
                if (float.IsNaN(SnapThreshold) || float.IsInfinity(SnapThreshold) || SnapThreshold < 0f)
                    SnapThreshold = 0.001f;
            }
        }
}
