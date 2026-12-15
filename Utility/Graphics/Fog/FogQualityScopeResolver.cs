using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class FogQualityScopeResolver
    {
        public static bool IsCurrentSeasonInScope(Season season)
        {
            SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
            bool isCustomSeason = identity.IsCustomSeason;

            // Fallback to explicit season object if resolver couldn't determine (defensive).
            if (!isCustomSeason && season != null && !string.IsNullOrEmpty(SeasonsManager.GetCustomSeasonName(season)))
                isCustomSeason = true;

            if (isCustomSeason)
                return FogQualityConfigs.ApplyToCustomSeasons != null && FogQualityConfigs.ApplyToCustomSeasons.Value;

            return FogQualityConfigs.ApplyToVanillaSeasons != null && FogQualityConfigs.ApplyToVanillaSeasons.Value;
        }

        public static bool IsCurrentSeasonInScope(SeasonIdentityContext identity)
        {
            bool isCustomSeason = identity != null && identity.IsCustomSeason;
            if (isCustomSeason)
                return FogQualityConfigs.ApplyToCustomSeasons != null && FogQualityConfigs.ApplyToCustomSeasons.Value;

            return FogQualityConfigs.ApplyToVanillaSeasons != null && FogQualityConfigs.ApplyToVanillaSeasons.Value;
        }
    }
}
