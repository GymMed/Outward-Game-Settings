using System.Collections;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    public static class SeasonWeatherTransitionService
    {
        public static IEnumerator ShiftFogTo(float targetFogDensity, float stepSize = 0.002f, float delaySeconds = 0.2f)
        {
            if (EnvironmentConditions.Instance?.CurrentSeason == null)
                yield break;

            targetFogDensity = Mathf.Clamp(targetFogDensity, 0f, 1f);
            stepSize = Mathf.Max(0.0005f, stepSize);

            while (EnvironmentConditions.Instance?.CurrentSeason != null &&
                   !Mathf.Approximately(EnvironmentConditions.Instance.CurrentSeason.FogDensity, targetFogDensity))
            {
                Season season = EnvironmentConditions.Instance.CurrentSeason;
                float current = season.FogDensity;
                float next = Mathf.MoveTowards(current, targetFogDensity, stepSize);
                season.FogDensity = next;
                yield return new WaitForSeconds(delaySeconds);
            }
        }

        public static IEnumerator ShiftSnowQuantityTo(float targetSnowQuantity, float stepSize = 0.02f, float delaySeconds = 0.2f)
        {
            if (EnvironmentConditions.Instance == null)
                yield break;

            targetSnowQuantity = Mathf.Max(0f, targetSnowQuantity);
            stepSize = Mathf.Max(0.001f, stepSize);

            while (EnvironmentConditions.Instance != null &&
                   !Mathf.Approximately(EnvironmentConditions.Instance.SnowQuantity, targetSnowQuantity))
            {
                EnvironmentConditions env = EnvironmentConditions.Instance;
                env.SnowQuantity = Mathf.MoveTowards(env.SnowQuantity, targetSnowQuantity, stepSize);
                yield return new WaitForSeconds(delaySeconds);
            }
        }
    }
}
