using BepInEx;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityVisualsConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.SoftenItemHighlightsInFog = plugin.Config.Bind("Fog Quality - Visuals", "SoftenItemHighlightsInFog", true, "Dim item/loot highlight effects during dense custom fog to avoid bright squares through fog. Default: true.");
            FogQualityConfigs.ItemHighlightFogIntensityMultiplier = plugin.Config.Bind("Fog Quality - Visuals", "ItemHighlightFogIntensityMultiplier", 0.15f, "Intensity multiplier for item highlights at full fog (0-1). Lower = dimmer/less square glow in fog. Default: 0.15.");
            FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog = plugin.Config.Bind("Fog Quality - Visuals", "ItemHighlightHideUnmatchedInDenseFog", true, "If true, highlight renderers that cannot be color-dimmed are temporarily hidden in dense fog (fixes additive square glows). Restored when fog clears. Default: true.");
        }
    }
}
