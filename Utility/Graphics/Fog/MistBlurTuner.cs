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
    /// Falls back to disabling the old full-screen MistBlurEffect (never re-enables uniform blur).
    /// </summary>
    public static class MistBlurTuner
    {
        private static readonly Dictionary<int, DepthOfFieldMistBlurBaseline> _baselines = new Dictionary<int, DepthOfFieldMistBlurBaseline>();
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
        }

        public static void Apply(Camera camera, FogApplyContext context)
        {
            if (camera == null)
                return;

            DisableLegacyMistBlur(camera);

            object dof = GetDepthOfFieldSettings(camera, out string resolveReason);
            if (dof == null)
            {
#if DEBUG
                LogDof($"[FogQuality][Blur] unavailable: {resolveReason}");
#endif
                return;
            }

            int key = camera.GetInstanceID();
            if (!_baselines.TryGetValue(key, out DepthOfFieldMistBlurBaseline baseline))
            {
                baseline = CaptureBaseline(dof);
                _baselines[key] = baseline;
            }

            // Resolver owns blur profile (low/high mid/far, cap). Tuner only applies DOF params.
            float intensity = Mathf.Clamp01(GetIntensity(context));
            float maxIntensity = Mathf.Clamp01(FogQualityConfigs.CustomSeasonMistBlurMaxIntensity?.Value ?? 0.7f);
            intensity = Mathf.Min(intensity, maxIntensity);
            bool shouldEnable = ShouldEnable(context) && intensity > 0.001f;
            if (!shouldEnable)
            {
                Restore(dof, baseline);
                return;
            }

            ApplyDof(dof, baseline, intensity, context);
        }

        public static void Disable(Camera camera)
        {
            if (camera == null)
                return;

            DisableLegacyMistBlur(camera);

            object dof = GetDepthOfFieldSettings(camera, out _);
            if (dof == null)
                return;

            int key = camera.GetInstanceID();
            if (_baselines.TryGetValue(key, out DepthOfFieldMistBlurBaseline baseline))
                Restore(dof, baseline);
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

        internal static void RestoreAll()
        {
            DisableAllCharacterCameras();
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
                // Keep character sharp (focus = camera-to-character + offset), blur far distance strongly.
                float focusDistance = (context != null && context.HasResolvedVisualState && context.BlurFocusDistance > 0.1f)
                    ? Mathf.Clamp(context.BlurFocusDistance, 0.1f, 200f)
                    : Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocusDistance?.Value ?? 12f, 0.1f, 200f);
                float blurAperture = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurAperture?.Value ?? 8.0f, 0.1f, 32f);
                float maxFocalLength = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurFocalLength?.Value ?? 150f, 1f, 300f);
                int kernelSize = Mathf.Clamp(FogQualityConfigs.CustomSeasonMistBlurKernelSize?.Value ?? 2, 0, 3);

                // Higher aperture = sharper/less blur. Keep near clear at low intensity, increase blur with intensity.
                float aperture = Mathf.Lerp(32f, blurAperture, Mathf.Clamp01(intensity));
                float focalLength = Mathf.Lerp(1f, maxFocalLength, Mathf.Clamp01(intensity));

                // PostProcessEffectSettings: "active" is a plain bool property; "enabled" is a BoolParameter.
                SetMemberValue(dof, "active", true);
                SetParameterBool(dof, "enabled", true, true);
                SetParameterFloat(dof, "focusDistance", focusDistance, true);
                SetParameterFloat(dof, "aperture", aperture, true);
                SetParameterFloat(dof, "focalLength", focalLength, true);
                SetParameterEnumInt(dof, "kernelSize", kernelSize, true);

#if DEBUG
                LogDof($"[FogQuality][Blur] applied intensity={intensity:0.00} focus={focusDistance:0.0} aperture={aperture:0.00} focal={focalLength:0.0} kernel={kernelSize} t={(context!=null?context.DynamicT: -1f):0.00}");
#endif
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
            _dofType = Type.GetType("UnityEngine.Rendering.PostProcessing.DepthOfField, Unity.Postprocessing.Runtime");
            return _dofType;
        }

        private static MethodInfo FindGenericMethod(Type type, string name, Type genericArg)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name != name || !m.IsGenericMethodDefinition)
                    continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != 0)
                    continue;
                try { return m.MakeGenericMethod(genericArg); }
                catch { }
            }
            return null;
        }

        private static MethodInfo FindTryGetSettings(Type type, Type genericArg)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name != "TryGetSettings" || !m.IsGenericMethodDefinition)
                    continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != 1 || !ps[0].IsOut)
                    continue;
                try { return m.MakeGenericMethod(genericArg); }
                catch { }
            }
            return null;
        }

        private static void DisableLegacyMistBlur(Camera camera)
        {
            try
            {
                MistBlurEffect effect = camera.GetComponent<MistBlurEffect>();
                if (effect != null)
                    effect.Enabled = false;
            }
            catch
            {
            }
        }

        private static void CaptureFloat(object settings, string fieldName, out float value, out bool overrideState)
        {
            value = 0f;
            overrideState = false;
            object param = GetMemberValue(settings, fieldName);
            if (param == null) return;
            value = ToFloat(GetMemberValue(param, "value"), value);
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void CaptureEnumInt(object settings, string fieldName, out int value, out bool overrideState)
        {
            value = 0;
            overrideState = false;
            object param = GetMemberValue(settings, fieldName);
            if (param == null) return;
            object raw = GetMemberValue(param, "value");
            if (raw != null) value = (int)raw;
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void CaptureBoolParameter(object settings, string fieldName, out bool value, out bool overrideState)
        {
            value = false;
            overrideState = false;
            object param = GetMemberValue(settings, fieldName);
            if (param == null)
            {
                value = ToBool(GetMemberValue(settings, fieldName), false);
                return;
            }
            value = ToBool(GetMemberValue(param, "value"), false);
            overrideState = ToBool(GetMemberValue(param, "overrideState"), false);
        }

        private static void SetParameterFloat(object settings, string fieldName, float value, bool overrideState)
        {
            object param = GetMemberValue(settings, fieldName);
            if (param == null) return;
            SetMemberValue(param, "value", value);
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static void SetParameterEnumInt(object settings, string fieldName, int value, bool overrideState)
        {
            object param = GetMemberValue(settings, fieldName);
            if (param == null) return;
            object current = GetMemberValue(param, "value");
            if (current != null)
            {
                object enumValue = Enum.ToObject(current.GetType(), value);
                SetMemberValue(param, "value", enumValue);
            }
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static void SetParameterBool(object settings, string fieldName, bool value, bool overrideState)
        {
            object param = GetMemberValue(settings, fieldName);
            if (param == null) return;
            SetMemberValue(param, "value", value);
            SetMemberValue(param, "overrideState", overrideState);
        }

        private static object GetMemberValue(object obj, string name)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanRead) return p.GetValue(obj, null);
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) return f.GetValue(obj);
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
