using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class FogDensityResolver
    {
        public static bool TryResolveScatteringDensity(Season season, FogQualityProfile profile, out float density)
        {
            density = 0f;
            SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
            if (profile == null || !FogQualityScopeResolver.IsCurrentSeasonInScope(identity))
                return false;

            bool isCustomSeason = identity.IsCustomSeason
                || (season != null && !string.IsNullOrEmpty(SeasonsManager.GetCustomSeasonName(season)));
            Season effectiveSeason = identity.EffectiveSeason ?? season;

            if (effectiveSeason != null && effectiveSeason.FogDensity >= 0f)
            {
                float multiplier = isCustomSeason ? profile.CustomSeasonScatteringDensityMultiplier : profile.ScatteringDensityMultiplier;
                density = Mathf.Clamp(effectiveSeason.FogDensity * multiplier, 0f, 1f);
                return true;
            }

            if (!isCustomSeason && (FogQualityConfigs.ApplyToVanillaSeasons == null || !FogQualityConfigs.ApplyToVanillaSeasons.Value))
                return false;

            // Vanilla distance fog is encoded as fogColor.a * 0.0155f in RenderSettings fog.
            // Use fog color alpha base (idempotent) so distance-fog multiplier does not compound into scattering density.
            float vanillaBaseDensity = Mathf.Clamp(RenderSettings.fogColor.a * 0.0155f, 0f, 0.5f);
            float vanillaSignal = Mathf.Clamp01(vanillaBaseDensity / 0.03f);
            if (vanillaSignal <= 0f)
                return false;

            float vanillaMultiplier = isCustomSeason ? profile.CustomSeasonScatteringDensityMultiplier : profile.ScatteringDensityMultiplier;
            density = Mathf.Clamp(profile.VanillaBaseScatteringDensity * vanillaMultiplier * vanillaSignal, 0f, 1f);
            return density > 0f;
        }
    }
}
