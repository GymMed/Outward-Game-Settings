using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Seasons;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Drives a depth-aware far-distance mist blur using PPv2 DepthOfField when available.
    /// Foggy-Spirits-only: non-Foggy contexts must fade/restore to baseline.
    /// </summary>
    public static class MistBlurTuner
    {
        private static readonly Dictionary<int, MistBlurCameraState> _states = new Dictionary<int, MistBlurCameraState>();
        private static Type _dofType;
        private static bool _dofTypeResolved;
#if DEBUG
        private static float _lastDebugLogTime;
#endif

        public static void ApplyToCharacterCameras(FogApplyContext context)
        {
            if (CharacterManager.Instance == null || CharacterManager.Instance.Characters == null)
                return;

            for (int i = 0; i < CharacterManager.Instance.Characters.Count; i++)
            {
                Character character = CharacterManager.Instance.Characters.Values[i];
                if (character == null || character.CharacterCamera == null || character.CharacterCamera.CameraScript == null)
                    continue;

                Apply(character.CharacterCamera.CameraScript, context);
            }

            // Deterministic cleanup: if blur is not allowed, ensure all known overrides are restored/fading.
            if (!ShouldEnable(context))
                RestorePendingOrActiveStates();
        }

        public static void Apply(Camera camera, FogApplyContext context)
        {
            if (camera == null)
                return;

            try
            {
                DisableLegacyMistBlur(camera);

                int key = camera.GetInstanceID();
                MistBlurCameraState state = GetOrCreateState(key, camera);
                float dt = GetDeltaTime(state);
                bool shouldEnable = ShouldEnable(context);

                float targetIntensity = 0f;
                if (shouldEnable)
                {
                    targetIntensity = Mathf.Clamp01(GetIntensity(context));
                    float maxIntensity = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurMaxIntensity?.Value ?? 0.7f);
                    targetIntensity = Mathf.Min(targetIntensity, maxIntensity);
                    shouldEnable = targetIntensity > 0.001f;
                }

                object dof = GetDepthOfFieldSettings(camera, out string resolveReason);

                if (!shouldEnable)
                {
                    // Use blended target from season transition (game-minutes), or 0 when fully disabled.
                    float blendedTarget = (context != null && context.HasResolvedVisualState) ? Mathf.Clamp01(context.BlurIntensity) : 0f;
                    HandleDisable(state, camera, dof, dt, context, resolveReason, blendedTarget);
                    return;
                }

                if (dof == null)
                {
                    // Cannot apply now; keep state for future frames (no reset).
                    state.RestorePending = state.HasActiveOverride || state.RestorePending;
#if DEBUG
                    LogDof($"[FogQuality][Blur] unavailable (enable) cam='{SafeCameraName(camera)}' reason={resolveReason} hasOverride={state.HasActiveOverride} pending={state.RestorePending} season='{context?.Identity?.EffectiveCustomSeasonName}'");
#endif
                    return;
                }

                EnsureBaseline(state, dof);

                float rampSpeed = 1.5f;
                state.CurrentIntensity = Mathf.MoveTowards(state.CurrentIntensity, targetIntensity, rampSpeed * dt);
                ApplyDof(dof, baseline: state.Baseline, intensity: state.CurrentIntensity, context: context);
                state.HasActiveOverride = true;
                state.RestorePending = false;
            }
            catch (Exception ex)
            {
#if DEBUG
                LogDof($"[FogQuality][Blur] Apply exception: {ex.Message}");
#endif
            }
        }

        public static void Disable(Camera camera)
        {
            if (camera == null)
                return;

            try
            {
                DisableLegacyMistBlur(camera);

                int key = camera.GetInstanceID();
                if (!_states.TryGetValue(key, out MistBlurCameraState state))
                    return;

                state.RestorePending = state.HasActiveOverride || state.RestorePending || state.CurrentIntensity > 0.001f;
                TryRestoreState(state);
            }
            catch { }
        }

        public static void DisableAllCharacterCameras()
        {
            if (CharacterManager.Instance == null || CharacterManager.Instance.Characters == null)
                return;

            for (int i = 0; i < CharacterManager.Instance.Characters.Count; i++)
            {
                Character character = CharacterManager.Instance.Characters.Values[i];
                if (character == null || character.CharacterCamera == null || character.CharacterCamera.CameraScript == null)
                    continue;

                Disable(character.CharacterCamera.CameraScript);
            }
        }

        public static void RestorePendingOrActiveStates()
        {
            if (_states.Count == 0)
                return;

            List<int> dead = null;
            foreach (var kv in _states)
            {
                MistBlurCameraState state = kv.Value;
                if (state == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(kv.Key);
                    continue;
                }

                if (!state.HasActiveOverride && !state.RestorePending && state.CurrentIntensity <= 0.001f)
                    continue;

                if (!TryRestoreState(state))
                {
                    // Keep pending if camera/DOF temporarily unavailable.
                    if (state.CameraRef == null || !state.CameraRef.TryGetTarget(out Camera cam) || cam == null)
                    {
                        if (dead == null) dead = new List<int>();
                        dead.Add(kv.Key);
                    }
                }
            }

            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++)
                    _states.Remove(dead[i]);
            }
        }

        internal static void RestoreAll()
        {
            RestorePendingOrActiveStates();
            DisableAllCharacterCameras();
        }

        private static void HandleDisable(MistBlurCameraState state, Camera camera, object dof, float dt, FogApplyContext context, string resolveReason, float targetIntensity)
        {
            bool hadOverride = state.HasActiveOverride || state.RestorePending || state.CurrentIntensity > 0.001f;
            if (!hadOverride && targetIntensity <= 0.001f)
                return;

            state.RestorePending = targetIntensity <= 0.001f;

            if (dof == null)
            {
                // Do not reset intensity; retry restore next frame.
#if DEBUG
                LogDof($"[FogQuality][BlurScope] restore pending (no dof) cam='{SafeCameraName(camera)}' reason={resolveReason} prev={state.CurrentIntensity:0.00} target={targetIntensity:0.00} season='{context?.Identity?.EffectiveCustomSeasonName}' pendingFallback={context?.Identity?.IsPendingRestoreFallback}");
#endif
                return;
            }

            EnsureBaseline(state, dof);

            float fadeSpeed = 0.8f;
            state.CurrentIntensity = Mathf.MoveTowards(state.CurrentIntensity, Mathf.Clamp01(targetIntensity), fadeSpeed * dt);

            if (state.CurrentIntensity <= 0.001f && targetIntensity <= 0.001f)
            {
                Restore(dof, state.Baseline);
                state.CurrentIntensity = 0f;
                state.HasActiveOverride = false;
                state.RestorePending = false;
#if DEBUG
                LogDof($"[FogQuality][BlurScope] restored baseline cam='{SafeCameraName(camera)}' season='{context?.Identity?.EffectiveCustomSeasonName}' inScope={context?.IsInScope} custom={context?.IsCustomSeason} pendingFallback={context?.Identity?.IsPendingRestoreFallback}");
#endif
                return;
            }

            ApplyDof(dof, state.Baseline, state.CurrentIntensity, context);
            state.HasActiveOverride = state.CurrentIntensity > 0.001f;
#if DEBUG
            LogDof($"[FogQuality][BlurScope] fading cam='{SafeCameraName(camera)}' current={state.CurrentIntensity:0.00} target={targetIntensity:0.00} season='{context?.Identity?.EffectiveCustomSeasonName}' pendingFallback={context?.Identity?.IsPendingRestoreFallback}");
#endif
        }

        private static bool TryRestoreState(MistBlurCameraState state)
        {
            if (state == null)
                return true;

            Camera cam = null;
            if (state.CameraRef != null)
                state.CameraRef.TryGetTarget(out cam);

            if (cam == null)
                return false;

            try
            {
                object dof = GetDepthOfFieldSettings(cam, out _);
                if (dof == null)
                {
                    state.RestorePending = state.HasActiveOverride || state.CurrentIntensity > 0.001f;
                    return false;
                }

                if (state.Baseline == null)
                    state.Baseline = CaptureBaseline(dof);

                Restore(dof, state.Baseline);
                state.CurrentIntensity = 0f;
                state.HasActiveOverride = false;
                state.RestorePending = false;
                return true;
            }
            catch
            {
                state.RestorePending = state.HasActiveOverride || state.CurrentIntensity > 0.001f;
                return false;
            }
        }

        private static MistBlurCameraState GetOrCreateState(int key, Camera camera)
        {
            if (!_states.TryGetValue(key, out MistBlurCameraState state) || state == null)
            {
                state = new MistBlurCameraState();
                _states[key] = state;
            }
            state.CameraRef = new WeakReference<Camera>(camera);
            return state;
        }

        private static float GetDeltaTime(MistBlurCameraState state)
        {
            float now = Time.realtimeSinceStartup;
            float last = state.LastUpdateTime > 0f ? state.LastUpdateTime : now;
            state.LastUpdateTime = now;
            return Mathf.Clamp(now - last, 0f, 0.5f);
        }

        private static void EnsureBaseline(MistBlurCameraState state, object dof)
        {
            if (state.Baseline == null)
                state.Baseline = CaptureBaseline(dof);
        }

        private static bool ShouldEnable(FogApplyContext context)
        {
            if (context == null)
                return false;
            if (FogQualityConfigs.CustomSeasonMistBlurEnabled == null || !FogQualityConfigs.CustomSeasonMistBlurEnabled.Value)
                return false;
            if (!context.IsCustomSeason || !context.IsInScope)
                return false;
            if (context.Model == CustomSeasonFogModel.Disabled)
                return false;
            if (context.CustomTuning == null || !context.CustomTuning.EnableMistBlur)
                return false;
            if (context.Identity == null || !string.Equals(context.Identity.EffectiveCustomSeasonName, Seasons.Custom.CustomSeasonRegistry.FoggySpirits.Name, StringComparison.Ordinal))
                return false;
            if (context.Plan == null || !context.Plan.UseDistanceFog)
                return false;
            return true;
        }

        private static float GetIntensity(FogApplyContext context)
        {
            if (context == null)
                return 0f;
            if (context.HasResolvedVisualState)
                return Mathf.Clamp01(context.BlurIntensity);

            float startT = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurStartT?.Value ?? 0.30f);
            float shapedT = CustomSeasonFogDynamics.ShapeSky(context.DynamicT);
            return Mathf.Clamp01(Mathf.InverseLerp(startT, 1f, shapedT));
        }

        private static void ApplyDof(object dof, DepthOfFieldMistBlurBaseline baseline, float intensity, FogApplyContext context)
        {
            try
            {
                float focusDistance = (context != null && context.HasResolvedVisualState && context.BlurFocusDistance > 0.1f)
                    ? Mathf.Clamp(context.BlurFocusDistance, 0.1f, 200f)
                    : Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocusDistance?.Value ?? 12f, 0.1f, 200f);
                float blurAperture = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurAperture?.Value ?? 8.0f, 0.1f, 32f);
                float fallbackFocal = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocalLength?.Value ?? 120f, 1f, 300f);
                float focalLow = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtLowFog?.Value ?? 125f, 1f, 300f);
                float focalHigh = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtHighFog?.Value ?? 120f, 1f, 300f);
                int kernelSize = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurKernelSize?.Value ?? 2, 0, 3);
                float blurT = context != null ? Mathf.Clamp01(context.BlurT) : Mathf.Clamp01(intensity);

                float aperture = Mathf.Lerp(32f, blurAperture, Mathf.Clamp01(intensity));
                float focalLength = Mathf.Lerp(focalLow, focalHigh, blurT);
                if (FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtLowFog == null && FogQualityConfigs.CustomSeasonMistBlurFocalLengthAtHighFog == null)
                    focalLength = fallbackFocal;

                SetMemberValue(dof, "active", true);
                SetParameterBool(dof, "enabled", true, true);
                SetParameterFloat(dof, "focusDistance", focusDistance, true);
                SetParameterFloat(dof, "aperture", aperture, true);
                SetParameterFloat(dof, "focalLength", focalLength, true);
                SetParameterEnumInt(dof, "kernelSize", kernelSize, true);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"[FogQuality] DOF mist blur apply failed: {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void Restore(object dof, DepthOfFieldMistBlurBaseline baseline)
        {
            if (dof == null || baseline == null || !baseline.Captured)
                return;

            try
            {
                SetMemberValue(dof, "active", baseline.Active);
                SetParameterBool(dof, "enabled", baseline.Enabled, baseline.EnabledOverride);
                SetParameterFloat(dof, "focusDistance", baseline.FocusDistance, baseline.FocusDistanceOverride);
                SetParameterFloat(dof, "aperture", baseline.Aperture, baseline.ApertureOverride);
                SetParameterFloat(dof, "focalLength", baseline.FocalLength, baseline.FocalLengthOverride);
                SetParameterEnumInt(dof, "kernelSize", baseline.KernelSize, baseline.KernelSizeOverride);
            }
            catch
            {
            }
        }

        private static DepthOfFieldMistBlurBaseline CaptureBaseline(object dof)
        {
            DepthOfFieldMistBlurBaseline baseline = new DepthOfFieldMistBlurBaseline { Captured = true };
            try
            {
                baseline.Active = ToBool(GetMemberValue(dof, "active"), false);
                CaptureBoolParameter(dof, "enabled", out baseline.Enabled, out baseline.EnabledOverride);
                CaptureFloat(dof, "focusDistance", out baseline.FocusDistance, out baseline.FocusDistanceOverride);
                CaptureFloat(dof, "aperture", out baseline.Aperture, out baseline.ApertureOverride);
                CaptureFloat(dof, "focalLength", out baseline.FocalLength, out baseline.FocalLengthOverride);
                CaptureEnumInt(dof, "kernelSize", out baseline.KernelSize, out baseline.KernelSizeOverride);
            }
            catch
            {
            }
            return baseline;
        }

        private static object GetDepthOfFieldSettings(Camera camera, out string reason)
        {
            reason = "unknown";
            try
            {
                CameraQuality quality = camera.GetComponent<CameraQuality>();
                if (quality == null) { reason = "no CameraQuality"; return null; }

                FieldInfo profileField = typeof(CameraQuality).GetField("m_profile", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object profile = profileField != null ? profileField.GetValue(quality) : null;
                if (profile == null) { reason = "no PostProcessProfile"; return null; }

                Type dofType = ResolveDofType();
                if (dofType == null) { reason = "DepthOfField type not found"; return null; }

                MethodInfo getSetting = FindGenericMethod(profile.GetType(), "GetSetting", dofType);
                if (getSetting != null)
                {
                    object setting = getSetting.Invoke(profile, null);
                    if (setting != null) { reason = "ok"; return setting; }
                }

                MethodInfo tryGet = FindTryGetSettings(profile.GetType(), dofType);
                if (tryGet != null)
                {
                    object[] args = new object[] { null };
                    object ok = tryGet.Invoke(profile, args);
                    if (ok is bool b && b && args[0] != null) { reason = "ok"; return args[0]; }
                }

                MethodInfo addSettings = FindGenericMethod(profile.GetType(), "AddSettings", dofType);
                if (addSettings != null)
                {
                    object added = addSettings.Invoke(profile, null);
                    if (added != null) { reason = "ok-added"; return added; }
                }

                reason = "profile has no DepthOfField setting";
            }
            catch (Exception ex)
            {
                reason = ex.Message;
            }
            return null;
        }

        private static Type ResolveDofType()
        {
            if (_dofTypeResolved)
                return _dofType;
            _dofTypeResolved = true;

            try
            {
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    Type t = assemblies[i].GetType("UnityEngine.Rendering.PostProcessing.DepthOfField", false);
                    if (t != null)
                    {
                        _dofType = t;
                        return _dofType;
                    }
                }
            }
            catch { }

            return null;
        }

        private static MethodInfo FindGenericMethod(Type type, string methodName, Type genericArg)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (!string.Equals(m.Name, methodName, StringComparison.Ordinal)) continue;
                if (!m.IsGenericMethodDefinition) continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length != 0) continue;
                return m.MakeGenericMethod(genericArg);
            }
            return null;
        }

        private static MethodInfo FindTryGetSettings(Type type, Type genericArg)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (!string.Equals(m.Name, "TryGetSettings", StringComparison.Ordinal)) continue;
                if (!m.IsGenericMethodDefinition) continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length != 1 || !p[0].IsOut) continue;
                return m.MakeGenericMethod(genericArg);
            }
            return null;
        }

        private static void CaptureBoolParameter(object settings, string parameterName, out bool value, out bool overrideState)
        {
            value = false;
            overrideState = false;
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            value = ToBool(GetMemberValue(param, "value"), false);
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void CaptureFloat(object settings, string parameterName, out float value, out bool overrideState)
        {
            value = 0f;
            overrideState = false;
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            value = ToFloat(GetMemberValue(param, "value"), 0f);
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void CaptureEnumInt(object settings, string parameterName, out int value, out bool overrideState)
        {
            value = 0;
            overrideState = false;
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            object raw = GetMemberValue(param, "value");
            value = raw != null ? (int)raw : 0;
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void SetParameterBool(object settings, string parameterName, bool value, bool overrideState)
        {
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            SetMemberValue(param, "value", value);
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static void SetParameterFloat(object settings, string parameterName, float value, bool overrideState)
        {
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            SetMemberValue(param, "value", value);
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static void SetParameterEnumInt(object settings, string parameterName, int value, bool overrideState)
        {
            object param = GetMemberValue(settings, parameterName);
            if (param == null) return;
            object raw = GetMemberValue(param, "value");
            if (raw != null)
            {
                object enumValue = Enum.ToObject(raw.GetType(), value);
                SetMemberValue(param, "value", enumValue);
            }
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static object GetMemberValue(object obj, string name)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanRead)
                return p.GetValue(obj, null);
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null)
                return f.GetValue(obj);
            return null;
        }

        private static void SetMemberValue(object obj, string name, object value)
        {
            if (obj == null) return;
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanWrite)
            {
                p.SetValue(obj, value, null);
                return;
            }
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null)
            {
                f.SetValue(obj, value);
            }
        }

        private static float ToFloat(object value, float fallback)
        {
            if (value is float f) return f;
            if (value is double d) return (float)d;
            if (value is int i) return i;
            return fallback;
        }

        private static bool ToBool(object value, bool fallback)
        {
            if (value is bool b) return b;
            return fallback;
        }

        private static string SafeCameraName(Camera camera)
        {
            try { return camera != null ? camera.name : "(null)"; }
            catch { return "(destroyed)"; }
        }

        private static void DisableLegacyMistBlur(Camera camera)
        {
            try
            {
                MistBlurEffect[] effects = camera.GetComponentsInChildren<MistBlurEffect>(true);
                if (effects == null) return;
                for (int i = 0; i < effects.Length; i++)
                {
                    if (effects[i] != null && effects[i].enabled)
                        effects[i].enabled = false;
                }
            }
            catch { }
        }

#if DEBUG
        private static void LogDof(string message)
        {
            if (Time.realtimeSinceStartup - _lastDebugLogTime < 5f)
                return;
            _lastDebugLogTime = Time.realtimeSinceStartup;
            OutwardGameSettings.LogMessage(message);
        }
#endif
    }
}
