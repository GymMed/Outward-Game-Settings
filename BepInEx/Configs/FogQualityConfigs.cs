using BepInEx;
using BepInEx.Configuration;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Graphics.Fog;
using OutwardGameSettings.Utility.Helpers.Config;
using UnityEngine;

namespace OutwardGameSettings.BepInEx.Configs
{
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
        public static ConfigEntry<int> CustomSeasonMistBlurKernelSize;
        public static ConfigEntry<float> CustomSeasonMistBlurMaxIntensity;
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
            EnableFogQualityImprovements = plugin.Config.Bind(
                "Fog Quality",
                "EnableFogQualityImprovements",
                true,
                "Master toggle for OGS fog quality improvements. Default: true."
            );

            FogQualityPreset = plugin.Config.Bind(
                "Fog Quality",
                "FogQualityPreset",
                "Balanced",
                new ConfigDescription(
                    "Fog quality preset. Non-Custom presets provide base values; Custom uses numeric settings below. Default: Balanced.",
                    new AcceptableValueList<string>("Subtle", "Balanced", "Cinematic", "Custom"))
            );

            ApplyToCustomSeasons = plugin.Config.Bind(
                "Fog Quality",
                "ApplyToCustomSeasons",
                true,
                "Apply fog quality improvements to OGS custom seasons (Foggy Spirits/Great War/Winter). Default: true."
            );

            ApplyToVanillaSeasons = plugin.Config.Bind(
                "Fog Quality",
                "ApplyToVanillaSeasons",
                false,
                "Apply fog quality improvements to vanilla/non-OGS seasons. Default: false."
            );

            ForceEnableScatteringFog = plugin.Config.Bind(
                "Fog Quality",
                "ForceEnableScatteringFog",
                true,
                "Force-enable TOD_Scattering atmospheric fog on cameras when fog quality improvements are enabled. Default: true."
            );

            UseExponentialSquaredFog = plugin.Config.Bind(
                "Fog Quality",
                "UseExponentialSquaredFog",
                true,
                "Use ExponentialSquared fog mode for smoother distance fog falloff. Default: true."
            );

            OverrideScatteringShape = plugin.Config.Bind(
                "Fog Quality",
                "OverrideScatteringShape",
                false,
                "Override TOD_Scattering shape parameters (HeightFalloff/StartDistance/ZeroLevel) using the values below. When true, this takes precedence over ForceUniformScatteringForCustomSeasons. Default: false."
            );

            OverrideScatteringQuality = plugin.Config.Bind(
                "Fog Quality",
                "OverrideScatteringQuality",
                false,
                "Override TOD_Scattering quality parameters (resolution/blur/radius). Must be true for ScatteringResolution/BlurIterations/BlurRadius/MaxRadius to apply. Default: false."
            );

            ForceUniformScatteringForCustomSeasons = plugin.Config.Bind(
                "Fog Quality",
                "ForceUniformScatteringForCustomSeasons",
                true,
                "For OGS custom seasons, force TOD_Scattering to a uniform (non-height-band) shape unless OverrideScatteringShape is enabled. Helps remove horizontal fog bands. Default: true."
            );

