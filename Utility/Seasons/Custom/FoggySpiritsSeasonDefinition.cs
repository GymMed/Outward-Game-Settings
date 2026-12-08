using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public sealed class FoggySpiritsSeasonDefinition : CustomSeasonDefinition
    {
        public static readonly FoggySpiritsSeasonDefinition Instance = new FoggySpiritsSeasonDefinition();
        private FoggySpiritsSeasonDefinition() { }

        public override string Id => "FoggySpirits";
        public override string Name => "GameSettings_Foggy_Spirits_Season";

        public override Vector2 GetNextSeasonDuration()
        {
            float min = SeasonsConfigs.FoggySpiritsMinDurationHours?.Value ?? 240f;
            float max = SeasonsConfigs.FoggySpiritsMaxDurationHours?.Value ?? 360f;
            return new Vector2(min, max);
        }

        protected override void ConfigureSeason(Season season)
        {
            season.SnowEnabled = true;
            season.SnowingEnabled = true;

            season.MaxNightTemperature = TemperatureSteps.VeryCold;
            season.MinNightTemperature = TemperatureSteps.Cold;
            season.MaxDayTemperature = TemperatureSteps.VeryHot;
            season.MinDayTemperature = TemperatureSteps.Warm;

            season.FogDensity = 0.1f;
            season.EventThreshold = 0.5f;
        }

        public override void OnHour(Season season)
        {
            if (season == null)
                return;

            float lowestFog = Mathf.Clamp(season.FogDensity - 0.05f, 0f, 0.2f);
            float highestFog = Mathf.Clamp(season.FogDensity + 0.05f, 0f, 0.2f);
            int shouldIncrease = UnityEngine.Random.Range(0, 2); // 0 or 1
            float minChange = 0.015f;
            float nextFog = shouldIncrease == 1
                ? UnityEngine.Random.Range(Mathf.Min(season.FogDensity + minChange, highestFog), highestFog)
                : UnityEngine.Random.Range(lowestFog, Mathf.Max(lowestFog, season.FogDensity - minChange));

            OutwardGameSettings.LogMessage("Setting fog by Foggy Spirits season.");
            EnemyWaveManager.Instance.StartCoroutine(SeasonWeatherTransitionService.ShiftFogTo(nextFog));
        }
    }
}
