using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityDistanceConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.CustomSeasonDistanceFogMode = plugin.Config.Bind("Fog Quality", "CustomSeasonDistanceFogMode", "ExponentialSquared", new ConfigDescription("Distance fog mode for custom seasons. ExponentialSquared gives a natural smooth grow (recommended); Linear gives a hard start/end range. Default: ExponentialSquared.", new AcceptableValueList<string>("ExponentialSquared", "Linear")));
            FogQualityConfigs.CustomSeasonDistanceFogStartDistance = plugin.Config.Bind("Fog Quality", "CustomSeasonDistanceFogStartDistance", 18f, "Minimum camera-distance fog start (meters) for custom seasons. Actual start is max(this, camera-to-character distance + CharacterClearRadius). Default: 18.");
            FogQualityConfigs.CustomSeasonCharacterClearRadius = plugin.Config.Bind("Fog Quality", "CustomSeasonCharacterClearRadius", 14f, "Extra clear distance around the player character (meters, added to camera-to-character distance) before fog starts. Default: 14.");
            FogQualityConfigs.CustomSeasonDistanceFogEndDistanceAtLow = plugin.Config.Bind("Fog Quality", "CustomSeasonDistanceFogEndDistanceAtLow", 220f, "Linear fog end distance (meters from camera) when Foggy Spirits fog is clear. Larger = farther visibility. Default: 220.");
            FogQualityConfigs.CustomSeasonDistanceFogEndDistanceAtHigh = plugin.Config.Bind("Fog Quality", "CustomSeasonDistanceFogEndDistanceAtHigh", 85f, "Linear fog end distance (meters from camera) when Foggy Spirits fog is thick. Smaller = denser far fog (terrain/sky obscured sooner). Default: 85.");
            FogQualityConfigs.CustomSeasonForceDistanceFog = plugin.Config.Bind("Fog Quality", "CustomSeasonForceDistanceFog", true, "Force RenderSettings.fog on for OGS custom seasons so distance mist is always visible. Default: true.");
            FogQualityConfigs.CustomSeasonUseRadialDistanceFog = plugin.Config.Bind("Fog Quality - Custom Seasons", "CustomSeasonUseRadialDistanceFog", true, "Use radial distance for custom-season GlobalFog calculations. Reduces camera-rotation depth artifacts (fog revealing objects when spinning camera). Default: true.");
            FogQualityConfigs.CustomSeasonEnableMaterialFog = plugin.Config.Bind("Fog Quality - Custom Seasons", "CustomSeasonEnableMaterialFog", true, "Enable RenderSettings material fog for custom seasons in addition to GlobalFog post-process. Helps water/transparent shaders respect fog. Density is compensated to reduce double-fog. Default: true.");
            FogQualityConfigs.CustomSeasonMaterialFogDensityMultiplier = plugin.Config.Bind("Fog Quality - Custom Seasons", "CustomSeasonMaterialFogDensityMultiplier", 1.0f, "Multiplier applied to shared fog density when CustomSeasonEnableMaterialFog is true (both RenderSettings material fog and GlobalFog use this density). 1.0 keeps full fog strength (recommended). Lower values reduce over-fog but can reveal silhouettes. Default: 1.0.");
            FogQualityConfigs.DistanceFogDensityMultiplier = plugin.Config.Bind("Fog Quality - Distance Fog", "DistanceFogDensityMultiplier", 1.1f, "Multiplier applied to vanilla distance fog density (RenderSettings.fogDensity) for vanilla/non-custom seasons. Default: 1.1.");
        }
    }
}
