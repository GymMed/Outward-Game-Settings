using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityNearBodyConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.CustomSeasonGlobalFogHeightFogMode = plugin.Config.Bind("Fog Quality", "CustomSeasonGlobalFogHeightFogMode", "Disabled", new ConfigDescription("How to handle GlobalFog height-fog fields for custom seasons. Disabled is safest; height fog does not fog the sky and can whiteout near view. Default: Disabled.", new AcceptableValueList<string>("KeepVanilla", "Disabled", "Enabled")));
            FogQualityConfigs.CustomSeasonGlobalFogHeight = plugin.Config.Bind("Fog Quality", "CustomSeasonGlobalFogHeight", 0f, "GlobalFog height value when height fog is enabled for custom seasons. Used with HeightDensity; adjust carefully to avoid horizon bands. Default: 0.");
            FogQualityConfigs.CustomSeasonGlobalFogHeightDensity = plugin.Config.Bind("Fog Quality", "CustomSeasonGlobalFogHeightDensity", 0.002f, "GlobalFog heightDensity when height fog is enabled for custom seasons. Low values add subtle vertical haze. Default: 0.002.");
            FogQualityConfigs.FoggySpiritsNearBodyScatteringDensityAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyScatteringDensityAtLow", 0.0f, "Near-body TOD scattering density when Foggy Spirits fog is clear (Hybrid/Scattering models). Adds close mist body without hiding sky. Default: 0.0.");
            FogQualityConfigs.FoggySpiritsNearBodyScatteringDensityAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyScatteringDensityAtHigh", 0.12f, "Near-body TOD scattering density when Foggy Spirits fog is thick (Hybrid/Scattering models). Adds close mist body; far occlusion is handled by distance+skybox fog. Default: 0.12.");
            FogQualityConfigs.FoggySpiritsNearBodyMode = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyMode", "HeightFog", new ConfigDescription("Near-body fog layer for Hybrid. HeightFog is sky-safe (recommended). Scattering reuses old Hybrid nearby TOD_Scattering mist but can reveal sky on some setups. None disables near-body layer. Default: HeightFog.", new AcceptableValueList<string>("HeightFog", "Scattering", "None")));
            FogQualityConfigs.FoggySpiritsNearBodyHeightFogHeight = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyHeightFogHeight", 0f, "GlobalFog height value for Foggy Spirits near-body HeightFog mode. Relative to world Y; adjust per scene if needed. Default: 0.");
            FogQualityConfigs.FoggySpiritsNearBodyHeightDensityAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyHeightDensityAtLow", 0.0f, "Near-body GlobalFog heightDensity when Foggy Spirits fog is clear (HeightFog mode). Default: 0.0.");
            FogQualityConfigs.FoggySpiritsNearBodyHeightDensityAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyHeightDensityAtHigh", 0.04f, "Near-body GlobalFog heightDensity when Foggy Spirits fog is thick (HeightFog mode). Adds close/body mist while distance+skybox fog hides far/sky. Default: 0.04.");
            FogQualityConfigs.FoggySpiritsNearBodyHeightFollowCamera = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyHeightFollowCamera", true, "If true, near-body HeightFog follows camera/player height (local mist around character). If false, uses world-height value. Default: true.");
            FogQualityConfigs.FoggySpiritsNearBodyHeightOffset = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsNearBodyHeightOffset", 1.0f, "World-space Y offset subtracted from camera height when NearBodyHeightFollowCamera is true. Positive values move fog band lower around the player. Default: 1.0.");
        }
    }
}
