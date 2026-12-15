using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class CustomSeasonFogDynamics
    {
        public static float ResolveT(Season season, CustomSeasonFogTuning tuning)
        {
            if (tuning == null)
                return 0f;

            float min = Mathf.Clamp01(tuning.DynamicFogMinDensity);
            float max = Mathf.Clamp(tuning.DynamicFogMaxDensity, min + 0.001f, 1f);
            float fog = season != null ? Mathf.Clamp01(season.FogDensity) : min;
            return Mathf.InverseLerp(min, max, fog);
        }

        public static float Lerp(float min, float max, float t)
        {
            return Mathf.Lerp(min, max, Mathf.Clamp01(t));
        }

        /// <summary>
        /// Shapes fog intensity so upper-screen mist appears earlier than linear progression.
        /// </summary>
        public static float ShapeSky(float t)
        {
            return Mathf.Pow(Mathf.Clamp01(t), 0.55f);
        }

        /// <summary>
        /// Shapes distance fog slightly earlier/heavier for dense whiteout feel.
        /// </summary>
        public static float ShapeDistance(float t)
        {
            return Mathf.Pow(Mathf.Clamp01(t), 0.75f);
        }
    }
}
