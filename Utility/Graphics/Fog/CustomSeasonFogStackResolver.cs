using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class CustomSeasonFogStackResolver
    {
        public static CustomSeasonFogModel ResolveModel()
        {
            string raw = FogQualityConfigs.CustomSeasonFogModel?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                return CustomSeasonFogModel.Hybrid;

            try
            {
                return (CustomSeasonFogModel)Enum.Parse(typeof(CustomSeasonFogModel), raw.Trim(), true);
            }
            catch
            {
                return CustomSeasonFogModel.Hybrid;
            }
        }

        public static CustomSeasonGlobalFogHeightFogMode ResolveHeightFogMode()
        {
            string raw = FogQualityConfigs.CustomSeasonGlobalFogHeightFogMode?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                return CustomSeasonGlobalFogHeightFogMode.KeepVanilla;

            try
            {
                return (CustomSeasonGlobalFogHeightFogMode)Enum.Parse(typeof(CustomSeasonGlobalFogHeightFogMode), raw.Trim(), true);
            }
            catch
            {
                return CustomSeasonGlobalFogHeightFogMode.KeepVanilla;
            }
        }

        public static FogNearBodyMode ResolveNearBodyMode()
        {
            string raw = FogQualityConfigs.FoggySpiritsNearBodyMode?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                return FogNearBodyMode.HeightFog;

            try
            {
                return (FogNearBodyMode)Enum.Parse(typeof(FogNearBodyMode), raw.Trim(), true);
            }
            catch
            {
                return FogNearBodyMode.HeightFog;
            }
        }

        public static CustomSeasonFogStackPlan ResolvePlan(CustomSeasonFogModel model)
        {
            CustomSeasonGlobalFogHeightFogMode heightMode = ResolveHeightFogMode();
            FogNearBodyMode nearBodyMode = ResolveNearBodyMode();
            CustomSeasonFogStackPlan plan = new CustomSeasonFogStackPlan
            {
                HeightFogMode = heightMode,
                UseDistanceFog = true,
                UseGlobalFogSkybox = true,
                UseTodSkyFogginess = true,
                UseTodScattering = false,
                DisableTodScattering = true,
                ScatteringDensityCap = 1f,
                NearBodyMode = FogNearBodyMode.None
            };

            switch (model)
            {
                case CustomSeasonFogModel.Disabled:
                    plan.UseDistanceFog = false;
                    plan.UseGlobalFogSkybox = false;
                    plan.UseTodSkyFogginess = false;
                    plan.UseTodScattering = false;
                    plan.DisableTodScattering = false; // don't touch; let vanilla/user control
                    plan.NearBodyMode = FogNearBodyMode.None;
                    break;
                case CustomSeasonFogModel.Scattering:
                    // Legacy scattering model: distance fog backbone + scattering veil.
                    plan.UseDistanceFog = true;
                    plan.UseGlobalFogSkybox = true;
                    plan.UseTodSkyFogginess = true;
                    plan.UseTodScattering = true;
                    plan.DisableTodScattering = false;
                    plan.ScatteringDensityCap = 1f;
                    plan.NearBodyMode = FogNearBodyMode.Scattering;
                    break;
                case CustomSeasonFogModel.Hybrid:
                    // Hybrid: far occlusion (distance + skybox + TOD fog globals) + configurable near-body layer.
                    // Default near-body is HeightFog (sky-safe). Scattering near-body is optional but can repaint sky.
                    plan.UseDistanceFog = true;
                    plan.UseGlobalFogSkybox = true;
                    plan.UseTodSkyFogginess = true;
                    plan.NearBodyMode = nearBodyMode;
                    if (nearBodyMode == FogNearBodyMode.Scattering)
                    {
                        plan.UseTodScattering = true;
                        plan.DisableTodScattering = false;
                    }
                    else
                    {
                        plan.UseTodScattering = false;
                        plan.DisableTodScattering = true;
                    }
                    plan.ScatteringDensityCap = 1f;
                    if (nearBodyMode == FogNearBodyMode.HeightFog && heightMode != CustomSeasonGlobalFogHeightFogMode.Enabled)
                        plan.HeightFogMode = CustomSeasonGlobalFogHeightFogMode.Enabled;
                    break;
                case CustomSeasonFogModel.DistanceSkybox:
                default:
                    plan.UseTodScattering = false;
                    plan.DisableTodScattering = true;
                    plan.NearBodyMode = FogNearBodyMode.None;
                    break;
            }

            return plan;
        }

        public static FogApplyContext BuildContext(FogQualityProfile profile)
        {
            var identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
            Season season = identity.EffectiveSeason ?? identity.ReportedSeason;
            bool isCustomSeason = identity.IsCustomSeason
                || (season != null && !string.IsNullOrEmpty(SeasonsManager.GetCustomSeasonName(season)));

            CustomSeasonFogModel model = isCustomSeason ? ResolveModel() : CustomSeasonFogModel.Disabled;
            CustomSeasonFogStackPlan plan = isCustomSeason ? ResolvePlan(model) : new CustomSeasonFogStackPlan
            {
                UseDistanceFog = true,
                UseGlobalFogSkybox = false,
                UseTodSkyFogginess = false,
                UseTodScattering = true,
                DisableTodScattering = false,
                HeightFogMode = ResolveHeightFogMode()
            };

            CustomSeasonFogTuning tuning = isCustomSeason
                ? CustomSeasonFogTuningResolver.Resolve(season, profile)
                : null;

            float t = 0f;
            if (tuning != null && tuning.DynamicDistanceFogEnabled)
                t = CustomSeasonFogDynamics.ResolveT(season, tuning);

            FogApplyContext context = new FogApplyContext
            {
                Identity = identity,
                ReportedSeason = identity.ReportedSeason,
                EffectiveSeason = season,
                Profile = profile,
                CustomTuning = tuning,
                Model = model,
                Plan = plan,
                DynamicT = Mathf.Clamp01(t),
                IsCustomSeason = isCustomSeason,
                IsInScope = FogQualityScopeResolver.IsCurrentSeasonInScope(identity)
            };

            FogVisualStateResolver.ApplyToContext(context);
            SeasonVisualTransitionService.UpdateAndBlend(context);

            // Resolve near-body layer selection (Hybrid uses configurable mode; Scattering model uses scattering).
            context.NearBodyUsesScattering = context.IsCustomSeason && context.Plan != null && context.Plan.UseTodScattering && context.Plan.NearBodyMode == FogNearBodyMode.Scattering;
            context.NearBodyUsesHeightFog = context.IsCustomSeason && context.Plan != null && context.Plan.NearBodyMode == FogNearBodyMode.HeightFog && context.Plan.HeightFogMode == CustomSeasonGlobalFogHeightFogMode.Enabled;

            // If near-body scattering is not selected, ensure density is zero.
            if (!context.NearBodyUsesScattering)
                context.NearBodyScatteringDensity = 0f;

            return context;
        }
    }
}
