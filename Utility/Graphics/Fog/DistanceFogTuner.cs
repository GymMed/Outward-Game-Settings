using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class DistanceFogTuner
    {
        private static bool _savedFogEnabled;
        private static bool _hasSavedFogEnabled;

        public static void Apply(FogQualityProfile profile)
        {
            Apply(profile, null);
        }

        public static void Apply(FogQualityProfile profile, FogApplyContext context)
        {
            if (profile == null)
                return;

            if (context == null)
                context = CustomSeasonFogStackResolver.BuildContext(profile);

            Season season = context.EffectiveSeason ?? context.ReportedSeason;
            if (!context.IsInScope)
            {
                RestoreRenderSettingsFogIfNeeded();
                return;
            }

            bool isCustomSeason = context.IsCustomSeason
                || (season != null && !string.IsNullOrEmpty(SeasonsManager.GetCustomSeasonName(season)));

            if (isCustomSeason && context.Plan != null && !context.Plan.UseDistanceFog)
            {
                RestoreRenderSettingsFogIfNeeded();
                return;
            }

            if (isCustomSeason)
            {
                // GlobalFog is primary (depth/skybox). Optionally keep RenderSettings material fog enabled
                // so water/transparent shaders that ignore GlobalFog depth still receive fog.
                bool useGlobalFog = context.Plan != null && (context.Plan.UseDistanceFog || context.Plan.UseGlobalFogSkybox);
                bool enableMaterialFog = useGlobalFog && FogQualityConfigs.CustomSeasonEnableMaterialFog != null && FogQualityConfigs.CustomSeasonEnableMaterialFog.Value;
                if (useGlobalFog)
                {
                    if (!_hasSavedFogEnabled)
                    {
                        _savedFogEnabled = RenderSettings.fog;
                        _hasSavedFogEnabled = true;
                    }
                    RenderSettings.fog = enableMaterialFog;
                }
                else
                {
                    RestoreRenderSettingsFogIfNeeded();
                    bool forceFog = FogQualityConfigs.CustomSeasonForceDistanceFog == null || FogQualityConfigs.CustomSeasonForceDistanceFog.Value;
                    if (forceFog)
                        RenderSettings.fog = true;
                }

                bool linear = context.HasResolvedVisualState ? context.UseLinearDistanceFog
                    : !string.Equals(FogQualityConfigs.CustomSeasonDistanceFogMode?.Value, "ExponentialSquared", System.StringComparison.OrdinalIgnoreCase);
                RenderSettings.fogMode = linear ? FogMode.Linear : FogMode.ExponentialSquared;

                float start = context.HasResolvedVisualState ? Mathf.Max(0f, context.DistanceFogStart)
                    : Mathf.Max(0f, FogQualityConfigs.CustomSeasonDistanceFogStartDistance?.Value ?? 18f);
                float end = context.HasResolvedVisualState ? Mathf.Max(start + 10f, context.DistanceFogEnd)
                    : Mathf.Max(start + 10f, FogQualityConfigs.CustomSeasonDistanceFogEndDistanceAtLow?.Value ?? 220f);
                if (!Mathf.Approximately(RenderSettings.fogStartDistance, start))
                    RenderSettings.fogStartDistance = start;
                if (!Mathf.Approximately(RenderSettings.fogEndDistance, end))
                    RenderSettings.fogEndDistance = end;

                if (enableMaterialFog)
                {
                    // Help water/custom shaders pick up fog variant when RenderSettings.fog is enabled.
                    Shader.DisableKeyword("FOG_LINEAR");
                    Shader.EnableKeyword("FOG_EXP2");
                    Shader.DisableKeyword("FOG_EXP");
                }
            }
            else
            {
                RestoreRenderSettingsFogIfNeeded();
                if (FogQualityConfigs.UseExponentialSquaredFog != null && FogQualityConfigs.UseExponentialSquaredFog.Value)
                {
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                }
            }

            float targetDensity;
            if (isCustomSeason && context.HasResolvedVisualState)
            {
                targetDensity = Mathf.Clamp(context.DistanceFogDensity, 0f, 0.5f);
            }
            else if (isCustomSeason)
            {
                CustomSeasonFogTuning tuning = context.CustomTuning ?? CustomSeasonFogTuningResolver.Resolve(season, profile);
                float t = tuning.DynamicDistanceFogEnabled ? CustomSeasonFogDynamics.ShapeDistance(context.DynamicT) : 1f;
                float minDensity = Mathf.Clamp(tuning.DistanceFogDensityAtMin, 0f, 0.5f);
                float maxDensity = Mathf.Clamp(tuning.DistanceFogDensityAtMax, 0f, 0.5f);
                if (maxDensity < minDensity)
                    maxDensity = minDensity;
                targetDensity = Mathf.Lerp(minDensity, maxDensity, Mathf.Clamp01(t));
            }
            else
            {
                float baseDensity = Mathf.Clamp(RenderSettings.fogColor.a * 0.0155f, 0f, 0.5f);
                if (baseDensity <= 0f)
                    return;
                float multiplier = Mathf.Clamp(profile.DistanceFogDensityMultiplier, 0.1f, 10f);
                targetDensity = Mathf.Clamp(baseDensity * multiplier, 0f, 0.5f);
            }

            // When material fog is enabled alongside GlobalFog, compensate shared density to avoid over-double-fog.
            if (isCustomSeason && FogQualityConfigs.CustomSeasonEnableMaterialFog != null && FogQualityConfigs.CustomSeasonEnableMaterialFog.Value
                && context != null && context.Plan != null && (context.Plan.UseDistanceFog || context.Plan.UseGlobalFogSkybox))
            {
                float matMult = Mathf.Clamp(FogQualityConfigs.CustomSeasonMaterialFogDensityMultiplier?.Value ?? 0.35f, 0.05f, 2f);
                targetDensity = Mathf.Clamp(targetDensity * matMult, 0f, 0.5f);
            }

            if (!Mathf.Approximately(RenderSettings.fogDensity, targetDensity))
                RenderSettings.fogDensity = targetDensity;

            if (isCustomSeason)
            {
                ApplyMistColor(context);
            }
        }

        private static void RestoreRenderSettingsFogIfNeeded()
        {
            if (!_hasSavedFogEnabled)
                return;
            RenderSettings.fog = _savedFogEnabled;
            _hasSavedFogEnabled = false;
        }

        private static void ApplyMistColor(FogApplyContext context)
        {
            Color c = RenderSettings.fogColor;
            Color target = c;

            if (context != null && context.HasResolvedVisualState)
            {
                target = context.MistColor;
                target.a = c.a;
            }
            else
            {
                CustomSeasonFogTuning tuning = context?.CustomTuning;
                if (tuning == null)
                    return;

                Color baseColor = c;
                if (TOD_Sky.Instance != null)
                {
                    Color skyFog = TOD_Sky.Instance.FogColor;
                    baseColor = new Color(skyFog.r, skyFog.g, skyFog.b, c.a);
                }

                Color mist = new Color(
                    Mathf.Clamp01(tuning.MistColorR),
                    Mathf.Clamp01(tuning.MistColorG),
                    Mathf.Clamp01(tuning.MistColorB),
                    c.a);

                float t = tuning.DynamicDistanceFogEnabled ? CustomSeasonFogDynamics.ShapeDistance(context.DynamicT) : 1f;
                float blend = Mathf.Lerp(Mathf.Clamp01(tuning.MistColorBlendAtMin), Mathf.Clamp01(tuning.MistColorBlendAtMax), Mathf.Clamp01(t));
                target = Color.Lerp(baseColor, mist, blend);
                target.a = c.a;
            }

            if (Mathf.Abs(c.r - target.r) > 0.001f || Mathf.Abs(c.g - target.g) > 0.001f || Mathf.Abs(c.b - target.b) > 0.001f)
                RenderSettings.fogColor = target;
        }
    }
}
