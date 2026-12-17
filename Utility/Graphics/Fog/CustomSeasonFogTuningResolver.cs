using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Custom;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class CustomSeasonFogTuningResolver
    {
        public static CustomSeasonFogTuning Resolve(Season season, FogQualityProfile profile)
        {
            CustomSeasonFogTuning tuning = new CustomSeasonFogTuning();

            string name = SeasonsManager.GetCustomSeasonName(season);
            if (string.IsNullOrEmpty(name))
            {
                SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
                name = identity?.EffectiveCustomSeasonName;
            }
            if (string.IsNullOrEmpty(name))
                return tuning;

            if (name == CustomSeasonRegistry.FoggySpirits.Name)
            {
                tuning.EnableMistBlur = true;
                tuning.EnableSkyFogLock = true;
                tuning.DynamicDistanceFogEnabled = FogQualityConfigs.FoggySpiritsDynamicDistanceFogEnabled?.Value ?? true;
                tuning.DynamicFogMinDensity = SeasonsConfigs.FoggySpiritsFogMinDensity?.Value ?? 0.005f;
                tuning.DynamicFogMaxDensity = SeasonsConfigs.FoggySpiritsFogMaxDensity?.Value ?? 0.28f;

                tuning.DistanceFogDensityAtMin = FogQualityConfigs.FoggySpiritsDistanceFogDensityAtLow?.Value ?? 0.005f;
                tuning.DistanceFogDensityAtMax = FogQualityConfigs.FoggySpiritsDistanceFogDensityAtHigh?.Value ?? 0.10f;
                tuning.DistanceFogEndAtMin = FogQualityConfigs.CustomSeasonDistanceFogEndDistanceAtLow?.Value ?? 220f;
                tuning.DistanceFogEndAtMax = FogQualityConfigs.CustomSeasonDistanceFogEndDistanceAtHigh?.Value ?? 85f;
                tuning.SkyboxFogAtMin = FogQualityConfigs.FoggySpiritsFogSkyboxAtLow?.Value ?? 0.30f;
                tuning.SkyboxFogAtMax = FogQualityConfigs.FoggySpiritsFogSkyboxAtHigh?.Value ?? 1.0f;

                // Sky fog fills the upper screen (TOD_Sky.Atmosphere.Fogginess). Dynamic with same t.
                tuning.SkyFogginessAtMin = FogQualityConfigs.FoggySpiritsSkyFogginessAtLow?.Value ?? 0.30f;
                tuning.SkyFogginessAtMax = FogQualityConfigs.FoggySpiritsSkyFogginessAtHigh?.Value ?? 1.0f;

                tuning.MistColorR = FogQualityConfigs.FoggySpiritsMistColorR?.Value ?? 0.86f;
                tuning.MistColorG = FogQualityConfigs.FoggySpiritsMistColorG?.Value ?? 0.88f;
                tuning.MistColorB = FogQualityConfigs.FoggySpiritsMistColorB?.Value ?? 0.90f;
                tuning.MistColorBlendAtMin = FogQualityConfigs.FoggySpiritsMistColorBlendAtLow?.Value ?? 0.10f;
                tuning.MistColorBlendAtMax = FogQualityConfigs.FoggySpiritsMistColorBlendAtHigh?.Value ?? 0.75f;
                tuning.MistMinLuminance = FogQualityConfigs.CustomSeasonMistMinLuminance?.Value ?? 0.45f;

                tuning.NearBodyScatteringDensityAtMin = FogQualityConfigs.FoggySpiritsNearBodyScatteringDensityAtLow?.Value ?? 0.0f;
                tuning.NearBodyScatteringDensityAtMax = FogQualityConfigs.FoggySpiritsNearBodyScatteringDensityAtHigh?.Value ?? 0.12f;

                tuning.NearBodyHeightFogHeight = FogQualityConfigs.FoggySpiritsNearBodyHeightFogHeight?.Value ?? 0f;
                tuning.NearBodyHeightFogDensityAtMin = FogQualityConfigs.FoggySpiritsNearBodyHeightDensityAtLow?.Value ?? 0.0f;
                tuning.NearBodyHeightFogDensityAtMax = FogQualityConfigs.FoggySpiritsNearBodyHeightDensityAtHigh?.Value ?? 0.02f;
            }
            else if (name == CustomSeasonRegistry.GreatWar.Name)
            {
                tuning.DynamicDistanceFogEnabled = false;
                tuning.DistanceFogDensityAtMin = FogQualityConfigs.GreatWarDistanceFogDensity?.Value ?? 0.001f;
                tuning.DistanceFogDensityAtMax = FogQualityConfigs.GreatWarDistanceFogDensity?.Value ?? 0.001f;
                tuning.SkyboxFogAtMin = FogQualityConfigs.GreatWarFogSkybox?.Value ?? 0.05f;
                tuning.SkyboxFogAtMax = FogQualityConfigs.GreatWarFogSkybox?.Value ?? 0.05f;
                // Great War is intentionally dry/clear.
                tuning.SkyFogginessAtMin = 0f;
                tuning.SkyFogginessAtMax = 0.02f;
                tuning.MistColorBlendAtMin = 0f;
                tuning.MistColorBlendAtMax = 0f;
            }
            else if (name == CustomSeasonRegistry.Winter.Name)
            {
                tuning.DynamicDistanceFogEnabled = false;
                tuning.DistanceFogDensityAtMin = FogQualityConfigs.WinterDistanceFogDensity?.Value ?? 0.01f;
                tuning.DistanceFogDensityAtMax = FogQualityConfigs.WinterDistanceFogDensity?.Value ?? 0.01f;
                tuning.SkyboxFogAtMin = FogQualityConfigs.WinterFogSkybox?.Value ?? 0.25f;
                tuning.SkyboxFogAtMax = FogQualityConfigs.WinterFogSkybox?.Value ?? 0.25f;
                tuning.SkyFogginessAtMin = 0.05f;
                tuning.SkyFogginessAtMax = 0.20f;
                tuning.MistColorBlendAtMin = 0f;
                tuning.MistColorBlendAtMax = 0.10f;
            }

            return tuning;
        }
    }
}
