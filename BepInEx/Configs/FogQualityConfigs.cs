using BepInEx;
using BepInEx.Configuration;
using OutwardGameSettings.BepInEx.Configs.FogQuality;

namespace OutwardGameSettings.BepInEx.Configs
{
    /// <summary>
    /// Facade for fog config entries. Initialization is split by concern under Configs/FogQuality/.
    /// </summary>
    public static class FogQualityConfigs
    {
        public static ConfigEntry<bool> EnableFogQualityImprovements;
        public static ConfigEntry<string> FogQualityPreset;
        public static ConfigEntry<bool> ApplyToVanillaSeasons;
        public static ConfigEntry<bool> ApplyToCustomSeasons;
        public static ConfigEntry<bool> ForceEnableScatteringFog;
        public static ConfigEntry<bool> UseExponentialSquaredFog;
        public static ConfigEntry<bool> OverrideScatteringShape;
        public static ConfigEntry<bool> OverrideScatteringQuality;
        public static ConfigEntry<bool> ForceUniformScatteringForCustomSeasons;
        public static ConfigEntry<string> CustomSeasonFogModel;
        public static ConfigEntry<string> CustomSeasonScatteringSinglePassOverride;
        public static ConfigEntry<string> CustomSeasonGlobalFogHeightFogMode;
        public static ConfigEntry<float> CustomSeasonGlobalFogHeight;
        public static ConfigEntry<float> CustomSeasonGlobalFogHeightDensity;
        public static ConfigEntry<string> CustomSeasonDistanceFogMode;
        public static ConfigEntry<float> CustomSeasonDistanceFogStartDistance;
        public static ConfigEntry<float> CustomSeasonCharacterClearRadius;
        public static ConfigEntry<float> CustomSeasonDistanceFogEndDistanceAtLow;
        public static ConfigEntry<float> CustomSeasonDistanceFogEndDistanceAtHigh;
        public static ConfigEntry<bool> CustomSeasonForceDistanceFog;
        public static ConfigEntry<bool> CustomSeasonMistBlurEnabled;
        public static ConfigEntry<float> CustomSeasonMistBlurStartT;
        public static ConfigEntry<float> CustomSeasonMistBlurFocusDistance;
        public static ConfigEntry<float> CustomSeasonMistBlurFocusOffsetFromCharacter;
        public static ConfigEntry<float> CustomSeasonMistBlurAperture;
        public static ConfigEntry<float> CustomSeasonMistBlurFocalLength;
        public static ConfigEntry<float> CustomSeasonMistBlurFocalLengthAtLowFog;
        public static ConfigEntry<float> CustomSeasonMistBlurFocalLengthAtHighFog;
        public static ConfigEntry<int> CustomSeasonMistBlurKernelSize;
        public static ConfigEntry<float> CustomSeasonMistBlurMaxIntensity;
        public static ConfigEntry<float> CustomSeasonMistBlurLowFogFarIntensity;
        public static ConfigEntry<float> CustomSeasonMistBlurLowFogMidIntensity;
        public static ConfigEntry<float> CustomSeasonMistBlurMidIntensity;
        public static ConfigEntry<float> CustomSeasonMistBlurFarIntensity;
        public static ConfigEntry<float> CustomSeasonMistMinLuminance;
        public static ConfigEntry<bool> EnableFoggySpiritsAreaFogColors;
        public static ConfigEntry<bool> CustomSeasonSkyFogLock;
        public static ConfigEntry<float> FoggySpiritsMinSkyOcclusion;
        public static ConfigEntry<float> FoggySpiritsNearBodyScatteringDensityAtLow;
        public static ConfigEntry<float> FoggySpiritsNearBodyScatteringDensityAtHigh;
        public static ConfigEntry<string> FoggySpiritsNearBodyMode;
        public static ConfigEntry<float> FoggySpiritsNearBodyHeightFogHeight;
        public static ConfigEntry<float> FoggySpiritsNearBodyHeightDensityAtLow;
        public static ConfigEntry<float> FoggySpiritsNearBodyHeightDensityAtHigh;
        public static ConfigEntry<bool> FoggySpiritsNearBodyHeightFollowCamera;
        public static ConfigEntry<float> FoggySpiritsNearBodyHeightOffset;
        public static ConfigEntry<bool> CustomSeasonUseRadialDistanceFog;
        public static ConfigEntry<bool> CustomSeasonEnableMaterialFog;
        public static ConfigEntry<float> CustomSeasonMaterialFogDensityMultiplier;
        public static ConfigEntry<bool> SoftenItemHighlightsInFog;
        public static ConfigEntry<float> ItemHighlightFogIntensityMultiplier;
        public static ConfigEntry<bool> ItemHighlightHideUnmatchedInDenseFog;
        public static ConfigEntry<string> ApplyFogSettingsNow;
        public static ConfigEntry<float> SeasonVisualTransitionGameMinutes;
        public static ConfigEntry<float> FoggySpiritsSkyRevealMaxT;
        public static ConfigEntry<float> FoggySpiritsSkyHideMinT;
        public static ConfigEntry<float> FoggySpiritsSkyTransitionSeconds;

