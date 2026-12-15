using OutwardGameSettings.Managers;
using System;
using System.Collections;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    /// <summary>
    /// Owns smooth runtime weather transitions for seasons. Uses a single active transition per channel
    /// to prevent overlapping coroutines from fighting over the same value.
    /// </summary>
    public static class SeasonWeatherTransitionService
    {
        public sealed class FogTransitionSnapshot
        {
            public float StartValue;
            public float TargetValue;
            public float LastAppliedValue;
            public float DurationSeconds;
            public float ElapsedSeconds;
            public bool IsActive;
            public bool WasInterrupted;

            public float RemainingSeconds => Mathf.Max(0f, DurationSeconds - ElapsedSeconds);
        }

        public sealed class FogTransitionSettings
        {
            public float DurationSeconds = 20f;
            public bool UseSmoothStep = true;
            public float SnapThreshold = 0.0005f;

            public static FogTransitionSettings Default => new FogTransitionSettings();

            public FogTransitionSettings Clone()
            {
                return new FogTransitionSettings
                {
                    DurationSeconds = DurationSeconds,
                    UseSmoothStep = UseSmoothStep,
                    SnapThreshold = SnapThreshold
                };
            }

            public void Sanitize()
            {
                if (float.IsNaN(DurationSeconds) || float.IsInfinity(DurationSeconds) || DurationSeconds < 0.1f)
                    DurationSeconds = 0.1f;
                if (float.IsNaN(SnapThreshold) || float.IsInfinity(SnapThreshold) || SnapThreshold < 0f)
                    SnapThreshold = 0.0005f;
            }
        }

        public sealed class SnowTransitionSettings
        {
            public float DurationSeconds = 20f;
            public bool UseSmoothStep = true;
            public float SnapThreshold = 0.001f;

            public static SnowTransitionSettings Default => new SnowTransitionSettings();

            public void Sanitize()
            {
                if (float.IsNaN(DurationSeconds) || float.IsInfinity(DurationSeconds) || DurationSeconds < 0.1f)
                    DurationSeconds = 0.1f;
                if (float.IsNaN(SnapThreshold) || float.IsInfinity(SnapThreshold) || SnapThreshold < 0f)
                    SnapThreshold = 0.001f;
            }
        }

        private static Coroutine _activeFogTransition;
        private static MonoBehaviour _activeFogRunner;
        private static object _activeFogToken;
        private static FogRuntimeState _activeFogState;
        private static Coroutine _activeSnowTransition;
        private static MonoBehaviour _activeSnowRunner;
        private static object _activeSnowToken;

        private sealed class FogRuntimeState
        {
            public Func<Season> SeasonProvider;
            public FogTransitionSettings Settings;
            public float StartValue;
            public float TargetValue;
            public float LastAppliedValue;
            public float DurationSeconds;
            public float ElapsedSeconds;
            public bool IsActive;
            public bool WasInterrupted;
            public Action<float> OnApplied;
            public Action<FogTransitionSnapshot> OnCompleted;
        }

        public static Coroutine StartFogTransition(float targetFogDensity, FogTransitionSettings settings = null)
        {
            return StartFogTransition(EnemyWaveManager.Instance, null, targetFogDensity, settings, null, null);
        }

        public static Coroutine StartFogTransition(MonoBehaviour runner, Func<Season> seasonProvider, float targetFogDensity, FogTransitionSettings settings = null)
        {
            return StartFogTransition(runner, seasonProvider, targetFogDensity, settings, null, null);
        }

        public static Coroutine StartFogTransition(
            MonoBehaviour runner,
            Func<Season> seasonProvider,
            float targetFogDensity,
            FogTransitionSettings settings,
            Action<float> onApplied,
            Action<FogTransitionSnapshot> onCompleted)
        {
            if (runner == null)
                runner = EnemyWaveManager.Instance;
            if (runner == null)
                return null;

            targetFogDensity = Mathf.Clamp01(targetFogDensity);
            FogTransitionSettings effectiveSettings = (settings ?? FogTransitionSettings.Default).Clone();
            effectiveSettings.Sanitize();

            // If same target is already active, keep progress (prevents visible restart/stutter).
            if (_activeFogState != null && _activeFogState.IsActive &&
                Mathf.Abs(_activeFogState.TargetValue - targetFogDensity) <= effectiveSettings.SnapThreshold)
            {
                _activeFogState.OnApplied = onApplied ?? _activeFogState.OnApplied;
                _activeFogState.OnCompleted = onCompleted ?? _activeFogState.OnCompleted;
                _activeFogState.SeasonProvider = seasonProvider ?? _activeFogState.SeasonProvider;
                return _activeFogTransition;
            }

            StopFogTransition(clearState: true);

            object token = new object();
            _activeFogToken = token;
            _activeFogRunner = runner;
            _activeFogState = new FogRuntimeState
            {
                SeasonProvider = seasonProvider,
                Settings = effectiveSettings,
                StartValue = float.NaN,
                TargetValue = targetFogDensity,
                LastAppliedValue = float.NaN,
                DurationSeconds = effectiveSettings.DurationSeconds,
                ElapsedSeconds = 0f,
                IsActive = true,
                WasInterrupted = false,
                OnApplied = onApplied,
                OnCompleted = onCompleted
            };

            _activeFogTransition = runner.StartCoroutine(ShiftFogRoutine(token));
            return _activeFogTransition;
        }

        public static void InterruptFogTransition()
        {
            if (_activeFogState != null && _activeFogState.IsActive)
            {
                _activeFogState.IsActive = false;
                _activeFogState.WasInterrupted = true;
            }
            StopFogTransition(clearState: false);
        }

        public static void StopFogTransition()
        {
            StopFogTransition(clearState: true);
        }

        public static void StopFogTransition(bool clearState)
        {
            try
            {
                if (_activeFogRunner != null && _activeFogTransition != null)
                    _activeFogRunner.StopCoroutine(_activeFogTransition);
            }
            catch
            {
                // Runner/Coroutine may be invalid during scene teardown.
            }
            finally
            {
                _activeFogTransition = null;
                _activeFogRunner = null;
                _activeFogToken = null;
                if (clearState)
                    _activeFogState = null;
            }
        }

        public static FogTransitionSnapshot GetFogTransitionSnapshot()
        {
            FogRuntimeState state = _activeFogState;
            if (state == null)
                return null;

            return new FogTransitionSnapshot
            {
                StartValue = state.StartValue,
                TargetValue = state.TargetValue,
                LastAppliedValue = state.LastAppliedValue,
                DurationSeconds = state.DurationSeconds,
                ElapsedSeconds = state.ElapsedSeconds,
                IsActive = state.IsActive,
                WasInterrupted = state.WasInterrupted
            };
        }

        public static float GetLastAppliedFogDensity(float fallback = -1f)
        {
            FogRuntimeState state = _activeFogState;
            if (state == null || float.IsNaN(state.LastAppliedValue))
                return fallback;
            return state.LastAppliedValue;
        }

        public static void ClearFogTransitionState()
        {
            StopFogTransition(clearState: true);
        }

        public static Coroutine ResumeFogTransition(
            MonoBehaviour runner,
            Func<Season> seasonProvider,
            float fallbackTarget,
            FogTransitionSettings settings = null,
            Action<float> onApplied = null,
            Action<FogTransitionSnapshot> onCompleted = null)
        {
            FogRuntimeState state = _activeFogState;
            if (state == null)
                return StartFogTransition(runner, seasonProvider, fallbackTarget, settings, onApplied, onCompleted);

            float target = state.TargetValue;
            if (float.IsNaN(target) || target < 0f)
                target = fallbackTarget;

            float remaining = state.RemainingSeconds();
            if (state.IsActive && remaining > 0.05f)
            {
                FogTransitionSettings resumeSettings = (settings ?? state.Settings ?? FogTransitionSettings.Default).Clone();
                resumeSettings.DurationSeconds = Mathf.Max(0.1f, remaining);
                resumeSettings.Sanitize();

                // Resume from the last applied value (not from midpoint / not from target).
                StopFogTransition(clearState: false);
                object token = new object();
                _activeFogToken = token;
                _activeFogRunner = runner ?? EnemyWaveManager.Instance;
                if (_activeFogRunner == null)
                    return null;

                state.SeasonProvider = seasonProvider ?? state.SeasonProvider;
                state.Settings = resumeSettings;
                state.TargetValue = Mathf.Clamp01(target);
                state.StartValue = !float.IsNaN(state.LastAppliedValue) ? state.LastAppliedValue : state.StartValue;
                state.DurationSeconds = resumeSettings.DurationSeconds;
                state.ElapsedSeconds = 0f;
                state.IsActive = true;
                state.WasInterrupted = false;
                if (onApplied != null) state.OnApplied = onApplied;
                if (onCompleted != null) state.OnCompleted = onCompleted;

                _activeFogTransition = _activeFogRunner.StartCoroutine(ShiftFogRoutine(token));
                return _activeFogTransition;
            }

            // No active transition to resume; just ensure target is applied smoothly from current displayed.
            if (float.IsNaN(target) || target < 0f)
                return null;

            return StartFogTransition(runner, seasonProvider, target, settings, onApplied, onCompleted);
        }

        private static float RemainingSeconds(this FogRuntimeState state)
        {
            if (state == null)
                return 0f;
            return Mathf.Max(0f, state.DurationSeconds - state.ElapsedSeconds);
        }

        public static Coroutine StartSnowTransition(float targetSnowQuantity, SnowTransitionSettings settings = null)
        {
            return StartSnowTransition(EnemyWaveManager.Instance, targetSnowQuantity, settings);
        }

        public static Coroutine StartSnowTransition(MonoBehaviour runner, float targetSnowQuantity, SnowTransitionSettings settings = null)
        {
            if (runner == null)
                runner = EnemyWaveManager.Instance;
            if (runner == null)
                return null;

            StopSnowTransition();

            SnowTransitionSettings effectiveSettings = settings ?? SnowTransitionSettings.Default;
            // Copy/sanitize local values without mutating caller-owned instance unexpectedly.
            SnowTransitionSettings sanitized = new SnowTransitionSettings
            {
                DurationSeconds = effectiveSettings.DurationSeconds,
                UseSmoothStep = effectiveSettings.UseSmoothStep,
                SnapThreshold = effectiveSettings.SnapThreshold
            };
            sanitized.Sanitize();

            object token = new object();
            _activeSnowToken = token;
            _activeSnowRunner = runner;
            _activeSnowTransition = runner.StartCoroutine(ShiftSnowRoutine(targetSnowQuantity, sanitized, token));
            return _activeSnowTransition;
        }

        public static void InterruptSnowTransition()
        {
            // Snow has no resume state yet; stop safely without throwing during teardown.
            StopSnowTransition();
        }

        public static void StopSnowTransition()
        {
            try
            {
                if (_activeSnowRunner != null && _activeSnowTransition != null)
                    _activeSnowRunner.StopCoroutine(_activeSnowTransition);
            }
            catch
            {
                // Runner/Coroutine may be invalid during scene teardown.
            }
            finally
            {
                _activeSnowTransition = null;
                _activeSnowRunner = null;
                _activeSnowToken = null;
            }
        }

        // Legacy wrappers (kept for compatibility). Prefer StartFogTransition/StartSnowTransition.
        public static IEnumerator ShiftFogTo(float targetFogDensity, float stepSize = 0.002f, float delaySeconds = 0.2f)
        {
            float duration = EstimateLegacyDuration(GetCurrentSeasonFogDensity(), targetFogDensity, stepSize, delaySeconds, 0.0005f);
            FogTransitionSettings settings = new FogTransitionSettings { DurationSeconds = duration, UseSmoothStep = true, SnapThreshold = 0.0005f };
            // Legacy direct routine (no managed state). Kept for compatibility.
            Season season = EnvironmentConditions.Instance?.CurrentSeason;
            if (season == null)
                yield break;

            targetFogDensity = Mathf.Clamp01(targetFogDensity);
            float start = season.FogDensity;
            if (Mathf.Abs(start - targetFogDensity) <= settings.SnapThreshold)
            {
                season.FogDensity = targetFogDensity;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                season = EnvironmentConditions.Instance?.CurrentSeason;
                if (season == null)
                    yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
                season.FogDensity = Mathf.Lerp(start, targetFogDensity, settings.UseSmoothStep ? Mathf.SmoothStep(0f, 1f, t) : t);
                yield return null;
            }

            season = EnvironmentConditions.Instance?.CurrentSeason;
            if (season != null)
                season.FogDensity = targetFogDensity;
        }

        public static IEnumerator ShiftSnowQuantityTo(float targetSnowQuantity, float stepSize = 0.02f, float delaySeconds = 0.2f)
        {
            float current = EnvironmentConditions.Instance != null ? EnvironmentConditions.Instance.SnowQuantity : targetSnowQuantity;
            float duration = EstimateLegacyDuration(current, targetSnowQuantity, stepSize, delaySeconds, 0.001f);
            return ShiftSnowRoutine(targetSnowQuantity, new SnowTransitionSettings { DurationSeconds = duration, UseSmoothStep = true, SnapThreshold = 0.001f }, null);
        }

        private static IEnumerator ShiftFogRoutine(object token)
        {
            FogRuntimeState state = _activeFogState;
            if (state == null)
                yield break;

            try
            {
                // Wait briefly for season object to become available (scene load window).
                Season season = ResolveSeason(state.SeasonProvider);
                float wait = 0f;
                while (season == null && wait < 10f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                    season = ResolveSeason(state.SeasonProvider);
                }
                if (season == null)
                    yield break;

                float targetFogDensity = Mathf.Clamp01(state.TargetValue);
                float start = !float.IsNaN(state.StartValue) ? state.StartValue : season.FogDensity;
                start = Mathf.Clamp01(start);
                state.StartValue = start;
                state.TargetValue = targetFogDensity;

                if (Mathf.Abs(start - targetFogDensity) <= state.Settings.SnapThreshold)
                {
                    ApplyFogValue(state, season, targetFogDensity);
                    yield break;
                }

                float duration = Mathf.Max(0.1f, state.DurationSeconds);
                while (state.ElapsedSeconds < duration)
                {
                    season = ResolveSeason(state.SeasonProvider);
                    if (season == null)
                    {
                        // Scene transition / teardown window: pause briefly, do not snap.
                        yield return null;
                        continue;
                    }

                    state.ElapsedSeconds += Mathf.Min(Time.deltaTime, 0.1f);
                    float t = Mathf.Clamp01(state.ElapsedSeconds / duration);
                    float eased = state.Settings.UseSmoothStep ? Mathf.SmoothStep(0f, 1f, t) : t;
                    float value = Mathf.Lerp(start, targetFogDensity, eased);
                    ApplyFogValue(state, season, value);
                    yield return null;
                }

                season = ResolveSeason(state.SeasonProvider);
                if (season != null)
                    ApplyFogValue(state, season, targetFogDensity);
            }
            finally
            {
                if (ReferenceEquals(_activeFogToken, token))
                {
                    if (_activeFogState != null)
                    {
                        _activeFogState.IsActive = false;
                        FogTransitionSnapshot snapshot = GetFogTransitionSnapshot();
                        try { _activeFogState.OnCompleted?.Invoke(snapshot); } catch { }
                    }
                    _activeFogTransition = null;
                    _activeFogRunner = null;
                    _activeFogToken = null;
                    // Keep _activeFogState so Displayed/LastApplied can be resumed after scene loads.
                }
            }
        }

        private static void ApplyFogValue(FogRuntimeState state, Season season, float value)
        {
            if (season == null)
                return;
            float clamped = Mathf.Clamp01(value);
            season.FogDensity = clamped;
            if (state != null)
            {
                state.LastAppliedValue = clamped;
                try { state.OnApplied?.Invoke(clamped); } catch { }
            }
        }

        private static IEnumerator ShiftSnowRoutine(float targetSnowQuantity, SnowTransitionSettings settings, object token)
        {
            try
            {
                EnvironmentConditions env = EnvironmentConditions.Instance;
                if (env == null)
                    yield break;

                targetSnowQuantity = Mathf.Max(0f, targetSnowQuantity);
                float start = env.SnowQuantity;
                if (Mathf.Abs(start - targetSnowQuantity) <= settings.SnapThreshold)
                {
                    env.SnowQuantity = targetSnowQuantity;
                    yield break;
                }

                float elapsed = 0f;
                float duration = Mathf.Max(0.1f, settings.DurationSeconds);
                while (elapsed < duration)
                {
                    env = EnvironmentConditions.Instance;
                    if (env == null)
                        yield break;

                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float eased = settings.UseSmoothStep ? Mathf.SmoothStep(0f, 1f, t) : t;
                    env.SnowQuantity = Mathf.Lerp(start, targetSnowQuantity, eased);
                    yield return null;
                }

                env = EnvironmentConditions.Instance;
                if (env != null)
                    env.SnowQuantity = targetSnowQuantity;
            }
            finally
            {
                if (ReferenceEquals(_activeSnowToken, token))
                {
                    _activeSnowTransition = null;
                    _activeSnowRunner = null;
                    _activeSnowToken = null;
                }
            }
        }

        private static Season ResolveSeason(Func<Season> seasonProvider)
        {
            try
            {
                if (seasonProvider != null)
                    return seasonProvider();
            }
            catch
            {
                return null;
            }

            return EnvironmentConditions.Instance?.CurrentSeason;
        }

        private static float GetCurrentSeasonFogDensity()
        {
            Season season = EnvironmentConditions.Instance?.CurrentSeason;
            return season != null ? season.FogDensity : 0f;
        }

        private static float EstimateLegacyDuration(float current, float target, float stepSize, float delaySeconds, float minStep)
        {
            float distance = Mathf.Abs(current - target);
            float safeStep = Mathf.Max(minStep, stepSize);
            float safeDelay = Mathf.Max(0.01f, delaySeconds);
            float steps = Mathf.Ceil(distance / safeStep);
            return Mathf.Clamp(steps * safeDelay, 0.1f, 120f);
        }
    }
}
