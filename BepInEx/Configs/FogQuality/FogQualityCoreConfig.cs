using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityCoreConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.EnableFogQualityImprovements = plugin.Config.Bind("Fog Quality", "EnableFogQualityImprovements", true, "Master toggle for OGS fog quality improvements. Default: true.");
            FogQualityConfigs.FogQualityPreset = plugin.Config.Bind("Fog Quality", "FogQualityPreset", "Balanced", new ConfigDescription("Fog quality preset. Non-Custom presets provide base values; Custom uses numeric settings below. Default: Balanced.", new AcceptableValueList<string>("Subtle", "Balanced", "Cinematic", "Custom")));
            FogQualityConfigs.ApplyToCustomSeasons = plugin.Config.Bind("Fog Quality", "ApplyToCustomSeasons", true, "Apply fog quality improvements to OGS custom seasons (Foggy Spirits/Great War/Winter). Default: true.");
            FogQualityConfigs.ApplyToVanillaSeasons = plugin.Config.Bind("Fog Quality", "ApplyToVanillaSeasons", false, "Apply fog quality improvements to vanilla/non-OGS seasons. Default: false.");
            FogQualityConfigs.ForceEnableScatteringFog = plugin.Config.Bind("Fog Quality", "ForceEnableScatteringFog", true, "Force-enable TOD_Scattering atmospheric fog on cameras when fog quality improvements are enabled. Default: true.");
            FogQualityConfigs.UseExponentialSquaredFog = plugin.Config.Bind("Fog Quality", "UseExponentialSquaredFog", true, "Use ExponentialSquared fog mode for smoother distance fog falloff. Default: true.");
            FogQualityConfigs.CustomSeasonFogModel = plugin.Config.Bind("Fog Quality", "CustomSeasonFogModel", "Hybrid", new ConfigDescription("Fog model for OGS custom seasons. Hybrid is recommended (far distance+skybox fog plus near mist body, sky-safe). DistanceSkybox uses only distance/skybox fog. Scattering is legacy/stronger veil and can reveal sky. Default: Hybrid.", new AcceptableValueList<string>("DistanceSkybox", "Hybrid", "Scattering", "Disabled")));
            FogQualityConfigs.CustomSeasonScatteringSinglePassOverride = plugin.Config.Bind("Fog Quality", "CustomSeasonScatteringSinglePassOverride", "ForceOff", new ConfigDescription("TOD_Scattering SinglePass override for custom seasons. ForceOff prevents SinglePass from repainting sky over fog (recommended for real fog). Keep preserves vanilla behavior. Default: ForceOff.", new AcceptableValueList<string>("Keep", "ForceOn", "ForceOff")));
            FogQualityConfigs.ApplyFogSettingsNow = plugin.Config.Bind("Fog Quality", "ApplyFogSettingsNow", "No", new ConfigDescription("Manual action: set to Apply to force fog settings to reapply now (useful after manual config file edits). Automatically returns to No.", new AcceptableValueList<string>("No", "Apply")));
            FogQualityConfigs.SeasonVisualTransitionGameMinutes = plugin.Config.Bind("Fog Quality", "SeasonVisualTransitionGameMinutes", 25f, "Duration (in-game minutes) for smooth fog/blur/sky visual transition when season changes (e.g. Foggy Spirits -> Great War). 0 = immediate. Default: 25.");
        }
    }
}