            CustomSeasonFogModel = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonFogModel",
                "Hybrid",
                new ConfigDescription(
                    "Fog model for OGS custom seasons. Hybrid is recommended (far distance+skybox fog plus near mist body, sky-safe). DistanceSkybox uses only distance/skybox fog. Scattering is legacy/stronger veil and can reveal sky. Default: Hybrid.",
                    new AcceptableValueList<string>("DistanceSkybox", "Hybrid", "Scattering", "Disabled"))
            );

            CustomSeasonScatteringSinglePassOverride = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonScatteringSinglePassOverride",
                "ForceOff",
                new ConfigDescription(
                    "TOD_Scattering SinglePass override for custom seasons. ForceOff prevents SinglePass from repainting sky over fog (recommended for real fog). Keep preserves vanilla behavior. Default: ForceOff.",
                    new AcceptableValueList<string>("Keep", "ForceOn", "ForceOff"))
            );

            CustomSeasonGlobalFogHeightFogMode = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonGlobalFogHeightFogMode",
                "Disabled",
                new ConfigDescription(
                    "How to handle GlobalFog height-fog fields for custom seasons. Disabled is safest; height fog does not fog the sky and can whiteout near view. Default: Disabled.",
                    new AcceptableValueList<string>("KeepVanilla", "Disabled", "Enabled"))
            );

            CustomSeasonGlobalFogHeight = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonGlobalFogHeight",
                0f,
                "GlobalFog height value when height fog is enabled for custom seasons. Used with HeightDensity; adjust carefully to avoid horizon bands. Default: 0."
            );

            CustomSeasonGlobalFogHeightDensity = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonGlobalFogHeightDensity",
                0.002f,
                "GlobalFog heightDensity when height fog is enabled for custom seasons. Low values add subtle vertical haze. Default: 0.002."
            );

            CustomSeasonDistanceFogMode = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonDistanceFogMode",
                "ExponentialSquared",
                new ConfigDescription(
                    "Distance fog mode for custom seasons. ExponentialSquared gives a natural smooth grow (recommended); Linear gives a hard start/end range. Default: ExponentialSquared.",
                    new AcceptableValueList<string>("ExponentialSquared", "Linear"))
            );

            CustomSeasonDistanceFogStartDistance = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonDistanceFogStartDistance",
                18f,
                "Minimum camera-distance fog start (meters) for custom seasons. Actual start is max(this, camera-to-character distance + CharacterClearRadius). Default: 18."
            );

            CustomSeasonCharacterClearRadius = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonCharacterClearRadius",
                14f,
                "Extra clear distance around the player character (meters, added to camera-to-character distance) before fog starts. Default: 14."
            );

            CustomSeasonDistanceFogEndDistanceAtLow = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonDistanceFogEndDistanceAtLow",
                220f,
                "Linear fog end distance (meters from camera) when Foggy Spirits fog is clear. Larger = farther visibility. Default: 220."
            );

            CustomSeasonDistanceFogEndDistanceAtHigh = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonDistanceFogEndDistanceAtHigh",
                85f,
                "Linear fog end distance (meters from camera) when Foggy Spirits fog is thick. Smaller = denser far fog (terrain/sky obscured sooner). Default: 85."
            );

            CustomSeasonForceDistanceFog = plugin.Config.Bind(
                "Fog Quality",
                "CustomSeasonForceDistanceFog",
                true,
                "Force RenderSettings.fog on for OGS custom seasons so distance mist is always visible. Default: true."
            );

            CustomSeasonMistBlurEnabled = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurEnabled",
                true,
                "Enables depth-aware far-distance mist blur for dense custom-season fog (uses camera DepthOfField when available). Nearby stays sharp. Default: true."
            );

            CustomSeasonMistBlurStartT = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurStartT",
                0.25f,
                "Fog intensity (0-1) at which custom-season mist blur begins. Lower = blur starts earlier. Default: 0.25."
            );

            CustomSeasonMistBlurFocusDistance = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurFocusDistance",
                12f,
                "Fallback DepthOfField focus distance (meters from camera) when character distance is unavailable. Default: 12."
            );

            CustomSeasonMistBlurFocusOffsetFromCharacter = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurFocusOffsetFromCharacter",
                12f,
                "Extra meters beyond camera-to-character distance kept sharp before blur ramps up. Keeps the player clear in 3rd-person. Default: 12."
            );

            CustomSeasonMistBlurAperture = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurAperture",
                2.8f,
                "Maximum DepthOfField aperture at full mist intensity. Higher = stronger far blur. Default: 2.8."
            );

            CustomSeasonMistBlurFocalLength = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurFocalLength",
                55f,
                "Maximum DepthOfField focal length at full mist intensity. Higher = stronger far blur. Default: 55."
            );

            CustomSeasonMistBlurKernelSize = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurKernelSize",
                2,
                "DepthOfField kernel size (0=Small,1=Medium,2=Large,3=VeryLarge). Used for mist blur. Default: 2 (Large)."
            );

            CustomSeasonMistBlurMaxIntensity = plugin.Config.Bind(
                "Fog Quality - Blur",
                "CustomSeasonMistBlurMaxIntensity",
                0.45f,
                "Maximum blur intensity (0-1) applied at full fog. Lower keeps the player readable while still blurring distance. Default: 0.45."
            );

            CustomSeasonMistMinLuminance = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "CustomSeasonMistMinLuminance",
                0.45f,
                "Minimum luminance for Foggy Spirits mist color (0-1). Prevents black/gray fog at night while still allowing neutral grey mist. Default: 0.45."
            );

            EnableFoggySpiritsAreaFogColors = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "EnableFoggySpiritsAreaFogColors",
                true,
                "If true, Foggy Spirits fog pulses can use area-specific mist color palettes (e.g. green marsh, purple/red plateau). Transitions are smooth. Default: true."
            );

            CustomSeasonSkyFogLock = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "CustomSeasonSkyFogLock",
                true,
                "If true, OGS owns custom-season sky fog/fogginess values and reapplies them after TOD/weather updates (prevents random sky pop-in). Set MinSkyOcclusion to 0 to still allow clear-sky phases. Default: true."
            );

            FoggySpiritsMinSkyOcclusion = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMinSkyOcclusion",
                0.0f,
                "Minimum sky occlusion floor (0-1) while SkyFogLock is enabled. 0 allows clear phase to show sky smoothly (recommended for dynamic swings). Set 1.0 to keep sky always fogged. Default: 0.0."
            );

            FoggySpiritsSkyRevealMaxT = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsSkyRevealMaxT",
                0.12f,
                "Fog intensity (t 0-1) below which sky may be revealed. Sky is shown only when fog is almost fully clear. Default: 0.12."
            );

            FoggySpiritsSkyHideMinT = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsSkyHideMinT",
                0.25f,
                "Fog intensity (t 0-1) above which sky is hidden quickly. Must be >= RevealMaxT. Default: 0.25."
            );

            FoggySpiritsSkyTransitionSeconds = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsSkyTransitionSeconds",
                0.75f,
                "How quickly sky hides/reveals when crossing reveal/hide thresholds (seconds). Fog density still transitions smoothly by its own settings. Default: 0.75."
            );

            DistanceFogDensityMultiplier = plugin.Config.Bind(
                "Fog Quality - Distance Fog",
                "DistanceFogDensityMultiplier",
                1.1f,
                "Multiplier applied to vanilla distance fog density (RenderSettings.fogDensity) for vanilla/non-custom seasons. Default: 1.1."
            );

            FoggySpiritsDynamicDistanceFogEnabled = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsDynamicDistanceFogEnabled",
                true,
                "If true, Foggy Spirits fog visuals follow Season.FogDensity dynamically (clear <-> dense). If false, static Foggy Spirits values are used. Default: true."
            );

            FoggySpiritsDistanceFogDensityAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsDistanceFogDensityAtLow",
                0.03f,
                "Absolute distance fog density when Foggy Spirits fog is clear. Lower = clearer near, but keep > 0 so far distances still fade into fog. Default: 0.03."
            );

            FoggySpiritsDistanceFogDensityAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsDistanceFogDensityAtHigh",
                0.13f,
                "Absolute distance fog density when Foggy Spirits fog is thick (ExponentialSquared). Higher = denser far mist. Default: 0.13; combine with skybox/near-body for full occlusion."
            );

            FoggySpiritsFogSkyboxAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsFogSkyboxAtLow",
                0.15f,
                "GlobalFog skybox fog target (0-1) when Foggy Spirits fog is clear. Low values allow sky to appear during clear phase; foggy phase uses AtHigh. Default: 0.15."
            );

            FoggySpiritsFogSkyboxAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsFogSkyboxAtHigh",
                1.0f,
                "GlobalFog skybox fog target (0-1) when Foggy Spirits fog is thick. Higher = foggier sky/far plane. Default: 1.0."
            );

            FoggySpiritsSkyFogginessAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsSkyFogginessAtLow",
                0.15f,
                "TOD sky fog (Atmosphere.Fogginess) when Foggy Spirits fog is clear. Low values allow sky to appear during clear phase; foggy phase uses AtHigh. Default: 0.15."
            );

            FoggySpiritsSkyFogginessAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsSkyFogginessAtHigh",
                1.0f,
                "TOD sky fog (Atmosphere.Fogginess) when Foggy Spirits fog is thick. Fills the upper screen/sky dome. Higher = foggier sky. Default: 1.0."
            );

            FoggySpiritsMistColorR = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMistColorR",
                0.66f,
                "Mist color R (0-1) blended into distance fog color for Foggy Spirits. Default: 0.66."
            );
            FoggySpiritsMistColorG = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMistColorG",
                0.69f,
                "Mist color G (0-1) blended into distance fog color for Foggy Spirits. Default: 0.69."
            );
            FoggySpiritsMistColorB = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMistColorB",
                0.72f,
                "Mist color B (0-1) blended into distance fog color for Foggy Spirits. Default: 0.72."
            );
            FoggySpiritsMistColorBlendAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMistColorBlendAtLow",
                0.05f,
                "How much mist color is blended into fog when Foggy Spirits fog is clear (0-1). Default: 0.05."
            );
            FoggySpiritsMistColorBlendAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsMistColorBlendAtHigh",
                0.30f,
                "How much mist color is blended into fog when Foggy Spirits fog is thick (0-1). Higher = whiter mist. Default: 0.30."
            );

            FoggySpiritsNearBodyScatteringDensityAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyScatteringDensityAtLow",
                0.0f,
                "Near-body TOD scattering density when Foggy Spirits fog is clear (Hybrid/Scattering models). Adds close mist body without hiding sky. Default: 0.0."
            );

            FoggySpiritsNearBodyScatteringDensityAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyScatteringDensityAtHigh",
                0.12f,
                "Near-body TOD scattering density when Foggy Spirits fog is thick (Hybrid/Scattering models). Adds close mist body; far occlusion is handled by distance+skybox fog. Default: 0.12."
            );

            FoggySpiritsNearBodyMode = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyMode",
                "HeightFog",
                new ConfigDescription(
                    "Near-body fog layer for Hybrid. HeightFog is sky-safe (recommended). Scattering reuses old Hybrid nearby TOD_Scattering mist but can reveal sky on some setups. None disables near-body layer. Default: HeightFog.",
                    new AcceptableValueList<string>("HeightFog", "Scattering", "None"))
            );

            FoggySpiritsNearBodyHeightFogHeight = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyHeightFogHeight",
                0f,
                "GlobalFog height value for Foggy Spirits near-body HeightFog mode. Relative to world Y; adjust per scene if needed. Default: 0."
            );

            FoggySpiritsNearBodyHeightDensityAtLow = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyHeightDensityAtLow",
                0.0f,
                "Near-body GlobalFog heightDensity when Foggy Spirits fog is clear (HeightFog mode). Default: 0.0."
            );

            FoggySpiritsNearBodyHeightDensityAtHigh = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyHeightDensityAtHigh",
                0.04f,
                "Near-body GlobalFog heightDensity when Foggy Spirits fog is thick (HeightFog mode). Adds close/body mist while distance+skybox fog hides far/sky. Default: 0.04."
            );

            FoggySpiritsNearBodyHeightFollowCamera = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyHeightFollowCamera",
                true,
                "If true, near-body HeightFog follows camera/player height (local mist around character). If false, uses world-height value. Default: true."
            );

            FoggySpiritsNearBodyHeightOffset = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "FoggySpiritsNearBodyHeightOffset",
                1.0f,
                "World-space Y offset subtracted from camera height when NearBodyHeightFollowCamera is true. Positive values move fog band lower around the player. Default: 1.0."
            );

            CustomSeasonUseRadialDistanceFog = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "CustomSeasonUseRadialDistanceFog",
                true,
                "Use radial distance for custom-season GlobalFog calculations. Reduces camera-rotation depth artifacts (fog revealing objects when spinning camera). Default: true."
            );

            CustomSeasonEnableMaterialFog = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "CustomSeasonEnableMaterialFog",
                true,
                "Enable RenderSettings material fog for custom seasons in addition to GlobalFog post-process. Helps water/transparent shaders respect fog. Density is compensated to reduce double-fog. Default: true."
            );

            CustomSeasonMaterialFogDensityMultiplier = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "CustomSeasonMaterialFogDensityMultiplier",
                1.0f,
                "Multiplier applied to shared fog density when CustomSeasonEnableMaterialFog is true (both RenderSettings material fog and GlobalFog use this density). 1.0 keeps full fog strength (recommended). Lower values reduce over-fog but can reveal silhouettes. Default: 1.0."
            );

            SoftenItemHighlightsInFog = plugin.Config.Bind(
                "Fog Quality - Visuals",
                "SoftenItemHighlightsInFog",
                true,
                "Dim item/loot highlight effects during dense custom fog to avoid bright squares through fog. Default: true."
            );

            ItemHighlightFogIntensityMultiplier = plugin.Config.Bind(
                "Fog Quality - Visuals",
                "ItemHighlightFogIntensityMultiplier",
                0.15f,
                "Intensity multiplier for item highlights at full fog (0-1). Lower = dimmer/less square glow in fog. Default: 0.15."
            );

            ItemHighlightHideUnmatchedInDenseFog = plugin.Config.Bind(
                "Fog Quality - Visuals",
                "ItemHighlightHideUnmatchedInDenseFog",
                true,
                "If true, highlight renderers that cannot be color-dimmed are temporarily hidden in dense fog (fixes additive square glows). Restored when fog clears. Default: true."
            );

            ApplyFogSettingsNow = plugin.Config.Bind(
                "Fog Quality",
                "ApplyFogSettingsNow",
                "No",
                new ConfigDescription(
                    "Manual action: set to Apply to force fog settings to reapply now (useful after manual config file edits). Automatically returns to No.",
                    new AcceptableValueList<string>("No", "Apply"))
            );

            GreatWarDistanceFogDensity = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "GreatWarDistanceFogDensity",
                0.0f,
                "Absolute distance fog density for Great War custom season. Keep low/0 to preserve its lighter atmosphere. Default: 0."
            );
            GreatWarFogSkybox = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "GreatWarFogSkybox",
                0.05f,
                "GlobalFog skybox fog target (0-1) for Great War custom season. Default: 0.05."
            );

            WinterDistanceFogDensity = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "WinterDistanceFogDensity",
                0.01f,
                "Absolute distance fog density for Winter custom season. Default: 0.01."
            );
            WinterFogSkybox = plugin.Config.Bind(
                "Fog Quality - Custom Seasons",
                "WinterFogSkybox",
                0.25f,
                "GlobalFog skybox fog target (0-1) for Winter custom season. Default: 0.25."
            );

            VanillaBaseScatteringDensity = plugin.Config.Bind(
                "Fog Quality - Scattering",
                "VanillaBaseScatteringDensity",
                0.015f,
                "Base TOD_Scattering density used when season FogDensity is -1 (vanilla seasons), scaled by vanilla fog signal. Default: 0.015."
            );

            ScatteringDensityMultiplier = plugin.Config.Bind(
                "Fog Quality - Scattering",
                "ScatteringDensityMultiplier",
                1.2f,
                "Multiplier applied to derived fog density for vanilla seasons when enabled. Default: 1.2."
            );

            CustomSeasonScatteringDensityMultiplier = plugin.Config.Bind(
                "Fog Quality - Scattering",
                "CustomSeasonScatteringDensityMultiplier",
                1.8f,
                "Multiplier applied to Season.FogDensity for OGS custom seasons when driving TOD_Scattering.GlobalDensity. Default: 1.8."
            );

            ScatteringHeightFalloff = plugin.Config.Bind(
                "Fog Quality - Scattering Shape",
                "ScatteringHeightFalloff",
                0.0f,
                "TOD_Scattering height falloff. Used only when OverrideScatteringShape is true. 0 disables height banding. Default: 0."
            );

            ScatteringStartDistance = plugin.Config.Bind(
                "Fog Quality - Scattering Shape",
                "ScatteringStartDistance",
                0f,
                "TOD_Scattering start distance. Used only when OverrideScatteringShape is true. Default: 0."
            );

            ScatteringZeroLevel = plugin.Config.Bind(
                "Fog Quality - Scattering Shape",
                "ScatteringZeroLevel",
                0f,
                "TOD_Scattering zero level (world height where fog is densest). Used only when OverrideScatteringShape is true. Default: 0."
            );

            ScatteringResolution = plugin.Config.Bind(
                "Fog Quality - Scattering Quality",
                "ScatteringResolution",
                "Normal",
                new ConfigDescription(
                    "TOD_Scattering resolution. Used only when OverrideScatteringQuality is true. Default: Normal.",
                    new AcceptableValueList<string>("Low", "Normal", "High"))
            );

            ScatteringBlurIterations = plugin.Config.Bind(
                "Fog Quality - Scattering Quality",
                "ScatteringBlurIterations",
                2,
                "TOD_Scattering blur iterations (0-4). Used only when OverrideScatteringQuality is true. Default: 2."
            );

            ScatteringBlurRadius = plugin.Config.Bind(
                "Fog Quality - Scattering Quality",
                "ScatteringBlurRadius",
                2f,
                "TOD_Scattering blur radius. Used only when OverrideScatteringQuality is true. Default: 2."
            );

            ScatteringMaxRadius = plugin.Config.Bind(
                "Fog Quality - Scattering Quality",
                "ScatteringMaxRadius",
                1f,
                "TOD_Scattering max radius. Used only when OverrideScatteringQuality is true. Default: 1."
            );

            plugin.Config.SettingChanged += (_, args) =>
            {
                if (args?.ChangedSetting?.Definition?.Section == null)
                    return;
                if (args.ChangedSetting.Definition.Section.StartsWith("Fog Quality", System.StringComparison.Ordinal))
                {
                    FogQualityService.InvalidateContextCache();
                    if (args.ChangedSetting.Definition.Key == "ApplyFogSettingsNow")
                    {
                        if (ApplyFogSettingsNow != null && string.Equals(ApplyFogSettingsNow.Value, "Apply", System.StringComparison.OrdinalIgnoreCase))
                        {
                            ApplyNow();
                            ApplyFogSettingsNow.Value = "No";
                        }
                        return;
                    }
#if DEBUG
                    OutwardGameSettings.LogMessage($"[FogQuality][Config] changed {args.ChangedSetting.Definition.Section}.{args.ChangedSetting.Definition.Key}");
#endif
                    RequestApply();
                }
            };
        }

        private static ConfigApplyDebouncer _applyDebouncer;

        public static void RequestApply()
        {
            EnsureDebouncer();
            if (_applyDebouncer != null)
            {
                _applyDebouncer.Request();
                return;
            }

            // Fallback when no runner is available (e.g. early/manual context).
            ApplyNow();
        }

        private static void EnsureDebouncer()
        {
            if (_applyDebouncer != null)
                return;

            MonoBehaviour runner = EnemyWaveManager.Instance;
            if (runner == null)
                return;

            _applyDebouncer = new ConfigApplyDebouncer(runner, ApplyNow, 0.25f);
        }

        private static void ApplyNow()
        {
            FogQualityService.ForceApplyNow();
        }
    }
}
