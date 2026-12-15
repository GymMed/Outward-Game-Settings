using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class GlobalFogTuner
    {
#if DEBUG
        private static float _lastDebugLogTime;
#endif

        public static void ApplyToCamera(Camera camera, FogQualityProfile profile)
        {
            ApplyToCamera(camera, profile, null);
        }

        public static void ApplyToCamera(Camera camera, FogQualityProfile profile, FogApplyContext context)
        {
            if (camera == null || profile == null)
                return;

            if (context == null)
                context = CustomSeasonFogStackResolver.BuildContext(profile);

            Component globalFog = camera.GetComponent("GlobalFog");
            if (globalFog == null)
                return;

            if (!context.IsCustomSeason || !context.IsInScope || context.Model == CustomSeasonFogModel.Disabled)
            {
                GlobalFogBaselineStore.Restore(globalFog);
                return;
            }

            GlobalFogBaselineStore.GetOrCapture(globalFog);

            // Ensure component stays active (weather/scene changes can leave it disabled).
            if (globalFog is Behaviour gfB && !gfB.enabled)
                gfB.enabled = true;

            if (context.Plan != null && context.Plan.UseGlobalFogSkybox)
            {
                ApplyCustomSeasonSkybox(globalFog, profile, context.EffectiveSeason ?? context.ReportedSeason, context);
            }

            if (context.Plan != null && context.Plan.UseDistanceFog)
            {
                // Distance fog is the main mist depth cue.
                ReflectionMemberAccessor.TrySetBool(globalFog, "distanceFog", true);
                ReflectionMemberAccessor.TrySetBool(globalFog, "excludeFarPixels", false);
                bool radial = FogQualityConfigs.CustomSeasonUseRadialDistanceFog == null || FogQualityConfigs.CustomSeasonUseRadialDistanceFog.Value;
                ReflectionMemberAccessor.TrySetBool(globalFog, "useRadialDistance", radial);
                float startDistance = context.HasResolvedVisualState
                    ? Mathf.Max(0f, context.DistanceFogStart)
                    : Mathf.Max(0f, FogQualityConfigs.CustomSeasonDistanceFogStartDistance?.Value ?? 18f);
                ReflectionMemberAccessor.TrySetFloat(globalFog, "startDistance", startDistance);
            }

            bool enableHeightFog = (context.Plan != null && context.Plan.HeightFogMode == CustomSeasonGlobalFogHeightFogMode.Enabled)
                || (context != null && context.NearBodyUsesHeightFog);
            if (enableHeightFog)
            {
                ReflectionMemberAccessor.TrySetBool(globalFog, "heightFog", true);
                float height = context != null && context.NearBodyUsesHeightFog
                    ? context.NearBodyHeightFogHeight
                    : (FogQualityConfigs.CustomSeasonGlobalFogHeight?.Value ?? 0f);

                // Local near-body mist: follow camera/player height so fog stays around character (not a world-Y band).
                if (context != null && context.NearBodyUsesHeightFog && (FogQualityConfigs.FoggySpiritsNearBodyHeightFollowCamera == null || FogQualityConfigs.FoggySpiritsNearBodyHeightFollowCamera.Value))
                {
                    float offset = FogQualityConfigs.FoggySpiritsNearBodyHeightOffset?.Value ?? 1.0f;
                    float refY = camera.transform.position.y;
                    Character local = CharacterManager.Instance != null ? CharacterManager.Instance.GetFirstLocalCharacter() : null;
                    if (local != null)
                        refY = local.CenterPosition.y;
                    height = refY - offset;
                }

                float heightDensity = context != null && context.NearBodyUsesHeightFog
                    ? Mathf.Max(0f, context.NearBodyHeightFogDensity)
                    : Mathf.Max(0f, FogQualityConfigs.CustomSeasonGlobalFogHeightDensity?.Value ?? 0.01f);
                ReflectionMemberAccessor.TrySetFloat(globalFog, "height", height);
                ReflectionMemberAccessor.TrySetFloat(globalFog, "heightDensity", heightDensity);
                ReflectionMemberAccessor.TrySetBool(globalFog, "excludeFarPixels", false);
            }
            else if (context.Plan != null && context.Plan.HeightFogMode == CustomSeasonGlobalFogHeightFogMode.Disabled)
            {
                TryDisableHeightFog(globalFog);
                TryDisablePostProcessFog(camera);
            }

#if DEBUG
            if (Time.realtimeSinceStartup - _lastDebugLogTime > 5f)
            {
                _lastDebugLogTime = Time.realtimeSinceStartup;
                float fogSkybox = -1f;
                float height = -1f;
                float heightDensity = -1f;
                float startDistance = -1f;
                bool heightFog = false;
                bool distanceFog = false;
                bool excludeFarPixels = true;
                ReflectionMemberAccessor.TryGetFloat(globalFog, "fogSkybox", out fogSkybox);
                ReflectionMemberAccessor.TryGetFloat(globalFog, "height", out height);
                ReflectionMemberAccessor.TryGetFloat(globalFog, "heightDensity", out heightDensity);
                ReflectionMemberAccessor.TryGetFloat(globalFog, "startDistance", out startDistance);
                ReflectionMemberAccessor.TryGetBool(globalFog, "heightFog", out heightFog);
                ReflectionMemberAccessor.TryGetBool(globalFog, "distanceFog", out distanceFog);
                ReflectionMemberAccessor.TryGetBool(globalFog, "excludeFarPixels", out excludeFarPixels);
                float skyFog = TOD_Sky.Instance?.Atmosphere != null ? TOD_Sky.Instance.Atmosphere.Fogginess : -1f;
                OutwardGameSettings.LogMessage($"[FogQuality] model={context.Model} custom='{context.Identity?.EffectiveCustomSeasonName}' t={context.DynamicT:0.00} seasonFog={(context.EffectiveSeason != null ? context.EffectiveSeason.FogDensity : -999f):0.000} renderFog={RenderSettings.fogDensity:0.0000} fogA={RenderSettings.fogColor.a:0.000} fogMode={RenderSettings.fogMode} globalFog.distance={distanceFog} excludeFar={excludeFarPixels} start={startDistance:0.0} heightFog={heightFog} height={height:0.00} hDensity={heightDensity:0.00} skybox={fogSkybox:0.000} skyFogginess={skyFog:0.000}");
            }
#endif
        }

        public static void ApplyToCharacterCameras(FogQualityProfile profile)
        {
            ApplyToCharacterCameras(profile, null);
        }

        public static void ApplyToCharacterCameras(FogQualityProfile profile, FogApplyContext context)
        {
            if (profile == null)
                return;

            if (CharacterManager.Instance == null || CharacterManager.Instance.Characters == null)
                return;

            if (context == null)
                context = CustomSeasonFogStackResolver.BuildContext(profile);

            for (int i = 0; i < CharacterManager.Instance.Characters.Count; i++)
            {
                Character character = CharacterManager.Instance.Characters.Values[i];
                if (character == null || character.CharacterCamera == null || character.CharacterCamera.CameraScript == null)
                    continue;

                ApplyToCamera(character.CharacterCamera.CameraScript, profile, context);
            }
        }

        private static void ApplyCustomSeasonSkybox(Component globalFog, FogQualityProfile profile, Season season, FogApplyContext context)
        {
            float skyboxTarget;
            if (context != null && context.HasResolvedVisualState)
            {
                skyboxTarget = Mathf.Clamp01(context.SkyboxFog);
            }
            else
            {
                CustomSeasonFogTuning tuning = context?.CustomTuning ?? CustomSeasonFogTuningResolver.Resolve(season, profile);
                float t = (tuning.DynamicDistanceFogEnabled && context != null) ? CustomSeasonFogDynamics.ShapeSky(context.DynamicT) : 1f;
                float low = Mathf.Clamp01(tuning.SkyboxFogAtMin);
                float high = Mathf.Clamp01(tuning.SkyboxFogAtMax);
                if (high < low) high = low;
                skyboxTarget = Mathf.Clamp01(Mathf.Lerp(low, high, Mathf.Clamp01(t)));
            }

            ReflectionMemberAccessor.TrySetFloat(globalFog, "fogSkybox", skyboxTarget);
        }

        private static void TryDisableHeightFog(Component globalFog)
        {
            ReflectionMemberAccessor.TrySetBool(globalFog, "heightFog", false);
            ReflectionMemberAccessor.TrySetFloat(globalFog, "height", 0f);
            ReflectionMemberAccessor.TrySetFloat(globalFog, "heightDensity", 0f);
            // Do not touch startDistance here; distance fog owns it.
            ReflectionMemberAccessor.TrySetBool(globalFog, "excludeFarPixels", false);
        }

        private static void TryDisablePostProcessFog(Camera camera)
        {
            // Intentionally minimal: PostProcess fog disabling was experimental; avoid hard type dependency.
            // Height fog control is handled via GlobalFog component fields.
        }
    }
}
