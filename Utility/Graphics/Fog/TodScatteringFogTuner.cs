using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class TodScatteringFogTuner
    {
        public static void Apply(CameraQuality cameraQuality, FogQualityProfile profile)
        {
            Apply(cameraQuality, profile, null);
        }

        public static void Apply(CameraQuality cameraQuality, FogQualityProfile profile, FogApplyContext context)
        {
            if (cameraQuality == null || profile == null)
                return;

            TOD_Scattering scattering = cameraQuality.GetComponent<TOD_Scattering>();
            if (scattering == null)
                return;
            ApplyInternal(scattering, profile, context);
        }

        public static void ApplyToCamera(Camera camera, FogQualityProfile profile, FogApplyContext context)
        {
            if (camera == null || profile == null)
                return;

            TOD_Scattering scattering = camera.GetComponent<TOD_Scattering>();
            if (scattering == null)
                return;
            ApplyInternal(scattering, profile, context);
        }

        public static void Disable(Camera camera)
        {
            if (camera == null) return;
            TOD_Scattering scattering = camera.GetComponent<TOD_Scattering>();
            if (scattering == null) return;
            if (scattering.enabled)
                scattering.enabled = false;
        }

        private static void ApplyInternal(TOD_Scattering scattering, FogQualityProfile profile, FogApplyContext context)
        {
            if (scattering == null || profile == null)
                return;

            if (context == null)
                context = CustomSeasonFogStackResolver.BuildContext(profile);

            SeasonIdentityContext identity = context.Identity ?? SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
            Season season = context.EffectiveSeason ?? identity.EffectiveSeason ?? identity.ReportedSeason;
            bool isCustomSeason = context.IsCustomSeason
                || (season != null && !string.IsNullOrEmpty(SeasonsManager.GetCustomSeasonName(season)));

            if (!context.IsInScope)
                return;

            TodScatteringBaseline baseline = TodScatteringBaselineStore.GetOrCapture(scattering);

            // For custom seasons, the fog model decides whether TOD_Scattering participates.
            if (isCustomSeason && context.Plan != null && !context.Plan.UseTodScattering)
            {
                if (context.Plan.DisableTodScattering)
                {
                    if (scattering.enabled)
                        scattering.enabled = false;

                    // SinglePass disables AtmosphereRenderer in OnPreCull; restoring here prevents a missing sky dome.
                    EnsureAtmosphereRendererEnabled();
                }
                return;
            }

            // For custom seasons, only force-enable when the model actually uses scattering.
            bool forceEnable = FogQualityConfigs.ForceEnableScatteringFog != null && FogQualityConfigs.ForceEnableScatteringFog.Value;
            if (forceEnable && (!isCustomSeason || (context.Plan != null && context.Plan.UseTodScattering)))
                scattering.enabled = true;

            if (!scattering.enabled)
                return;

            ApplySinglePassOverride(scattering, isCustomSeason);

            float density;
            bool hasResolvedNearBody = isCustomSeason && context.HasResolvedVisualState && context.Plan != null && context.Plan.UseTodScattering;
            if (hasResolvedNearBody)
            {
                density = Mathf.Clamp01(context.NearBodyScatteringDensity);
            }
            else if (!FogDensityResolver.TryResolveScatteringDensity(season, profile, out density))
            {
                return;
            }

            if (isCustomSeason && context.Plan != null && context.Plan.ScatteringDensityCap < 1f)
                density = Mathf.Min(density, Mathf.Clamp01(context.Plan.ScatteringDensityCap));

            // Primary visual control: density.
            scattering.GlobalDensity = density;

            bool forceUniformCustom = isCustomSeason
                && FogQualityConfigs.ForceUniformScatteringForCustomSeasons != null
                && FogQualityConfigs.ForceUniformScatteringForCustomSeasons.Value
                && (FogQualityConfigs.OverrideScatteringShape == null || !FogQualityConfigs.OverrideScatteringShape.Value);

            // Optional shape controls. Keep as opt-in to avoid harsh line/banding artifacts by default.
            if (FogQualityConfigs.OverrideScatteringShape != null && FogQualityConfigs.OverrideScatteringShape.Value)
            {
                ApplyShapeOverrides(scattering, profile);
            }
            else if (forceUniformCustom)
            {
                ApplyUniformCustomSeasonShape(scattering);
            }
            else if (baseline != null)
            {
                RestoreShapeBaseline(scattering, baseline);
            }

            if (FogQualityConfigs.OverrideScatteringQuality != null && FogQualityConfigs.OverrideScatteringQuality.Value)
            {
                ApplyQualityOverrides(scattering, profile);
            }
            else if (isCustomSeason && context.Model == CustomSeasonFogModel.Hybrid)
            {
                ApplyHybridQualityDefaults(scattering);
            }
            else if (baseline != null)
            {
                RestoreQualityBaseline(scattering, baseline);
            }
        }

        private static void ApplyShapeOverrides(TOD_Scattering scattering, FogQualityProfile profile)
        {
            scattering.HeightFalloff = Mathf.Max(0f, profile.ScatteringHeightFalloff);
            scattering.StartDistance = Mathf.Max(0f, profile.ScatteringStartDistance);
            scattering.ZeroLevel = profile.ScatteringZeroLevel;
        }

        private static void ApplyUniformCustomSeasonShape(TOD_Scattering scattering)
        {
            scattering.HeightFalloff = 0f;
            scattering.StartDistance = 0f;
            scattering.ZeroLevel = 0f;
        }

        private static void RestoreShapeBaseline(TOD_Scattering scattering, TodScatteringBaseline baseline)
        {
            scattering.HeightFalloff = baseline.HeightFalloff;
            scattering.StartDistance = baseline.StartDistance;
            scattering.ZeroLevel = baseline.ZeroLevel;
        }

        private static void ApplyQualityOverrides(TOD_Scattering scattering, FogQualityProfile profile)
        {
            scattering.Resolution = profile.ScatteringResolution;
            scattering.BlurIterations = Mathf.Clamp(profile.ScatteringBlurIterations, 0, 4);
            scattering.BlurRadius = Mathf.Max(0f, profile.ScatteringBlurRadius);
            scattering.MaxRadius = Mathf.Max(0.1f, profile.ScatteringMaxRadius);
        }

        private static void ApplyHybridQualityDefaults(TOD_Scattering scattering)
        {
            // Mild blur softens silhouettes without the old horizon-band artifact.
            scattering.Resolution = TOD_ImageEffect.ResolutionType.Normal;
            scattering.BlurIterations = 2;
            scattering.BlurRadius = 2f;
            scattering.MaxRadius = 1f;
        }

        private static void RestoreQualityBaseline(TOD_Scattering scattering, TodScatteringBaseline baseline)
        {
            scattering.Resolution = baseline.Resolution;
            scattering.BlurIterations = Mathf.Clamp(baseline.BlurIterations, 0, 4);
            scattering.BlurRadius = Mathf.Max(0f, baseline.BlurRadius);
            scattering.MaxRadius = Mathf.Max(0.1f, baseline.MaxRadius);
        }

        private static void ApplySinglePassOverride(TOD_Scattering scattering, bool isCustomSeason)
        {
            if (!isCustomSeason || scattering == null)
                return;

            string mode = FogQualityConfigs.CustomSeasonScatteringSinglePassOverride?.Value;
            if (string.Equals(mode, "ForceOff", System.StringComparison.OrdinalIgnoreCase))
            {
                if (scattering.SinglePass)
                    scattering.SinglePass = false;
                EnsureAtmosphereRendererEnabled();
            }
            else if (string.Equals(mode, "ForceOn", System.StringComparison.OrdinalIgnoreCase))
            {
                if (!scattering.SinglePass)
                    scattering.SinglePass = true;
            }
        }

        private static void EnsureAtmosphereRendererEnabled()
        {
            try
            {
                TOD_Sky sky = TOD_Sky.Instance;
                Renderer atmosphere = sky?.Components?.AtmosphereRenderer;
                if (atmosphere != null && !atmosphere.enabled)
                    atmosphere.enabled = true;
            }
            catch
            {
            }
        }
    }
}
