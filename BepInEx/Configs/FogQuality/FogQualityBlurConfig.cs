using BepInEx;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityBlurConfig
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            FogQualityConfigs.CustomSeasonMistBlurEnabled = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurEnabled", true, "Enables depth-aware far-distance mist blur for dense custom-season fog (uses camera DepthOfField when available). Nearby stays sharp. Default: true.");
            FogQualityConfigs.CustomSeasonMistBlurStartT = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurStartT", 0.25f, "Fog intensity (0-1) at which custom-season mist blur begins. Lower = blur starts earlier. Default: 0.25.");
            FogQualityConfigs.CustomSeasonMistBlurFocusDistance = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFocusDistance", 12f, "Fallback DepthOfField focus distance (meters from camera) when character distance is unavailable. Default: 12.");
            FogQualityConfigs.CustomSeasonMistBlurFocusOffsetFromCharacter = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFocusOffsetFromCharacter", 0.0f, "Extra meters beyond camera-to-character distance kept sharp before blur ramps up. 0 keeps the player sharp at character distance (3rd-person). Default: 0.");
            FogQualityConfigs.CustomSeasonMistBlurAperture = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurAperture", 8.0f, "DepthOfField aperture for fog blur (higher = LESS blur, lower = MORE blur). Default: 8.0 (subtle).");
            FogQualityConfigs.CustomSeasonMistBlurFocalLength = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFocalLength", 120f, "Fallback/base DepthOfField focal length for fog blur. Used when low/high focal length values are not set. Default: 120.");
            FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtLowFog = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFocalLengthAtLowFog", 125f, "DepthOfField focal length at LOW/clearing Foggy Spirits fog. Smoothly transitions to high-fog value. Default: 125.");
            FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtHighFog = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFocalLengthAtHighFog", 120f, "DepthOfField focal length at DENSE Foggy Spirits fog. Smoothly transitions from low-fog value. Default: 120.");
            FogQualityConfigs.CustomSeasonMistBlurKernelSize = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurKernelSize", 2, "DepthOfField kernel size (0=Small,1=Medium,2=Large,3=VeryLarge). Used for mist blur. Default: 2 (Large).");
            FogQualityConfigs.CustomSeasonMistBlurMaxIntensity = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurMaxIntensity", 0.7f, "Maximum blur intensity cap (0-1). Final blur intensity will not exceed this. Default: 0.7.");
            FogQualityConfigs.CustomSeasonMistBlurLowFogFarIntensity = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurLowFogFarIntensity", 0.55f, "Far-distance blur intensity (0-1) at LOW/clearing Foggy Spirits fog. Default: 0.55.");
            FogQualityConfigs.CustomSeasonMistBlurLowFogMidIntensity = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurLowFogMidIntensity", 0.1f, "Mid-distance blur intensity (0-1) at LOW/clearing Foggy Spirits fog. Near remains clear via focus. Default: 0.1.");
            FogQualityConfigs.CustomSeasonMistBlurMidIntensity = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurMidIntensity", 0.1f, "Mid-distance blur intensity (0-1) at DENSE Foggy Spirits fog. Used as high-fog mid target. Default: 0.1.");
            FogQualityConfigs.CustomSeasonMistBlurFarIntensity = plugin.Config.Bind("Fog Quality - Blur", "CustomSeasonMistBlurFarIntensity", 0.8f, "Far-distance blur intensity (0-1) at DENSE Foggy Spirits fog. Far should be blurriest. Default: 0.8.");
        }
    }
}
