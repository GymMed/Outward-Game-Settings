using OutwardGameSettings.BepInEx.Configs;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class FogQualityProfileResolver
    {
        public static FogQualityProfile Resolve()
        {
            FogQualityPreset preset = ParsePreset(FogQualityConfigs.FogQualityPreset?.Value);
            FogQualityProfile profile = CreatePresetProfile(preset);

            if (preset == FogQualityPreset.Custom)
                ApplyCustomOverrides(profile);

            Clamp(profile);
            return profile;
        }

        private static FogQualityPreset ParsePreset(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return FogQualityPreset.Balanced;

            try
            {
                return (FogQualityPreset)Enum.Parse(typeof(FogQualityPreset), value.Trim(), true);
            }
            catch
            {
                return FogQualityPreset.Balanced;
            }
        }

        private static FogQualityProfile CreatePresetProfile(FogQualityPreset preset)
        {
            switch (preset)
            {
                case FogQualityPreset.Subtle:
                    return new FogQualityProfile
                    {
                        DistanceFogDensityMultiplier = 1.05f,
                        VanillaBaseScatteringDensity = 0.01f,
                        ScatteringDensityMultiplier = 1.0f,
                        CustomSeasonScatteringDensityMultiplier = 1.4f,
                        ScatteringHeightFalloff = 0.015f,
                        ScatteringStartDistance = 0f,
                        ScatteringZeroLevel = 0f,
                        ScatteringResolution = TOD_ImageEffect.ResolutionType.Normal,
                        ScatteringBlurIterations = 1,
                        ScatteringBlurRadius = 1.5f,
                        ScatteringMaxRadius = 1f
                    };
                case FogQualityPreset.Cinematic:
                    return new FogQualityProfile
                    {
                        DistanceFogDensityMultiplier = 1.2f,
                        VanillaBaseScatteringDensity = 0.02f,
                        ScatteringDensityMultiplier = 1.4f,
                        CustomSeasonScatteringDensityMultiplier = 2.2f,
                        ScatteringHeightFalloff = 0.008f,
                        ScatteringStartDistance = 0f,
                        ScatteringZeroLevel = 0f,
                        ScatteringResolution = TOD_ImageEffect.ResolutionType.High,
                        ScatteringBlurIterations = 2,
                        ScatteringBlurRadius = 2.5f,
                        ScatteringMaxRadius = 1f
                    };
                case FogQualityPreset.Custom:
                    return CreateBalancedDefaults();
                case FogQualityPreset.Balanced:
                default:
                    return new FogQualityProfile
                    {
                        DistanceFogDensityMultiplier = 1.1f,
                        VanillaBaseScatteringDensity = 0.015f,
                        ScatteringDensityMultiplier = 1.2f,
                        CustomSeasonScatteringDensityMultiplier = 1.8f,
                        ScatteringHeightFalloff = 0.01f,
                        ScatteringStartDistance = 0f,
                        ScatteringZeroLevel = 0f,
                        ScatteringResolution = TOD_ImageEffect.ResolutionType.Normal,
                        ScatteringBlurIterations = 2,
                        ScatteringBlurRadius = 2f,
                        ScatteringMaxRadius = 1f
                    };
            }
        }

        private static FogQualityProfile CreateBalancedDefaults()
        {
            return new FogQualityProfile
            {
                DistanceFogDensityMultiplier = FogQualityConfigs.DistanceFogDensityMultiplier?.Value ?? 1.1f,
                VanillaBaseScatteringDensity = FogQualityConfigs.VanillaBaseScatteringDensity?.Value ?? 0.015f,
                ScatteringDensityMultiplier = FogQualityConfigs.ScatteringDensityMultiplier?.Value ?? 1.2f,
                CustomSeasonScatteringDensityMultiplier = FogQualityConfigs.CustomSeasonScatteringDensityMultiplier?.Value ?? 1.8f,
                ScatteringHeightFalloff = FogQualityConfigs.ScatteringHeightFalloff?.Value ?? 0.01f,
                ScatteringStartDistance = FogQualityConfigs.ScatteringStartDistance?.Value ?? 0f,
                ScatteringZeroLevel = FogQualityConfigs.ScatteringZeroLevel?.Value ?? 0f,
                ScatteringResolution = ParseResolution(FogQualityConfigs.ScatteringResolution?.Value),
                ScatteringBlurIterations = FogQualityConfigs.ScatteringBlurIterations?.Value ?? 2,
                ScatteringBlurRadius = FogQualityConfigs.ScatteringBlurRadius?.Value ?? 2f,
                ScatteringMaxRadius = FogQualityConfigs.ScatteringMaxRadius?.Value ?? 1f
            };
        }

        private static void ApplyCustomOverrides(FogQualityProfile profile)
        {
            FogQualityProfile custom = CreateBalancedDefaults();
            profile.DistanceFogDensityMultiplier = custom.DistanceFogDensityMultiplier;
            profile.VanillaBaseScatteringDensity = custom.VanillaBaseScatteringDensity;
            profile.ScatteringDensityMultiplier = custom.ScatteringDensityMultiplier;
            profile.CustomSeasonScatteringDensityMultiplier = custom.CustomSeasonScatteringDensityMultiplier;
            profile.ScatteringHeightFalloff = custom.ScatteringHeightFalloff;
            profile.ScatteringStartDistance = custom.ScatteringStartDistance;
            profile.ScatteringZeroLevel = custom.ScatteringZeroLevel;
            profile.ScatteringResolution = custom.ScatteringResolution;
            profile.ScatteringBlurIterations = custom.ScatteringBlurIterations;
            profile.ScatteringBlurRadius = custom.ScatteringBlurRadius;
            profile.ScatteringMaxRadius = custom.ScatteringMaxRadius;
        }

        private static TOD_ImageEffect.ResolutionType ParseResolution(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return TOD_ImageEffect.ResolutionType.Normal;

            try
            {
                return (TOD_ImageEffect.ResolutionType)Enum.Parse(typeof(TOD_ImageEffect.ResolutionType), value.Trim(), true);
            }
            catch
            {
                return TOD_ImageEffect.ResolutionType.Normal;
            }
        }

        private static void Clamp(FogQualityProfile profile)
        {
            profile.DistanceFogDensityMultiplier = Mathf.Clamp(profile.DistanceFogDensityMultiplier, 0.1f, 10f);
            profile.VanillaBaseScatteringDensity = Mathf.Clamp(profile.VanillaBaseScatteringDensity, 0f, 1f);
            profile.ScatteringDensityMultiplier = Mathf.Clamp(profile.ScatteringDensityMultiplier, 0f, 10f);
            profile.CustomSeasonScatteringDensityMultiplier = Mathf.Clamp(profile.CustomSeasonScatteringDensityMultiplier, 0f, 10f);
            profile.ScatteringHeightFalloff = Mathf.Clamp(profile.ScatteringHeightFalloff, 0f, 1f);
            profile.ScatteringStartDistance = Mathf.Clamp(profile.ScatteringStartDistance, 0f, 5000f);
            profile.ScatteringZeroLevel = Mathf.Clamp(profile.ScatteringZeroLevel, -5000f, 5000f);
            profile.ScatteringBlurIterations = Mathf.Clamp(profile.ScatteringBlurIterations, 0, 4);
            profile.ScatteringBlurRadius = Mathf.Clamp(profile.ScatteringBlurRadius, 0f, 10f);
            profile.ScatteringMaxRadius = Mathf.Clamp(profile.ScatteringMaxRadius, 0.1f, 10f);
        }
    }
}
