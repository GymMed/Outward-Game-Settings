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
        private static readonly SkyRendererFadeState _skyFade = new SkyRendererFadeState();
        private static MaterialPropertyBlock _skyMpb;
        private static readonly int _ColorId = Shader.PropertyToID("_Color");
        private static float _smoothedSkyFogginess = -1f;
        private static float _lastSkyFogUpdateTime = -1f;

        public static void Apply(FogApplyContext context)
        {
            TOD_Sky sky = TOD_Sky.Instance;
            if (sky == null || sky.Atmosphere == null || context == null)
                return;

            if (!context.IsCustomSeason || !context.IsInScope || context.Model == CustomSeasonFogModel.Disabled)
            {
                SmoothRestoreSkyOwnership(sky);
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
            _smoothedSkyFogginess = SmoothSkyFogginess(before, target, advanceTime: true);

            // Force ownership: custom fog decides sky fogginess. This prevents TOD/climate/day-night/snow from making sky randomly clear.
            if (lockSky || Mathf.Abs(sky.Atmosphere.Fogginess - _smoothedSkyFogginess) > 0.0005f)
                sky.Atmosphere.Fogginess = Mathf.Clamp01(_smoothedSkyFogginess);
            target = sky.Atmosphere.Fogginess;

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
            _smoothedSkyFogginess = SmoothSkyFogginess(sky.Atmosphere.Fogginess, target, advanceTime: false);
            if (lockSky || Mathf.Abs(sky.Atmosphere.Fogginess - _smoothedSkyFogginess) > 0.0005f)
                sky.Atmosphere.Fogginess = Mathf.Clamp01(_smoothedSkyFogginess);
            target = sky.Atmosphere.Fogginess;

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

                    // Keep sun/moon peeking slightly through fog for a natural gradient (terrain/sky stay foggy).
                    float celestialOcclusion = Mathf.Clamp01(skyOcclusion * 0.75f);
                    float sunPeekOcclusion = Mathf.Clamp01(skyOcclusion * 0.45f);

                    Shader.SetGlobalColor(sky.Resources.ID_SunSkyColor, Color.Lerp(sky.SunSkyColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonSkyColor, Color.Lerp(sky.MoonSkyColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_SunMeshColor, Color.Lerp(sky.SunMeshColor, skyMist, sunPeekOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonMeshColor, Color.Lerp(sky.MoonMeshColor, skyMist, celestialOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_SunCloudColor, Color.Lerp(sky.SunCloudColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonCloudColor, Color.Lerp(sky.MoonCloudColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_GroundColor, Color.Lerp(sky.GroundColor, skyMist, skyOcclusion));
                    Shader.SetGlobalColor(sky.Resources.ID_AmbientColor, Color.Lerp(sky.AmbientColor, skyMist, skyOcclusion * 0.5f));
                    Shader.SetGlobalColor(sky.Resources.ID_MoonHaloColor, Color.Lerp(sky.MoonHaloColor, Color.clear, skyOcclusion));

                    Shader.SetGlobalFloat(sky.Resources.ID_StarVisibility, Mathf.Lerp((1f - sky.Atmosphere.Fogginess) * (1f - sky.LerpValue), 0f, skyOcclusion));
                    Shader.SetGlobalFloat(sky.Resources.ID_SunMeshBrightness, Mathf.Lerp(sky.Sun.MeshBrightness * (1f - sky.Atmosphere.Fogginess), sky.Sun.MeshBrightness * 0.08f, sunPeekOcclusion));
                    Shader.SetGlobalFloat(sky.Resources.ID_MoonMeshBrightness, Mathf.Lerp(sky.Moon.MeshBrightness * (1f - sky.Atmosphere.Fogginess), 0f, celestialOcclusion));
                }

                // Enforce renderer visibility by fog occlusion. Smooth fade prevents winter/snow sky pop-in.
                if (sky.Components != null)
                {
                    float now = Time.realtimeSinceStartup;
                    float dt = _skyFade.LastUpdateTime > 0f ? Mathf.Clamp(now - _skyFade.LastUpdateTime, 0f, 0.5f) : 0f;
                    _skyFade.LastUpdateTime = now;

                    float cloudsTarget = 1f - Smooth01(Mathf.InverseLerp(0.20f, 0.80f, skyOcclusion));
                    float spaceTarget = 1f - Smooth01(Mathf.InverseLerp(0.10f, 0.45f, skyOcclusion));
                    float starsTarget = 1f - Smooth01(Mathf.InverseLerp(0.10f, 0.45f, skyOcclusion));
                    float sunTarget = 1f - Smooth01(Mathf.InverseLerp(0.35f, 0.95f, skyOcclusion)) * 0.35f; // keep faint sun peek
                    float moonTarget = 1f - Smooth01(Mathf.InverseLerp(0.35f, 0.95f, skyOcclusion)) * 0.60f;
                    _skyFade.Update(cloudsTarget, cloudsTarget, spaceTarget, starsTarget, sunTarget, moonTarget, dt);

                    ApplyRendererVisibility(sky.Components.SpaceRenderer, _skyFade.Space);
                    ApplyRendererVisibility(sky.Components.StarRenderer, _skyFade.Stars);
                    ApplyRendererVisibility(sky.Components.SunRenderer, _skyFade.Sun);
                    ApplyRendererVisibility(sky.Components.MoonRenderer, _skyFade.Moon);
                    ApplyRendererVisibility(sky.Components.ClearRenderer, _skyFade.Clear);
                    ApplyRendererVisibility(sky.Components.CloudRenderer, _skyFade.Clouds);
                    ApplyRenderersVisibility(sky.Components.BillboardRenderers, Mathf.Min(_skyFade.Clouds, _skyFade.Clear));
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

        private static float SmoothSkyFogginess(float current, float desired, bool advanceTime)
        {
            if (_smoothedSkyFogginess < 0f)
                _smoothedSkyFogginess = Mathf.Clamp01(current);

            float now = Time.realtimeSinceStartup;
            float dt = 0f;
            if (_lastSkyFogUpdateTime > 0f)
                dt = Mathf.Clamp(now - _lastSkyFogUpdateTime, 0f, 0.5f);
            if (advanceTime)
                _lastSkyFogUpdateTime = now;

            // First frame / no dt: keep current smoothed value (do NOT snap to desired).
            if (dt <= 0f)
                return Mathf.Clamp01(_smoothedSkyFogginess);

            float speed = desired >= _smoothedSkyFogginess ? 0.8f : 1.6f;
            _smoothedSkyFogginess = Mathf.MoveTowards(_smoothedSkyFogginess, Mathf.Clamp01(desired), Mathf.Max(0.01f, speed) * dt);
            return Mathf.Clamp01(_smoothedSkyFogginess);
        }

        private static void RestoreSkyOwnership(TOD_Sky sky)
        {
            _smoothedSkyFogginess = -1f;
            _lastSkyFogUpdateTime = -1f;
            _skyFade.Clouds = 1f; _skyFade.Clear = 1f; _skyFade.Space = 1f; _skyFade.Stars = 1f; _skyFade.Sun = 1f; _skyFade.Moon = 1f; _skyFade.LastUpdateTime = -1f;
            try
            {
                TodSkyFogBaselineStore.Restore(sky);
                if (sky?.Components != null)
                {
                    // Restore visibility control to vanilla/TOD. We only force-enabled/disabled these in custom scope.
                    SetRendererEnabled(sky.Components.SpaceRenderer, true);
                    SetRendererEnabled(sky.Components.StarRenderer, true);
                    SetRendererEnabled(sky.Components.SunRenderer, true);
                    SetRendererEnabled(sky.Components.MoonRenderer, true);
                    SetRendererEnabled(sky.Components.ClearRenderer, true);
                    SetRendererEnabled(sky.Components.CloudRenderer, true);
                    if (sky.Components.BillboardRenderers != null)
                    {
                        for (int i = 0; i < sky.Components.BillboardRenderers.Length; i++)
                            SetRendererEnabled(sky.Components.BillboardRenderers[i], true);
                    }
                    ClearSkyRendererMpb(sky.Components.SpaceRenderer);
                    ClearSkyRendererMpb(sky.Components.StarRenderer);
                    ClearSkyRendererMpb(sky.Components.SunRenderer);
                    ClearSkyRendererMpb(sky.Components.MoonRenderer);
                    ClearSkyRendererMpb(sky.Components.ClearRenderer);
                    ClearSkyRendererMpb(sky.Components.CloudRenderer);
                    if (sky.Components.BillboardRenderers != null)
                    {
                        for (int i = 0; i < sky.Components.BillboardRenderers.Length; i++)
                            ClearSkyRendererMpb(sky.Components.BillboardRenderers[i]);
                    }
                }
            }
            catch { }
        }

        private static void SmoothRestoreSkyOwnership(TOD_Sky sky)
        {
            try
            {
                if (sky?.Atmosphere == null)
                {
                    RestoreSkyOwnership(sky);
                    return;
                }

                TodSkyFogBaseline baseline = TodSkyFogBaselineStore.GetOrCapture(sky);
                float baselineFog = baseline != null ? baseline.Fogginess : sky.Atmosphere.Fogginess;
                if (_smoothedSkyFogginess < 0f)
                    _smoothedSkyFogginess = sky.Atmosphere.Fogginess;

                _smoothedSkyFogginess = SmoothSkyFogginess(sky.Atmosphere.Fogginess, baselineFog, advanceTime: true);
                sky.Atmosphere.Fogginess = Mathf.Clamp01(_smoothedSkyFogginess);

                // Fade sky renderers back in smoothly.
                float now = Time.realtimeSinceStartup;
                float dt = _skyFade.LastUpdateTime > 0f ? Mathf.Clamp(now - _skyFade.LastUpdateTime, 0f, 0.5f) : 0f;
                _skyFade.LastUpdateTime = now;
                _skyFade.Update(1f, 1f, 1f, 1f, 1f, 1f, dt);
                if (sky.Components != null)
                {
                    ApplyRendererVisibility(sky.Components.SpaceRenderer, _skyFade.Space);
                    ApplyRendererVisibility(sky.Components.StarRenderer, _skyFade.Stars);
                    ApplyRendererVisibility(sky.Components.SunRenderer, _skyFade.Sun);
                    ApplyRendererVisibility(sky.Components.MoonRenderer, _skyFade.Moon);
                    ApplyRendererVisibility(sky.Components.ClearRenderer, _skyFade.Clear);
                    ApplyRendererVisibility(sky.Components.CloudRenderer, _skyFade.Clouds);
                    ApplyRenderersVisibility(sky.Components.BillboardRenderers, Mathf.Min(_skyFade.Clouds, _skyFade.Clear));
                }

                // Once close enough, hand back fully.
                if (Mathf.Abs(sky.Atmosphere.Fogginess - baselineFog) <= 0.01f && _skyFade.Clouds >= 0.99f && _skyFade.Sun >= 0.99f)
                    RestoreSkyOwnership(sky);
            }
            catch
            {
                RestoreSkyOwnership(sky);
            }
        }

        private static void ClearSkyRendererMpb(Renderer renderer)
        {
            try
            {
                if (renderer == null) return;
                var mpb = _skyMpb ?? (_skyMpb = new MaterialPropertyBlock());
                mpb.Clear();
                renderer.SetPropertyBlock(mpb);
            }
            catch { }
        }

        private static void ApplyRendererVisibility(Renderer renderer, float visibility)
        {
            try
            {
                if (renderer == null) return;
                bool shouldEnable = visibility > 0.01f;
                if (renderer.enabled != shouldEnable)
                    renderer.enabled = shouldEnable;
                // Smooth fade for materials that expose color (best effort, no allocation-heavy path).
                if (shouldEnable && renderer.sharedMaterial != null)
                {
                    Material m = renderer.sharedMaterial;
                    if (m.HasProperty("_Color"))
                    {
                        Color c = m.GetColor("_Color");
                        c.a = Mathf.Clamp01(c.a * Mathf.Clamp01(visibility));
                        var mpb = _skyMpb ?? (_skyMpb = new MaterialPropertyBlock());
                        mpb.Clear();
                        renderer.GetPropertyBlock(mpb);
                        mpb.SetColor(_ColorId, c);
                        renderer.SetPropertyBlock(mpb);
                    }
                }
            }
            catch { }
        }

        private static void ApplyRenderersVisibility(Renderer[] renderers, float visibility)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                ApplyRendererVisibility(renderers[i], visibility);
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
