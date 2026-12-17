using OutwardGameSettings.BepInEx.Configs;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Smooths visual fog/blur transitions across season changes (game-time based).
    /// </summary>
    public static class SeasonVisualTransitionService
    {
        private static readonly SeasonVisualTransitionState _state = new SeasonVisualTransitionState();
        private static string _lastSeasonKey;
        private static bool _hasLastApplied;
        private static float _lastBlur;
        private static float _lastSkyFog;
        private static float _lastSkybox;
        private static float _lastDensity;
        private static float _lastStart;
        private static float _lastEnd;

        public static void UpdateAndBlend(FogApplyContext context)
        {
            if (context == null)
                return;

            string key = GetSeasonKey(context);
            if (_lastSeasonKey == null)
            {
                _lastSeasonKey = key;
                if (context.HasResolvedVisualState)
                    RecordApplied(context);
                return;
            }

            if (!string.Equals(_lastSeasonKey, key, System.StringComparison.Ordinal))
            {
                Begin(context, _lastSeasonKey, key);
                _lastSeasonKey = key;
            }

            if (context.HasResolvedVisualState || _state.IsActive)
            {
                ApplyBlend(context);
                RecordApplied(context);
            }
        }

        public static float GetProgress01()
        {
            if (!_state.IsActive)
                return 1f;

            double duration = _state.DurationGameHours;
            if (duration <= 0.0001d)
            {
                _state.IsActive = false;
                return 1f;
            }

            double now = GetGameTimeHours();
            double t = (now - _state.StartGameTimeHours) / duration;
            if (t >= 1d)
            {
                _state.IsActive = false;
                return 1f;
            }
            if (t <= 0d)
                return 0f;
            return (float)t;
        }

        private static void Begin(FogApplyContext context, string fromKey, string toKey)
        {
            float minutes = FogQualityConfigs.SeasonVisualTransitionGameMinutes?.Value ?? 25f;
            if (minutes < 0f) minutes = 0f;

            _state.FromSeasonKey = fromKey;
            _state.ToSeasonKey = toKey;
            _state.StartGameTimeHours = GetGameTimeHours();
            _state.DurationGameHours = minutes / 60d;
            _state.IsActive = _state.DurationGameHours > 0.0001d;

            // Capture previous applied visuals as "from".
            _state.FromBlurIntensity = _hasLastApplied ? _lastBlur : context.BlurIntensity;
            _state.FromSkyFogginess = _hasLastApplied ? _lastSkyFog : context.SkyFogginess;
            _state.FromSkyboxFog = _hasLastApplied ? _lastSkybox : context.SkyboxFog;
            _state.FromDistanceFogDensity = _hasLastApplied ? _lastDensity : context.DistanceFogDensity;
            _state.FromDistanceFogStart = _hasLastApplied ? _lastStart : context.DistanceFogStart;
            _state.FromDistanceFogEnd = _hasLastApplied ? _lastEnd : context.DistanceFogEnd;

#if DEBUG
            OutwardGameSettings.LogMessage($"[FogQuality][SeasonTransition] begin from='{fromKey}' to='{toKey}' minutes={minutes:0.0} fromBlur={_state.FromBlurIntensity:0.00} fromSkyFog={_state.FromSkyFogginess:0.00} fromDensity={_state.FromDistanceFogDensity:0.0000} toBlur={context.BlurIntensity:0.00} toSkyFog={context.SkyFogginess:0.00} toDensity={context.DistanceFogDensity:0.0000}");
#endif
        }

        private static void ApplyBlend(FogApplyContext context)
        {
            if (context == null || !_state.IsActive)
                return;

            float p = Mathf.SmoothStep(0f, 1f, GetProgress01());
            context.BlurIntensity = Mathf.Lerp(_state.FromBlurIntensity, context.BlurIntensity, p);
            context.SkyFogginess = Mathf.Lerp(_state.FromSkyFogginess, context.SkyFogginess, p);
            context.SkyboxFog = Mathf.Lerp(_state.FromSkyboxFog, context.SkyboxFog, p);
            context.DistanceFogDensity = Mathf.Lerp(_state.FromDistanceFogDensity, context.DistanceFogDensity, p);
            context.DistanceFogStart = Mathf.Lerp(_state.FromDistanceFogStart, context.DistanceFogStart, p);
            context.DistanceFogEnd = Mathf.Lerp(_state.FromDistanceFogEnd, context.DistanceFogEnd, p);
        }

        private static void RecordApplied(FogApplyContext context)
        {
            if (context == null)
                return;
            _lastBlur = context.BlurIntensity;
            _lastSkyFog = context.SkyFogginess;
            _lastSkybox = context.SkyboxFog;
            _lastDensity = context.DistanceFogDensity;
            _lastStart = context.DistanceFogStart;
            _lastEnd = context.DistanceFogEnd;
            _hasLastApplied = true;
        }

        private static string GetSeasonKey(FogApplyContext context)
        {
            if (context == null)
                return "none";
            if (context.Identity != null && !string.IsNullOrEmpty(context.Identity.EffectiveCustomSeasonName))
                return "custom:" + context.Identity.EffectiveCustomSeasonName;
            if (context.EffectiveSeason != null)
                return "season:" + context.EffectiveSeason.name;
            return "none";
        }

        private static double GetGameTimeHours()
        {
            try
            {
                return EnvironmentConditions.GameTimeF;
            }
            catch
            {
                return Time.realtimeSinceStartup / 60d;
            }
        }
    }
}
