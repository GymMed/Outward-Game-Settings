using OutwardGameSettings.BepInEx.Configs;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public sealed class WinterSeasonDefinition : CustomSeasonDefinition
    {
        public static readonly WinterSeasonDefinition Instance = new WinterSeasonDefinition();
        private WinterSeasonDefinition() { }

        public override string Id => "Winter";
        public override string Name => "GameSettings_Winter_Season";

        public override Vector2 GetNextSeasonDuration()
        {
            float min = SeasonsConfigs.WinterMinDurationHours?.Value ?? 360f;
            float max = SeasonsConfigs.WinterMaxDurationHours?.Value ?? 480f;
            return new Vector2(min, max);
        }

        protected override void ConfigureSeason(Season season)
        {
            season.SnowEnabled = true;
            season.SnowingEnabled = true;

            season.MaxNightTemperature = TemperatureSteps.Coldest;
            season.MinNightTemperature = TemperatureSteps.Coldest;
            season.MaxDayTemperature = TemperatureSteps.VeryCold;
            season.MinDayTemperature = TemperatureSteps.VeryCold;

            season.FogDensity = 0.02f;
            season.EventThreshold = 1f;

            if (EnvironmentConditions.Instance != null)
                EnvironmentConditions.Instance.MinMaxSnowQuantity = new Vector2(2.5f, 5f);
        }
    }
}
