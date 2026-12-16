using BepInEx;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualitySkyConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.CustomSeasonSkyFogLock = plugin.Config.Bind("Fog Quality - Custom Seasons", "CustomSeasonSkyFogLock", true, "If true, OGS owns custom-season sky fog/fogginess values and reapplies them after TOD/weather updates (prevents random sky pop-in). Set MinSkyOcclusion to 0 to still allow clear-sky phases. Default: true.");
            FogQualityConfigs.FoggySpiritsMinSkyOcclusion = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMinSkyOcclusion", 0.75f, "Minimum sky occlusion floor (0-1) while SkyFogLock is enabled. 0 allows clear phase to show sky smoothly. 0.75 keeps Foggy Spirits sky mostly fogged (recommended default). Set 1.0 to keep sky always fogged. Default: 0.75.");
            FogQualityConfigs.FoggySpiritsSkyRevealMaxT = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsSkyRevealMaxT", 0.12f, "Fog intensity (t 0-1) below which sky may be revealed. Sky is shown only when fog is almost fully clear. Default: 0.12.");
            FogQualityConfigs.FoggySpiritsSkyHideMinT = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsSkyHideMinT", 0.25f, "Fog intensity (t 0-1) above which sky is hidden quickly. Must be >= RevealMaxT. Default: 0.25.");
            FogQualityConfigs.FoggySpiritsSkyTransitionSeconds = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsSkyTransitionSeconds", 0.75f, "How quickly sky hides/reveals when crossing reveal/hide thresholds (seconds). Fog density still transitions smoothly by its own settings. Default: 0.75.");
        }
    }
}