        public static ConfigEntry<float> DistanceFogDensityMultiplier;

        // Foggy Spirits (absolute values)
        public static ConfigEntry<bool> FoggySpiritsDynamicDistanceFogEnabled;
        public static ConfigEntry<float> FoggySpiritsDistanceFogDensityAtLow;
        public static ConfigEntry<float> FoggySpiritsDistanceFogDensityAtHigh;
        public static ConfigEntry<float> FoggySpiritsFogSkyboxAtLow;
        public static ConfigEntry<float> FoggySpiritsFogSkyboxAtHigh;
        public static ConfigEntry<float> FoggySpiritsSkyFogginessAtLow;
        public static ConfigEntry<float> FoggySpiritsSkyFogginessAtHigh;
        public static ConfigEntry<float> FoggySpiritsMistColorR;
        public static ConfigEntry<float> FoggySpiritsMistColorG;
        public static ConfigEntry<float> FoggySpiritsMistColorB;
        public static ConfigEntry<float> FoggySpiritsMistColorBlendAtLow;
        public static ConfigEntry<float> FoggySpiritsMistColorBlendAtHigh;

        // Great War (absolute, static)
        public static ConfigEntry<float> GreatWarDistanceFogDensity;
        public static ConfigEntry<float> GreatWarFogSkybox;

        // Winter (absolute, static)
        public static ConfigEntry<float> WinterDistanceFogDensity;
        public static ConfigEntry<float> WinterFogSkybox;

        public static ConfigEntry<float> VanillaBaseScatteringDensity;
        public static ConfigEntry<float> ScatteringDensityMultiplier;
        public static ConfigEntry<float> CustomSeasonScatteringDensityMultiplier;
        public static ConfigEntry<float> ScatteringHeightFalloff;
        public static ConfigEntry<float> ScatteringStartDistance;
        public static ConfigEntry<float> ScatteringZeroLevel;

        public static ConfigEntry<string> ScatteringResolution;
        public static ConfigEntry<int> ScatteringBlurIterations;
        public static ConfigEntry<float> ScatteringBlurRadius;
        public static ConfigEntry<float> ScatteringMaxRadius;

        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityCoreConfig.Init(plugin);
            FogQualityDistanceConfig.Init(plugin);
            FogQualityBlurConfig.Init(plugin);
            FogQualitySkyConfig.Init(plugin);
            FogQualityNearBodyConfig.Init(plugin);
            FogQualitySeasonColorConfig.Init(plugin);
            FogQualityScatteringConfig.Init(plugin);
            FogQualityVisualsConfig.Init(plugin);
            FogQualityConfigApplier.Register(plugin);
        }

        public static void RequestApply() => FogQualityConfigApplier.RequestApply();
    }
}
