using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityScatteringConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.OverrideScatteringShape = plugin.Config.Bind("Fog Quality", "OverrideScatteringShape", false, "Override TOD_Scattering shape parameters (HeightFalloff/StartDistance/ZeroLevel) using the values below. When true, this takes precedence over ForceUniformScatteringForCustomSeasons. Default: false.");
            FogQualityConfigs.OverrideScatteringQuality = plugin.Config.Bind("Fog Quality", "OverrideScatteringQuality", false, "Override TOD_Scattering quality parameters (resolution/blur/radius). Must be true for ScatteringResolution/BlurIterations/BlurRadius/MaxRadius to apply. Default: false.");
            FogQualityConfigs.ForceUniformScatteringForCustomSeasons = plugin.Config.Bind("Fog Quality", "ForceUniformScatteringForCustomSeasons", true, "For OGS custom seasons, force TOD_Scattering to a uniform (non-height-band) shape unless OverrideScatteringShape is enabled. Helps remove horizontal fog bands. Default: true.");
            FogQualityConfigs.VanillaBaseScatteringDensity = plugin.Config.Bind("Fog Quality - Scattering", "VanillaBaseScatteringDensity", 0.015f, "Base TOD_Scattering density used when season FogDensity is -1 (vanilla seasons), scaled by vanilla fog signal. Default: 0.015.");
            FogQualityConfigs.ScatteringDensityMultiplier = plugin.Config.Bind("Fog Quality - Scattering", "ScatteringDensityMultiplier", 1.2f, "Multiplier applied to derived fog density for vanilla seasons when enabled. Default: 1.2.");
            FogQualityConfigs.CustomSeasonScatteringDensityMultiplier = plugin.Config.Bind("Fog Quality - Scattering", "CustomSeasonScatteringDensityMultiplier", 1.8f, "Multiplier applied to Season.FogDensity for OGS custom seasons when driving TOD_Scattering.GlobalDensity. Default: 1.8.");
            FogQualityConfigs.ScatteringHeightFalloff = plugin.Config.Bind("Fog Quality - Scattering Shape", "ScatteringHeightFalloff", 0.0f, "TOD_Scattering height falloff. Used only when OverrideScatteringShape is true. 0 disables height banding. Default: 0.");
            FogQualityConfigs.ScatteringStartDistance = plugin.Config.Bind("Fog Quality - Scattering Shape", "ScatteringStartDistance", 0f, "TOD_Scattering start distance. Used only when OverrideScatteringShape is true. Default: 0.");
            FogQualityConfigs.ScatteringZeroLevel = plugin.Config.Bind("Fog Quality - Scattering Shape", "ScatteringZeroLevel", 0f, "TOD_Scattering zero level (world height where fog is densest). Used only when OverrideScatteringShape is true. Default: 0.");
            FogQualityConfigs.ScatteringResolution = plugin.Config.Bind("Fog Quality - Scattering Quality", "ScatteringResolution", "Normal", new ConfigDescription("TOD_Scattering resolution. Used only when OverrideScatteringQuality is true. Default: Normal.", new AcceptableValueList<string>("Low", "Normal", "High")));
            FogQualityConfigs.ScatteringBlurIterations = plugin.Config.Bind("Fog Quality - Scattering Quality", "ScatteringBlurIterations", 2, "TOD_Scattering blur iterations (0-4). Used only when OverrideScatteringQuality is true. Default: 2.");
            FogQualityConfigs.ScatteringBlurRadius = plugin.Config.Bind("Fog Quality - Scattering Quality", "ScatteringBlurRadius", 2f, "TOD_Scattering blur radius. Used only when OverrideScatteringQuality is true. Default: 2.");
            FogQualityConfigs.ScatteringMaxRadius = plugin.Config.Bind("Fog Quality - Scattering Quality", "ScatteringMaxRadius", 1f, "TOD_Scattering max radius. Used only when OverrideScatteringQuality is true. Default: 1.");
        }
    }
}
