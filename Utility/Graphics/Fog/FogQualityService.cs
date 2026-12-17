using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Orchestrates fog quality improvements on top of Outward's vanilla fog stack
    /// (RenderSettings distance fog + GlobalFog skybox blend + TOD_Scattering atmospheric fog).
    /// </summary>
    public static class FogQualityService
    {
#if DEBUG
        private static float _lastSkipLogTime;
        private static float _lastNearBodyFallbackLog;
#endif
        private static int _cachedFrame = -1;
        private static FogApplyContext _cachedContext;
        private static FogQualityProfile _cachedProfile;

        public static void ApplyToCameraQuality(CameraQuality cameraQuality)
        {
            if (!IsEnabled())
            {
                TryRestoreWhenDisabled(cameraQuality);
                return;
            }

            FogQualityProfile profile = FogQualityProfileResolver.Resolve();
            FogApplyContext context = CustomSeasonFogStackResolver.BuildContext(profile);
            CacheContext(profile, context);

            DistanceFogTuner.Apply(profile, context);
            TodScatteringFogTuner.Apply(cameraQuality, profile, context);

            // Also enforce GlobalFog and sky fogginess on camera-quality pass.
            Camera cam = cameraQuality != null ? cameraQuality.GetComponent<Camera>() : null;
            GlobalFogTuner.ApplyToCamera(cam, profile, context);
            TodSkyFogTuner.Apply(context);
            MistBlurTuner.Apply(cam, context);
        }

        public static void ApplyToEnvironmentConditions(EnvironmentConditions environmentConditions)
        {
            if (environmentConditions == null || !IsEnabled())
            {
                TryRestoreWhenDisabled(null);
                return;
            }

            FogQualityProfile profile = FogQualityProfileResolver.Resolve();
            FogApplyContext context = CustomSeasonFogStackResolver.BuildContext(profile);
            CacheContext(profile, context);

#if DEBUG
            if (!context.IsInScope && Time.realtimeSinceStartup - _lastSkipLogTime > 10f)
            {
                _lastSkipLogTime = Time.realtimeSinceStartup;
                OutwardGameSettings.LogMessage($"[FogQuality] skipped scope. model={context.Model} custom='{context.Identity?.EffectiveCustomSeasonName}' pendingFallback={context.Identity?.IsPendingRestoreFallback ?? false} reported='{context.Identity?.ReportedSeason?.name}' seasonId={environmentConditions.CurrentSeasonIndex}");
            }
#endif

            DistanceFogTuner.Apply(profile, context);
            GlobalFogTuner.ApplyToCharacterCameras(profile, context);
            TodSkyFogTuner.Apply(context);
            MistBlurTuner.ApplyToCharacterCameras(context);
        }

        /// <summary>
        /// Re-applies sky fog after TOD_WeatherManager.Update, which lerps Atmosphere.Fogginess every frame.
        /// </summary>
        public static void ApplySkyFogAfterWeatherManager()
        {
            if (!IsEnabled())
                return;

            FogApplyContext context = GetContextForCurrentFrame();
            if (context == null)
                return;

            TodSkyFogTuner.Apply(context);
        }

        /// <summary>
        /// Re-applies fog globals after TOD_Sky.LateUpdate overwrites shader globals.
        /// This prevents sky/scattering from diverging from distance-fog mist color.
        /// </summary>
        public static void ApplySkyFogAfterSkyLateUpdate()
        {
            if (!IsEnabled())
                return;

            FogApplyContext context = GetContextForCurrentFrame();
            if (context == null)
                return;

            TodSkyFogTuner.Apply(context);
        }

        /// <summary>
        /// Final per-camera apply point before GlobalFog renders. Ensures distance/sky fog values
        /// win over vanilla writers that run during Update/LateUpdate.
        /// </summary>
        public static void ApplyBeforeGlobalFog(Camera camera)
        {
            if (camera == null || !IsEnabled())
                return;

            FogApplyContext context = GetContextForCurrentFrame();
            if (context == null)
                return;

            FogQualityProfile profile = _cachedProfile ?? FogQualityProfileResolver.Resolve();
            DistanceFogTuner.Apply(profile, context);

            bool wantsScattering = context.IsCustomSeason && context.Plan != null && context.Plan.UseTodScattering;
            bool skyLocked = context.SkyFogLocked;
            // Scattering can repaint sky. When sky lock is active, prefer sky safety.
            bool allowScattering = wantsScattering && !skyLocked;
            if (allowScattering)
            {
                TodScatteringFogTuner.ApplyToCamera(camera, profile, context);
                FinalSkyOcclusionEnforcer.EnsureGlobalFogAfterScattering(camera);
            }
            else
            {
                TodScatteringFogTuner.Disable(camera);
                if (wantsScattering)
                {
                    // Sky-safe fallback: keep nearby fog via HeightFog when scattering is blocked.
                    context.NearBodyUsesScattering = false;
                    context.NearBodyUsesHeightFog = true;
                    if (context.NearBodyHeightFogDensity <= 0f && context.CustomTuning != null)
                    {
                        float t = context.CustomTuning.DynamicDistanceFogEnabled ? Mathf.Clamp01(context.DynamicT) : 1f;
                        context.NearBodyHeightFogHeight = context.CustomTuning.NearBodyHeightFogHeight;
                        context.NearBodyHeightFogDensity = Mathf.Lerp(context.CustomTuning.NearBodyHeightFogDensityAtMin, context.CustomTuning.NearBodyHeightFogDensityAtMax, t);
                    }
                    if (context.Plan != null)
                        context.Plan.HeightFogMode = CustomSeasonGlobalFogHeightFogMode.Enabled;
#if DEBUG
                    if (Time.realtimeSinceStartup - _lastNearBodyFallbackLog > 10f)
                    {
                        _lastNearBodyFallbackLog = Time.realtimeSinceStartup;
                        OutwardGameSettings.LogMessage($"[FogQuality][NearBody] requested=Scattering resolved=HeightFog reason=SkyLock/unsafe skyLocked={skyLocked} cam='{camera?.name}'");
                    }
#endif
                }
            }

            GlobalFogTuner.ApplyToCamera(camera, profile, context);
            TodSkyFogTuner.Apply(context);
            MistBlurTuner.Apply(camera, context);
            ItemHighlightFogTuner.Apply(context);
#if DEBUG
            LogFogDebug(camera, context);
#endif
        }

        internal static FogApplyContext GetContextForCurrentFrame()
        {
            int frame = Time.frameCount;
            if (_cachedContext != null && _cachedFrame == frame)
                return _cachedContext;

            FogQualityProfile profile = FogQualityProfileResolver.Resolve();
            FogApplyContext context = CustomSeasonFogStackResolver.BuildContext(profile);
            CacheContext(profile, context);
            return context;
        }

        private static void CacheContext(FogQualityProfile profile, FogApplyContext context)
        {
            _cachedProfile = profile;
            _cachedContext = context;
            _cachedFrame = Time.frameCount;
        }

        internal static void InvalidateContextCache()
        {
            _cachedFrame = -1;
            _cachedContext = null;
            _cachedProfile = null;
        }

        public static void ForceApplyNow()
        {
            try
            {
                InvalidateContextCache();
                ApplyToEnvironmentConditions(EnvironmentConditions.Instance);

                FogQualityProfile profile = FogQualityProfileResolver.Resolve();
                FogApplyContext context = CustomSeasonFogStackResolver.BuildContext(profile);
                CacheContext(profile, context);

                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    CameraQuality cameraQuality = mainCam.GetComponent<CameraQuality>();
                    if (cameraQuality != null)
                        ApplyToCameraQuality(cameraQuality);
                    ApplyBeforeGlobalFog(mainCam);
                }

                // Apply to all local character cameras (covers cases where Camera.main isn't the active gameplay camera).
                if (CharacterManager.Instance != null && CharacterManager.Instance.Characters != null)
                {
                    for (int i = 0; i < CharacterManager.Instance.Characters.Count; i++)
                    {
                        Character character = CharacterManager.Instance.Characters.Values[i];
                        if (character == null || character.CharacterCamera == null || character.CharacterCamera.CameraScript == null)
                            continue;
                        ApplyBeforeGlobalFog(character.CharacterCamera.CameraScript);
                    }
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"[FogQuality][Config] ForceApplyNow model={context.Model} t={context.DynamicT:0.00} custom={context.IsCustomSeason} inScope={context.IsInScope} blur={context.BlurIntensity:0.00} focus={context.BlurFocusDistance:0.0} camDist={(context.HasCameraToCharacterDistance ? context.CameraToCharacterDistance : -1f):0.0} fogStart={context.DistanceFogStart:0.0} fogEnd={context.DistanceFogEnd:0.0} density={context.DistanceFogDensity:0.0000}");
#endif
            }
            catch (System.Exception ex)
            {
                OutwardGameSettings.LogMessage($"FogQualityService@ForceApplyNow failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void TryRestoreWhenDisabled(CameraQuality cameraQuality)
        {
            // Best-effort restore: when disabled, restore sky fog baseline only (safe no-op if not captured).
            TodSkyFogBaselineStore.Restore(TOD_Sky.Instance);
            MistBlurTuner.DisableAllCharacterCameras();
            if (cameraQuality != null)
            {
                MistBlurTuner.Disable(cameraQuality.GetComponent<Camera>());
            }
        }

#if DEBUG
        private static float _lastFogDebugLogTime;
        private static void LogFogDebug(Camera camera, FogApplyContext context)
        {
            if (Time.realtimeSinceStartup - _lastFogDebugLogTime < 5f)
                return;
            _lastFogDebugLogTime = Time.realtimeSinceStartup;

            try
            {
                TOD_Sky sky = TOD_Sky.Instance;
                TOD_Scattering scattering = camera != null ? camera.GetComponent<TOD_Scattering>() : null;
                Component globalFog = camera != null ? camera.GetComponent("GlobalFog") : null;
                bool atmoEnabled = sky?.Components?.AtmosphereRenderer != null && sky.Components.AtmosphereRenderer.enabled;
                float gfStart = -1f, gfHeight = -1f, gfHeightDensity = -1f, gfSkybox = -1f;
                bool gfHeightFog = false, gfExcludeFar = false;
                if (globalFog != null)
                {
                    ReflectionMemberAccessor.TryGetFloat(globalFog, "startDistance", out gfStart);
                    ReflectionMemberAccessor.TryGetFloat(globalFog, "height", out gfHeight);
                    ReflectionMemberAccessor.TryGetFloat(globalFog, "heightDensity", out gfHeightDensity);
                    ReflectionMemberAccessor.TryGetFloat(globalFog, "fogSkybox", out gfSkybox);
                    ReflectionMemberAccessor.TryGetBool(globalFog, "heightFog", out gfHeightFog);
                    ReflectionMemberAccessor.TryGetBool(globalFog, "excludeFarPixels", out gfExcludeFar);
                }
                bool sunR = sky?.Components?.SunRenderer != null && sky.Components.SunRenderer.enabled;
                bool starR = sky?.Components?.StarRenderer != null && sky.Components.StarRenderer.enabled;
                bool moonR = sky?.Components?.MoonRenderer != null && sky.Components.MoonRenderer.enabled;
                bool spaceR = sky?.Components?.SpaceRenderer != null && sky.Components.SpaceRenderer.enabled;
                bool cloudR = sky?.Components?.CloudRenderer != null && sky.Components.CloudRenderer.enabled;
                bool clearR = sky?.Components?.ClearRenderer != null && sky.Components.ClearRenderer.enabled;
                int billboardCount = sky?.Components?.BillboardRenderers != null ? sky.Components.BillboardRenderers.Length : 0;
                OutwardGameSettings.LogMessage(
                    $"[FogQuality][Dbg] cam='{camera?.name}' model={context.Model} t={context.DynamicT:0.00} targetSkyFog={context.SkyFogginess:0.000} targetSkybox={context.SkyboxFog:0.000} minSkyOcc={context.SkyOcclusionFloor:0.00} lock={context.SkyFogLocked} inScope={context.IsInScope} custom={context.IsCustomSeason} " +
                    $"linear={context.UseLinearDistanceFog} start={context.DistanceFogStart:0.0} end={context.DistanceFogEnd:0.0} blurF={context.BlurFocusDistance:0.0} mist=({context.MistColor.r:0.00},{context.MistColor.g:0.00},{context.MistColor.b:0.00}) " +
                    $"renderFog={RenderSettings.fogDensity:0.0000} rsFog={RenderSettings.fog} fogMode={RenderSettings.fogMode} fogStart={RenderSettings.fogStartDistance:0.0} fogEnd={RenderSettings.fogEndDistance:0.0} fogColor=({RenderSettings.fogColor.r:0.00},{RenderSettings.fogColor.g:0.00},{RenderSettings.fogColor.b:0.00},{RenderSettings.fogColor.a:0.00}) " +
                    $"skyFogginess={(sky?.Atmosphere?.Fogginess ?? -1f):0.000} skyFogColor={(sky != null ? sky.FogColor.r : -1f):0.00}/{(sky != null ? sky.FogColor.g : -1f):0.00}/{(sky != null ? sky.FogColor.b : -1f):0.00} sunR={sunR} starR={starR} moonR={moonR} spaceR={spaceR} cloudR={cloudR} clearR={clearR} billboards={billboardCount} snowQty={(EnvironmentConditions.Instance != null ? EnvironmentConditions.Instance.SnowQuantity : -1f):0.00} " +
                    $"scattering={(scattering != null && scattering.enabled)} singlePass={(scattering != null && scattering.SinglePass)} scatterDensity={(scattering != null ? scattering.GlobalDensity : -1f):0.000} atmoRenderer={atmoEnabled} " +
                    $"nearReq={(context.Plan != null ? context.Plan.NearBodyMode.ToString() : "n/a")} nearScatter={context.NearBodyUsesScattering} nearHeight={context.NearBodyUsesHeightFog} nearHD={context.NearBodyHeightFogDensity:0.000} nearHH={context.NearBodyHeightFogHeight:0.0} " +
                    $"gfStart={gfStart:0.0} gfHeightFog={gfHeightFog} gfHeight={gfHeight:0.0} gfHeightDensity={gfHeightDensity:0.000} gfSkybox={gfSkybox:0.000} gfExcludeFar={gfExcludeFar}");
            }
            catch { }
        }
#endif

        private static bool IsEnabled()
        {
            return FogQualityConfigs.EnableFogQualityImprovements != null && FogQualityConfigs.EnableFogQualityImprovements.Value;
        }
    }
}
