using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class TodSkyFogTuner
    {
#if DEBUG
        private static float _lastDriftLogTime;
#endif
        public static void Apply(FogApplyContext context)
        {
            TOD_Sky sky = TOD_Sky.Instance;
            if (sky == null || sky.Atmosphere == null || context == null)
                return;

            if (!context.IsCustomSeason || !context.IsInScope || context.Model == CustomSeasonFogModel.Disabled)
            {
                TodSkyFogBaselineStore.Restore(sky);
                return;
            }

            TodSkyFogBaseline baseline = TodSkyFogBaselineStore.GetOrCapture(sky);

            if (context.Plan == null || !context.Plan.UseTodSkyFogginess)
            {
                if (baseline != null)
                    sky.Atmosphere.Fogginess = baseline.Fogginess;
                return;
            }

            float target = context.HasResolvedVisualState
                ? Mathf.Clamp01(context.SkyFogginess)
                : Mathf.Clamp01(ResolveTargetFogginess(context, baseline != null ? baseline.Fogginess : sky.Atmosphere.Fogginess));

            bool lockSky = context.SkyFogLocked || (context.CustomTuning != null && context.CustomTuning.DynamicDistanceFogEnabled);
            float before = sky.Atmosphere.Fogginess;
            // Force ownership: custom fog decides sky fogginess. This prevents TOD/climate/day-night/snow from making sky randomly clear.
            if (lockSky || target > sky.Atmosphere.Fogginess + 0.001f || Mathf.Abs(sky.Atmosphere.Fogginess - target) > 0.001f)
                sky.Atmosphere.Fogginess = target;

#if DEBUG
            if (lockSky && Mathf.Abs(before - target) > 0.05f && Time.realtimeSinceStartup - _lastDriftLogTime > 2f)
            {
                _lastDriftLogTime = Time.realtimeSinceStartup;
                OutwardGameSettings.LogMessage($"[FogQuality][Drift] skyFogginess corrected {before:0.000}->{target:0.000} t={context.DynamicT:0.00} minOcc={context.SkyOcclusionFloor:0.00} snow={(EnvironmentConditions.Instance != null ? EnvironmentConditions.Instance.SnowQuantity : -1f):0.00}");
            }
#endif

            EnsureAtmosphereRendererEnabled();
            ApplyShaderGlobals(sky, context, target);
        }

        /// <summary>
        /// Re-apply only shader globals after TOD_Sky.LateUpdate has written them.
        /// </summary>
        public static void ApplyShaderGlobalsOnly(FogApplyContext context)
        {
            TOD_Sky sky = TOD_Sky.Instance;
            if (sky == null || sky.Atmosphere == null || context == null)
                return;
            if (!context.IsCustomSeason || !context.IsInScope || context.Model == CustomSeasonFogModel.Disabled)
                return;
            if (context.Plan == null || !context.Plan.UseTodSkyFogginess)
                return;

            TodSkyFogBaseline baseline = TodSkyFogBaselineStore.GetOrCapture(sky);
            float target = context.HasResolvedVisualState
                ? Mathf.Clamp01(context.SkyFogginess)
                : Mathf.Clamp01(ResolveTargetFogginess(context, baseline != null ? baseline.Fogginess : sky.Atmosphere.Fogginess));

            bool lockSky = context.SkyFogLocked || (context.CustomTuning != null && context.CustomTuning.DynamicDistanceFogEnabled);
            if (lockSky || Mathf.Abs(sky.Atmosphere.Fogginess - target) > 0.001f)
                sky.Atmosphere.Fogginess = target;

            EnsureAtmosphereRendererEnabled();
            ApplyShaderGlobals(sky, context, target);
        }

        private static void ApplyShaderGlobals(TOD_Sky sky, FogApplyContext context, float fogginess)
        {
            try
            {
                if (sky.Resources == null)
                    return;

                float f = Mathf.Clamp01(fogginess);
                float skyOcclusion = Mathf.Clamp01(Mathf.InverseLerp(0.25f, 0.90f, f));
                // Sync TOD fog globals to the same mist used by distance fog, so sky/scattering do not create a seam.
                Color mist = context.HasResolvedVisualState ? context.MistColor : RenderSettings.fogColor;
                mist.a = 1f;
                Shader.SetGlobalColor(sky.Resources.ID_FogColor, mist);
                Shader.SetGlobalFloat(sky.Resources.ID_Fogginess, Mathf.Max(f, skyOcclusion));

                // Flatten sky/sun/moon glow so fog can smoothly take over (and snow/weather can't pop them back in).
                if (skyOcclusion > 0.001f)
                {
                    Color skyMist = Color.Lerp(sky.FogColor, mist, Mathf.Clamp01(0.35f + skyOcclusion * 0.65f));
                    skyMist.a = 1f;
                    Shader.SetGlobalColor(sky.Resources.ID_SunSkyColor, Color.Lerp(sky.SunSkyColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonSkyColor, Color.Lerp(sky.MoonSkyColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_SunMeshColor, Color.Lerp(sky.SunMeshColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonMeshColor, Color.Lerp(sky.MoonMeshColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_SunCloudColor, Color.Lerp(sky.SunCloudColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonCloudColor, Color.Lerp(sky.MoonCloudColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_GroundColor, Color.Lerp(sky.GroundColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_AmbientColor, Color.Lerp(sky.AmbientColor, skyMist, skyOcclusion * 0.5f));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonHaloColor, Color.Lerp(sky.MoonHaloColor, Color.clear, skyOcclusion));

                    Shader.SetGlobalFloat(sky.Resources.ID_StarVisibility, Mathf.Lerp((1f - sky.Atmosphere.Fogginess) * (1f - sky.LerpValue), 0f, skyOcclusion));
                    Shader.SetGlobalFloat(sky.Resources.ID_SunMeshBrightness, Mathf.Lerp(sky.Sun.MeshBrightness * (1f - sky.Atmosphere.Fogginess), 0f, skyOcclusion));
                    Shader.SetGlobalFloat(sky.Resources.ID_MoonMeshBrightness, Mathf.Lerp(sky.Moon.MeshBrightness * (1f - sky.Atmosphere.Fogginess), 0f, skyOcclusion));
                }

                // Enforce renderer visibility by fog occlusion. This prevents snow/day/weather from re-enabling sky elements through fog.
                if (sky.Components != null)
                {
                    bool hideCelestials = skyOcclusion >= 0.45f;
                    bool hideSpace = skyOcclusion >= 0.25f;
                    bool hideClouds = skyOcclusion >= 0.55f;
                    SetRendererEnabled(sky.Components.SpaceRenderer, !hideSpace);
                    SetRendererEnabled(sky.Components.StarRenderer, !hideCelestials);
                    SetRendererEnabled(sky.Components.SunRenderer, !hideCelestials);
                    SetRendererEnabled(sky.Components.MoonRenderer, !hideCelestials);
                    SetRendererEnabled(sky.Components.ClearRenderer, !hideClouds);
                    SetRendererEnabled(sky.Components.CloudRenderer, !hideClouds);
                    SetRenderersEnabled(sky.Components.BillboardRenderers, !hideClouds);
                }
            }
            catch
            {
                // best-effort; do not break fog tuning
            }
        }

        private static float ResolveTargetFogginess(FogApplyContext context, float baseline)
        {
            if (context == null)
                return baseline;

            if (context.CustomTuning != null)
            {
                CustomSeasonFogTuning tuning = context.CustomTuning;
                float min = Mathf.Clamp01(tuning.SkyFogginessAtMin);
                float max = Mathf.Clamp01(tuning.SkyFogginessAtMax);
                if (max < min) max = min;

                if (tuning.DynamicDistanceFogEnabled)
                {
                    float t = Mathf.Clamp01(context.DynamicT);
                    float skyT = CustomSeasonFogDynamics.ShapeSky(t);
                    float effectiveSkyT = Mathf.Max(skyT, t * 0.9f);
                    float floor = (FogQualityConfigs.CustomSeasonSkyFogLock == null || FogQualityConfigs.CustomSeasonSkyFogLock.Value)
                        ? Mathf.Clamp01(FogQualityConfigs.FoggySpiritsMinSkyOcclusion?.Value ?? 0.85f)
                        : 0f;
                    return Mathf.Lerp(min, max, Mathf.Clamp01(Mathf.Max(effectiveSkyT, floor)));
                }

                // Non-dynamic custom season: use configured dense value.
                return max;
            }

            return baseline;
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

        private static void SetRendererEnabled(Renderer renderer, bool enabled)
        {
            try
            {
                if (renderer != null && renderer.enabled != enabled)
                    renderer.enabled = enabled;
            }
            catch { }
        }

        private static void SetRenderersEnabled(Renderer[] renderers, bool enabled)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                SetRendererEnabled(renderers[i], enabled);
        }
    }
}
