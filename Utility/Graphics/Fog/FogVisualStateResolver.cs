using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Custom;
using OutwardGameSettings.Utility.Seasons.Fog;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Resolves one coherent visual fog state from profile/tuning/dynamic T.
    /// Keeps distance fog, sky fog, scattering and blur decisions consistent.
    /// </summary>
    public static class FogVisualStateResolver
    {
#if DEBUG
        private static float _lastCamDistLogTime;
#endif
        public static void ApplyToContext(FogApplyContext context)
        {
            if (context == null)
                return;

            if (!context.IsCustomSeason || !context.IsInScope || context.Model == CustomSeasonFogModel.Disabled || context.CustomTuning == null)
            {
                context.HasResolvedVisualState = false;
                context.BlurIntensity = 0f;
                context.DenseMistDisablesScattering = false;
                return;
            }

            CustomSeasonFogTuning tuning = context.CustomTuning;
            float t = tuning.DynamicDistanceFogEnabled ? Mathf.Clamp01(context.DynamicT) : 1f;
            float distanceT = CustomSeasonFogDynamics.ShapeDistance(t);
            float skyT = CustomSeasonFogDynamics.ShapeSky(t);
            // Keep sky fog present during dynamic transitions (prevents "clear sky only when dynamic is on").
            float effectiveSkyT = Mathf.Max(skyT, Mathf.Clamp01(t) * 0.9f);

            bool allowSkyLock = tuning.EnableSkyFogLock && (FogQualityConfigs.CustomSeasonSkyFogLock == null || FogQualityConfigs.CustomSeasonSkyFogLock.Value);
            context.SkyFogLocked = allowSkyLock;
            context.SkyOcclusionFloor = Mathf.Clamp01(FogQualityConfigs.FoggySpiritsMinSkyOcclusion?.Value ?? 0.85f);
            if (context.SkyFogLocked)
                effectiveSkyT = Mathf.Max(effectiveSkyT, context.SkyOcclusionFloor);

            float minDensity = Mathf.Clamp(tuning.DistanceFogDensityAtMin, 0f, 0.5f);
            float maxDensity = Mathf.Clamp(tuning.DistanceFogDensityAtMax, 0f, 0.5f);
            if (maxDensity < minDensity) maxDensity = minDensity;
            context.DistanceFogDensity = Mathf.Lerp(minDensity, maxDensity, distanceT);

            ResolveCameraToCharacterDistance(context);
            ResolveDistanceRange(context, tuning, distanceT);

            float minSkybox = Mathf.Clamp01(tuning.SkyboxFogAtMin);
            float maxSkybox = Mathf.Clamp01(tuning.SkyboxFogAtMax);
            if (maxSkybox < minSkybox) maxSkybox = minSkybox;

            float minSkyFog = Mathf.Clamp01(tuning.SkyFogginessAtMin);
            float maxSkyFog = Mathf.Clamp01(tuning.SkyFogginessAtMax);
            if (maxSkyFog < minSkyFog) maxSkyFog = minSkyFog;

            // Sky is only visible near the lowest fog point. Hide quickly when fog starts building.
            // Also gate by distanceT so terrain/sky stay matched (terrain can remain gray farther away).
            float skyClearAmount = ResolveSkyClearAmount(context, t);
            float distanceClear = 1f - Mathf.Clamp01(distanceT);
            float horizonSkyClear = skyClearAmount * Mathf.Clamp01(Mathf.InverseLerp(0.15f, 0.85f, distanceClear));
            float skyFoggyT = 1f - horizonSkyClear;
            // Keep a slight response to fog t while hidden so dense phase is fully occluded.
            skyFoggyT = Mathf.Max(skyFoggyT, Mathf.Clamp01(t) * 0.85f);

            context.SkyboxFog = Mathf.Lerp(minSkybox, maxSkybox, Mathf.Clamp01(skyFoggyT));
            context.SkyFogginess = Mathf.Lerp(minSkyFog, maxSkyFog, Mathf.Clamp01(skyFoggyT));
            if (context.SkyFogLocked)
            {
                context.SkyboxFog = Mathf.Max(context.SkyboxFog, context.SkyOcclusionFloor);
                context.SkyFogginess = Mathf.Max(context.SkyFogginess, context.SkyOcclusionFloor);
            }

            context.NearBodyScatteringDensity = ResolveNearBodyScatteringDensity(context, tuning, distanceT);
            ResolveNearBodyHeightFog(context, tuning, distanceT);

            context.MistColor = ResolveMistColor(context, tuning, distanceT);

            float blurStartT = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurStartT?.Value ?? 0.25f);
            bool blurEnabled = tuning.EnableMistBlur && FogQualityConfigs.CustomSeasonMistBlurEnabled != null && FogQualityConfigs.CustomSeasonMistBlurEnabled.Value;
            if (blurEnabled)
            {
                float blurT = Mathf.Clamp01(Mathf.InverseLerp(blurStartT, 1f, skyT));
                context.BlurT = blurT;
                float lowMid = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurLowFogMidIntensity?.Value ?? 0.1f);
                float highMid = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurMidIntensity?.Value ?? 0.1f);
                float lowFar = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurLowFogFarIntensity?.Value ?? 0.55f);
                float highFar = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurFarIntensity?.Value ?? 0.8f);
                float maxIntensity = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurMaxIntensity?.Value ?? 0.7f);

                // 3-zone intent: near clear (focus), mid less blurry, far more blurry.
                // Low fog still keeps some far blur; dense fog increases both mid and far.
                float mid = Mathf.Lerp(lowMid, highMid, blurT);
                float far = Mathf.Lerp(lowFar, highFar, blurT);
                float blur = Mathf.Lerp(mid, far, blurT);
                context.BlurIntensity = Mathf.Clamp(blur, 0f, maxIntensity);
            }
            else
            {
                context.BlurIntensity = 0f;
                context.BlurT = 0f;
            }
            context.BlurFocusDistance = ResolveBlurFocusDistance(context);

            // Keep plan stable (no runtime mode switching) to avoid instant fog jumps.
            context.DenseMistDisablesScattering = false;

            context.HasResolvedVisualState = true;
        }

        private static Color ResolveMistColor(FogApplyContext context, CustomSeasonFogTuning tuning, float distanceT)
        {
            Color baseColor = RenderSettings.fogColor;
            if (TOD_Sky.Instance != null)
            {
                Color skyFog = TOD_Sky.Instance.FogColor;
                baseColor = new Color(skyFog.r, skyFog.g, skyFog.b, baseColor.a);
            }

            Color mist = new Color(
                Mathf.Clamp01(tuning.MistColorR),
                Mathf.Clamp01(tuning.MistColorG),
                Mathf.Clamp01(tuning.MistColorB),
                baseColor.a);

            // Optional per-area Foggy Spirits palette (smoothly blended across fog pulse transitions).
            bool usedAreaPalette = false;
            if (FogAreaColorResolver.IsEnabled() && context != null && context.Identity != null && context.Identity.IsCustomSeasonNamed(FoggySpiritsSeasonDefinition.Instance.Name))
            {
                SeasonFogCycleState fogState = FoggySpiritsSeasonDefinition.Instance.GetFogCycleState();
                FogAreaColorResolver.EnsurePaletteInitialized(fogState);
                mist = FogAreaColorResolver.ResolveCurrentMistColor(fogState, mist);
                usedAreaPalette = true;
            }

            float mistLum = Luminance(mist);
            float minLum = Mathf.Clamp(tuning.MistMinLuminance, 0f, 1f);
            float maxLum = Mathf.Clamp(Mathf.Max(minLum, usedAreaPalette ? 0.90f : 0.82f), 0.05f, 1f);

            // Lift dark mist (night/black fog). For area palettes preserve hue (scale up) instead of adding gray.
            // Exception: intentionally dark palettes (ash/black) should remain dark.
            bool allowDarkPalette = usedAreaPalette && mistLum <= 0.08f;
            if (mistLum < minLum && !allowDarkPalette)
            {
                if (usedAreaPalette && mistLum > 0.0001f)
                {
                    float scale = Mathf.Clamp01(minLum) / mistLum;
                    mist.r = Mathf.Clamp01(mist.r * scale);
                    mist.g = Mathf.Clamp01(mist.g * scale);
                    mist.b = Mathf.Clamp01(mist.b * scale);
                }
                else
                {
                    float lift = minLum - mistLum;
                    mist.r = Mathf.Clamp01(mist.r + lift);
                    mist.g = Mathf.Clamp01(mist.g + lift);
                    mist.b = Mathf.Clamp01(mist.b + lift);
                }
                mistLum = Luminance(mist);
            }
            if (mistLum > maxLum && mistLum > 0.0001f)
            {
                float scale = maxLum / mistLum;
                mist.r *= scale;
                mist.g *= scale;
                mist.b *= scale;
            }

            float blendAtMin = Mathf.Clamp01(tuning.MistColorBlendAtMin);
            float blendAtMax = Mathf.Clamp01(tuning.MistColorBlendAtMax);
            if (usedAreaPalette)
            {
                // Keep palette colors readable (less washed out by base fog/gray lift).
                blendAtMin = Mathf.Max(blendAtMin, 0.20f);
                blendAtMax = Mathf.Max(blendAtMax, 0.55f);
            }
            float blend = Mathf.Lerp(blendAtMin, blendAtMax, Mathf.Clamp01(distanceT));
            Color aligned = Color.Lerp(baseColor, mist, blend);
            aligned.a = baseColor.a;
            return aligned;
        }

        private static void ResolveDistanceRange(FogApplyContext context, CustomSeasonFogTuning tuning, float distanceT)
        {
            string mode = FogQualityConfigs.CustomSeasonDistanceFogMode?.Value;
            context.UseLinearDistanceFog = !string.Equals(mode, "ExponentialSquared", System.StringComparison.OrdinalIgnoreCase);

            float configuredStart = Mathf.Max(0f, FogQualityConfigs.CustomSeasonDistanceFogStartDistance?.Value ?? 18f);
            float clearRadius = Mathf.Max(0f, FogQualityConfigs.CustomSeasonCharacterClearRadius?.Value ?? 10f);

            // Keep fog clear around the character (camera-zoom aware). Distance fog is camera-relative in Unity,
            // so compensate by camera-to-character distance to avoid fog moving closer/farther when zooming.
            float start = Mathf.Max(configuredStart, clearRadius);
            if (context != null && context.HasCameraToCharacterDistance)
                start = Mathf.Max(start, context.CameraToCharacterDistance + clearRadius);
            context.DistanceFogStart = start;

            float endLow = Mathf.Max(start + 10f, tuning.DistanceFogEndAtMin <= 0f ? 220f : tuning.DistanceFogEndAtMin);
            float endHigh = Mathf.Max(start + 10f, tuning.DistanceFogEndAtMax <= 0f ? 85f : tuning.DistanceFogEndAtMax);
            // Interpolate: at low t (clear) use endLow (farther), at high t (dense) use endHigh (closer).
            context.DistanceFogEnd = Mathf.Lerp(endLow, endHigh, Mathf.Clamp01(distanceT));
            if (context.DistanceFogEnd < start + 10f)
                context.DistanceFogEnd = start + 10f;
        }

        private static float ResolveBlurFocusDistance(FogApplyContext context)
        {
            float fallback = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocusDistance?.Value ?? 12f, 0.1f, 200f);
            float offset = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocusOffsetFromCharacter?.Value ?? 0f, 0f, 50f);
            if (context != null && context.HasCameraToCharacterDistance)
            {
                // Focus must track actual camera-to-character distance so the character stays sharp.
                // Smoothing is handled by FogCameraDistanceSampler; do not force a large floor.
                return Mathf.Clamp(context.CameraToCharacterDistance + offset, 1f, 200f);
            }
            return fallback;
        }

        private static void ResolveCameraToCharacterDistance(FogApplyContext context)
        {
            if (context == null)
                return;
            context.CameraToCharacterDistance = 0f;
            context.HasCameraToCharacterDistance = false;
            try
            {
                Character character = CharacterManager.Instance != null ? CharacterManager.Instance.GetFirstLocalCharacter() : null;
                if (character == null || character.CharacterCamera == null || character.CharacterCamera.CameraScript == null)
                    return;
                Camera cam = character.CharacterCamera.CameraScript;
                float raw;
                float smoothed = FogCameraDistanceSampler.GetSmoothedDistance(character, cam, out raw);
                if (smoothed <= 0.01f)
                    return;
                context.CameraToCharacterDistance = smoothed;
                context.HasCameraToCharacterDistance = true;
#if DEBUG
                if (Time.realtimeSinceStartup - _lastCamDistLogTime > 5f)
                {
                    _lastCamDistLogTime = Time.realtimeSinceStartup;
                    OutwardGameSettings.LogMessage($"[FogQuality][Cam] raw={raw:0.00} smoothed={smoothed:0.00} focusFloor={(FogQualityConfigs.CustomSeasonMistBlurFocusDistance?.Value ?? 12f):0.0} offset={(FogQualityConfigs.CustomSeasonMistBlurFocusOffsetFromCharacter?.Value ?? 0f):0.0}");
                }
#endif
            }
            catch { }
        }

        private static float ResolveNearBodyScatteringDensity(FogApplyContext context, CustomSeasonFogTuning tuning, float distanceT)
        {
            if (context == null || context.Plan == null || !context.Plan.UseTodScattering)
                return 0f;
            if (tuning == null)
                return 0f;

            float min = Mathf.Clamp01(tuning.NearBodyScatteringDensityAtMin);
            float max = Mathf.Clamp01(tuning.NearBodyScatteringDensityAtMax);
            if (max < min) max = min;
            return Mathf.Lerp(min, max, Mathf.Clamp01(distanceT));
        }

        private static float ResolveSkyClearAmount(FogApplyContext context, float fogT)
        {
            // 1 = sky clear/visible, 0 = sky hidden/foggy.
            if (context == null)
                return 0f;

            // Manual floor can force always-hidden sky.
            if (context.SkyFogLocked && context.SkyOcclusionFloor >= 0.999f)
                return 0f;

            float revealMaxT = Mathf.Clamp01(FogQualityConfigs.FoggySpiritsSkyRevealMaxT?.Value ?? 0.12f);
            float hideMinT = Mathf.Clamp01(FogQualityConfigs.FoggySpiritsSkyHideMinT?.Value ?? 0.25f);
            if (hideMinT < revealMaxT) hideMinT = revealMaxT;
            float transitionSeconds = Mathf.Max(0.05f, FogQualityConfigs.FoggySpiritsSkyTransitionSeconds?.Value ?? 0.75f);

            // Use FoggySpirits cycle state for hysteresis when available.
            SeasonFogCycleState state = null;
            if (context.Identity != null && context.Identity.IsCustomSeasonNamed(FoggySpiritsSeasonDefinition.Instance.Name))
                state = FoggySpiritsSeasonDefinition.Instance.GetFogCycleState();

            bool targetVisible;
            if (fogT <= revealMaxT)
                targetVisible = true;
            else if (fogT >= hideMinT)
                targetVisible = false;
            else
                targetVisible = state != null ? state.SkyVisibleLatched : (fogT <= ((revealMaxT + hideMinT) * 0.5f));

            if (state != null)
                state.SkyVisibleLatched = targetVisible;

            float target = targetVisible ? 1f : 0f;
            float current = state != null ? Mathf.Clamp01(state.SkyVisibility01) : target;
            float now = Time.realtimeSinceStartup;
            float dt = 0f;
            if (state != null)
            {
                if (state.LastSkyPolicyUpdateTime > 0f)
                    dt = Mathf.Clamp(now - state.LastSkyPolicyUpdateTime, 0f, 2f);
                else
                    current = target; // first evaluation: no spawn fade
                state.LastSkyPolicyUpdateTime = now;
            }
            else
            {
                dt = Time.deltaTime;
            }

            // Hide faster than reveal to avoid "sky visible while fog is already building".
            float hideSeconds = transitionSeconds;
            float revealSeconds = Mathf.Max(transitionSeconds, 1.0f);
            float speed = 1f / Mathf.Max(0.01f, targetVisible ? revealSeconds : hideSeconds);
            float step = 1f - Mathf.Exp(-speed * dt);
            current = Mathf.Lerp(current, target, Mathf.Clamp01(step));

            if (state != null)
                state.SkyVisibility01 = current;

            return Mathf.Clamp01(current);
        }

        private static void ResolveNearBodyHeightFog(FogApplyContext context, CustomSeasonFogTuning tuning, float distanceT)
        {
            if (context == null || context.Plan == null || context.Plan.NearBodyMode != FogNearBodyMode.HeightFog)
            {
                if (context != null)
                {
                    context.NearBodyHeightFogDensity = 0f;
                }
                return;
            }

            float min = Mathf.Max(0f, tuning != null ? tuning.NearBodyHeightFogDensityAtMin : 0f);
            float max = Mathf.Max(0f, tuning != null ? tuning.NearBodyHeightFogDensityAtMax : 0.02f);
            if (max < min) max = min;
            context.NearBodyHeightFogHeight = tuning != null ? tuning.NearBodyHeightFogHeight : 0f;
            context.NearBodyHeightFogDensity = Mathf.Lerp(min, max, Mathf.Clamp01(distanceT));
        }

        private static float Luminance(Color c)
        {
            return (c.r * 0.2126f) + (c.g * 0.7152f) + (c.b * 0.0722f);
        }
    }
}
