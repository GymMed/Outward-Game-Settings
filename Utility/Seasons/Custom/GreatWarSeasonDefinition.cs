using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public sealed class GreatWarSeasonDefinition : CustomSeasonDefinition
    {
        public static readonly GreatWarSeasonDefinition Instance = new GreatWarSeasonDefinition();
        private GreatWarSeasonDefinition() { }

        public override string Id => "GreatWar";
        public override string Name => "GameSettings_Great_War_Season";

        public override Vector2 GetNextSeasonDuration()
        {
            float min = SeasonsConfigs.GreatWarMinDurationHours?.Value ?? 72f;
            float max = SeasonsConfigs.GreatWarMaxDurationHours?.Value ?? 120f;
            return new Vector2(min, max);
        }

        protected override void ConfigureSeason(Season season)
        {
            season.SnowEnabled = true;
            season.SnowingEnabled = true;

            season.MaxNightTemperature = TemperatureSteps.Cold;
            season.MinNightTemperature = TemperatureSteps.Neutral;
            season.MaxDayTemperature = TemperatureSteps.Warm;
            season.MinDayTemperature = TemperatureSteps.Fresh;

            // Atmosphere (kept very low so Great War reads as dry/ashen, not fog-heavy)
            season.FogDensity = 0.003f;
            season.EventThreshold = 1.0f;
        }

        public override void OnHour(Season season)
        {
#if DEBUG
            OutwardGameSettings.LogMessage("GreatWarSeasonDefinition@OnHour hourly tick routed through EnemyWaveManager.");
#endif
            EnemyWaveManager.Instance.TrySpawnGreatWarHourlyEncounter();
        }
    }
}
