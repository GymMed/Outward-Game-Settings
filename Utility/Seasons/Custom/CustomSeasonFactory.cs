using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public static class CustomSeasonFactory
    {
        public static Season CreateSeasonShell(string name)
        {
            GameObject gameObject = new GameObject(name);
            Season season = gameObject.AddComponent<Season>();
            season.name = name;

            // Smooth in/out blend so weather/visual lerp transitions are not instant.
            season.WinterLerp = CreateSmoothLerpCurve();
            season.AutumnLerp = CreateSmoothLerpCurve();

            season.SnowEnabled = false;
            season.SnowingEnabled = false;
            season.DayTemperatureTransition = new AnimationCurve();
            season.WeatherProgressClamp = new Vector2();
            season.StartMonth = 1;
            season.EndMonth = 3;
            season.EventThreshold = 1f;
            season.FogDensity = 0f;

            season.MaxNightTemperature = TemperatureSteps.Neutral;
            season.MinNightTemperature = TemperatureSteps.Neutral;
            season.MaxDayTemperature = TemperatureSteps.Neutral;
            season.MinDayTemperature = TemperatureSteps.Neutral;

            return season;
        }

        public static AnimationCurve CreateSmoothLerpCurve()
        {
            // 0 -> 1 (ease in), hold, 1 -> 0 (ease out)
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.15f, 1f),
                new Keyframe(0.85f, 1f),
                new Keyframe(1f, 0f)
            );

            for (int i = 0; i < curve.keys.Length; i++)
            {
                curve.keys[i].inWeight = 0.3333f;
                curve.keys[i].outWeight = 0.3333f;
            }

            curve.preWrapMode = WrapMode.ClampForever;
            curve.postWrapMode = WrapMode.ClampForever;
            return curve;
        }

        public static AnimationCurve CreateFlatCurve(float value = 1f)
        {
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f, value));
            for (int i = 0; i < curve.keys.Length; i++)
            {
                curve.keys[i].inWeight = 0.3333f;
                curve.keys[i].outWeight = 0.3333f;
            }
            curve.preWrapMode = WrapMode.ClampForever;
            curve.postWrapMode = WrapMode.ClampForever;
            return curve;
        }
    }
}
