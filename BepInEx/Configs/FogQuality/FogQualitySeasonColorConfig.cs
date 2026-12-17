using BepInEx;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualitySeasonColorConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.CustomSeasonMistMinLuminance = plugin.Config.Bind("Fog Quality - Custom Seasons", "CustomSeasonMistMinLuminance", 0.45f, "Minimum luminance for Foggy Spirits mist color (0-1). Prevents black/gray fog at night while still allowing neutral grey mist. Default: 0.45.");
            FogQualityConfigs.EnableFoggySpiritsAreaFogColors = plugin.Config.Bind("Fog Quality - Custom Seasons", "EnableFoggySpiritsAreaFogColors", true, "If true, Foggy Spirits fog pulses can use area-specific mist color palettes (e.g. green marsh, purple/red plateau). Transitions are smooth. Default: true.");
            FogQualityConfigs.FoggySpiritsDynamicDistanceFogEnabled = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsDynamicDistanceFogEnabled", true, "If true, Foggy Spirits fog visuals follow Season.FogDensity dynamically (clear <-> dense). If false, static Foggy Spirits values are used. Default: true.");
            FogQualityConfigs.FoggySpiritsDistanceFogDensityAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsDistanceFogDensityAtLow", 0.03f, "Absolute distance fog density when Foggy Spirits fog is clear. Lower = clearer near, but keep > 0 so far distances still fade into fog. Default: 0.03.");
            FogQualityConfigs.FoggySpiritsDistanceFogDensityAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsDistanceFogDensityAtHigh", 0.13f, "Absolute distance fog density when Foggy Spirits fog is thick (ExponentialSquared). Higher = denser far mist. Default: 0.13; combine with skybox/near-body for full occlusion.");
            FogQualityConfigs.FoggySpiritsFogSkyboxAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsFogSkyboxAtLow", 0.15f, "GlobalFog skybox fog target (0-1) when Foggy Spirits fog is clear. Low values allow sky to appear during clear phase; foggy phase uses AtHigh. Default: 0.15.");
            FogQualityConfigs.FoggySpiritsFogSkyboxAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsFogSkyboxAtHigh", 1.0f, "GlobalFog skybox fog target (0-1) when Foggy Spirits fog is thick. Higher = foggier sky/far plane. Default: 1.0.");
            FogQualityConfigs.FoggySpiritsSkyFogginessAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsSkyFogginessAtLow", 0.15f, "TOD sky fog (Atmosphere.Fogginess) when Foggy Spirits fog is clear. Low values allow sky to appear during clear phase; foggy phase uses AtHigh. Default: 0.15.");
            FogQualityConfigs.FoggySpiritsSkyFogginessAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsSkyFogginessAtHigh", 1.0f, "TOD sky fog (Atmosphere.Fogginess) when Foggy Spirits fog is thick. Fills the upper screen/sky dome. Higher = foggier sky. Default: 1.0.");
            FogQualityConfigs.FoggySpiritsMistColorR = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMistColorR", 0.66f, "Mist color R (0-1) blended into distance fog color for Foggy Spirits. Default: 0.66.");
            FogQualityConfigs.FoggySpiritsMistColorG = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMistColorG", 0.69f, "Mist color G (0-1) blended into distance fog color for Foggy Spirits. Default: 0.69.");
            FogQualityConfigs.FoggySpiritsMistColorB = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMistColorB", 0.72f, "Mist color B (0-1) blended into distance fog color for Foggy Spirits. Default: 0.72.");
            FogQualityConfigs.FoggySpiritsMistColorBlendAtLow = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMistColorBlendAtLow", 0.05f, "How much mist color is blended into fog when Foggy Spirits fog is clear (0-1). Default: 0.05.");
            FogQualityConfigs.FoggySpiritsMistColorBlendAtHigh = plugin.Config.Bind("Fog Quality - Custom Seasons", "FoggySpiritsMistColorBlendAtHigh", 0.30f, "How much mist color is blended into fog when Foggy Spirits fog is thick (0-1). Higher = whiter mist. Default: 0.30.");
            FogQualityConfigs.GreatWarDistanceFogDensity = plugin.Config.Bind("Fog Quality - Custom Seasons", "GreatWarDistanceFogDensity", 0.001f, "Absolute distance fog density for Great War custom season. Keep low to preserve its lighter atmosphere. Default: 0.001.");
            FogQualityConfigs.GreatWarFogSkybox = plugin.Config.Bind("Fog Quality - Custom Seasons", "GreatWarFogSkybox", 0.05f, "GlobalFog skybox fog target (0-1) for Great War custom season. Default: 0.05.");
            FogQualityConfigs.WinterDistanceFogDensity = plugin.Config.Bind("Fog Quality - Custom Seasons", "WinterDistanceFogDensity", 0.01f, "Absolute distance fog density for Winter custom season. Default: 0.01.");
            FogQualityConfigs.WinterFogSkybox = plugin.Config.Bind("Fog Quality - Custom Seasons", "WinterFogSkybox", 0.25f, "GlobalFog skybox fog target (0-1) for Winter custom season. Default: 0.25.");
        }
    }
}
