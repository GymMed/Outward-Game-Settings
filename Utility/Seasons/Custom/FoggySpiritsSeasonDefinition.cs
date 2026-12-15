using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Events;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Graphics.Fog;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Fog;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public sealed class FoggySpiritsSeasonDefinition : CustomSeasonDefinition
    {
        public static readonly FoggySpiritsSeasonDefinition Instance = new FoggySpiritsSeasonDefinition();
        private readonly SeasonFogCycleState _fogCycleState = new SeasonFogCycleState();
        private FoggySpiritsSeasonDefinition() { }

        public override string Id => "FoggySpirits";
        public override string Name => "GameSettings_Foggy_Spirits_Season";

        public override Vector2 GetNextSeasonDuration()
        {
            float min = SeasonsConfigs.FoggySpiritsMinDurationHours?.Value ?? 240f;
            float max = SeasonsConfigs.FoggySpiritsMaxDurationHours?.Value ?? 360f;
            return new Vector2(min, max);
        }

        protected override void ConfigureSeason(Season season)
        {
            season.SnowEnabled = true;
            season.SnowingEnabled = false;

            // Mild by default; climate swing will oscillate between mild-cold and mild-warm.
            season.MaxNightTemperature = TemperatureSteps.Fresh;
            season.MinNightTemperature = TemperatureSteps.Cold;
            season.MaxDayTemperature = TemperatureSteps.Warm;
            season.MinDayTemperature = TemperatureSteps.Neutral;

            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float midpoint = (profile.MinDensity + profile.MaxDensity) * 0.5f;
            float seed = GetSeedFogDensity(profile, midpoint);
            season.FogDensity = Mathf.Clamp(seed, profile.MinDensity, profile.MaxDensity);
            season.EventThreshold = 0.5f;
        }

        private float GetSeedFogDensity(SeasonFogDynamicsProfile profile, float midpoint)
        {
            // Preserve continuity across scene reloads (season object is recreated).
            if (_fogCycleState.DisplayedDensity >= 0f)
                return Mathf.Clamp(_fogCycleState.DisplayedDensity, profile.MinDensity, profile.MaxDensity);
            if (_fogCycleState.SimulatedDensity >= 0f)
                return Mathf.Clamp(_fogCycleState.SimulatedDensity, profile.MinDensity, profile.MaxDensity);
            if (_fogCycleState.LastTarget >= 0f)
                return Mathf.Clamp(_fogCycleState.LastTarget, profile.MinDensity, profile.MaxDensity);
            return midpoint;
        }

        public override void OnHour(Season season)
        {
            // Primary trigger: TOD hour event (matches vanilla custom-season hook style).
            // The watchdog coroutine also processes ticks for sleep/time jumps and sub-hour safety.
            SeasonsManager.Instance?.ProcessFoggySpiritsFogTick("hour");
        }

        /// <summary>
        /// Evaluates the next random-walk target from a simulated density. Pure: does not mutate Season.FogDensity.
        /// </summary>
        public float EvaluateNextTarget(float simulatedDensity)
        {
            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float current = Mathf.Clamp(simulatedDensity, profile.MinDensity, profile.MaxDensity);
            float next = SeasonFogDynamicsEvaluator.PickNextTarget(current, profile, _fogCycleState);
            _fogCycleState.SimulatedDensity = next;
            _fogCycleState.LastTarget = next;
            return next;
        }

        // Compatibility wrapper (old name). Does NOT mutate season fog density.
        public float AdvanceFogTarget(Season season)
        {
            float baseValue = GetCurrentSimulationBase(season);
            return EvaluateNextTarget(baseValue);
        }

        public void ApplyNextFogTarget(Season season, string reason = "scheduled")
        {
            if (season == null)
                return;

            FogAreaColorResolver.EnsurePaletteInitialized(_fogCycleState);
            FogAreaColorResolver.PickNextPalette(_fogCycleState);

            float baseValue = GetCurrentSimulationBase(season);
            float nextFog = EvaluateNextTarget(baseValue);
            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float duration = SeasonFogDynamicsEvaluator.PickTransitionDurationSeconds(profile);
            StartTransition(season, nextFog, duration, reason);
        }

        public void ApplyFogTarget(Season season, float targetFog, string reason = "scheduled", float? durationSeconds = null)
        {
            if (season == null)
                return;

            FogAreaColorResolver.EnsurePaletteInitialized(_fogCycleState);
            FogAreaColorResolver.PickNextPalette(_fogCycleState);

            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float target = Mathf.Clamp(targetFog, profile.MinDensity, profile.MaxDensity);
            _fogCycleState.LastTarget = target;
            _fogCycleState.ActiveTarget = target;
            if (_fogCycleState.SimulatedDensity < 0f)
                _fogCycleState.SimulatedDensity = target;

            float duration = durationSeconds.HasValue ? Mathf.Max(0.1f, durationSeconds.Value) : SeasonFogDynamicsEvaluator.PickTransitionDurationSeconds(profile);
            StartTransition(season, target, duration, reason);
        }

        /// <summary>
        /// Reapplies current target/displayed fog without advancing the random-walk cycle.
        /// Used by config reapply to avoid consuming a step.
        /// </summary>
        public void ReapplyFogTarget(Season season, string reason = "config")
        {
            if (season == null)
                return;

            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float target = _fogCycleState.LastTarget >= 0f ? _fogCycleState.LastTarget : GetCurrentSimulationBase(season);
            target = Mathf.Clamp(target, profile.MinDensity, profile.MaxDensity);
            _fogCycleState.LastTarget = target;
            _fogCycleState.ActiveTarget = target;

            float duration = SeasonFogDynamicsEvaluator.PickTransitionDurationSeconds(profile);
            StartTransition(season, target, duration, reason, forceRestart: false);
        }

        public void ResumeFogTarget(Season season, string reason = "resume")
        {
            EnsureFogContinuity(season, reason);
        }

        /// <summary>
        /// Ensures the season object's fog density matches the runtime state and resumes any interrupted transition.
        /// Safe to call on scene load / gameplay resumed.
        /// </summary>
        public void EnsureFogContinuity(Season season, string reason = "resume")
        {
            if (season == null)
                return;

            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float displayed = GetDisplayedFogDensity(season, profile);

            // Never allow a freshly created season shell (midpoint) to blink through.
            displayed = Mathf.Clamp(displayed, profile.MinDensity, profile.MaxDensity);
            season.FogDensity = displayed;
            _fogCycleState.DisplayedDensity = displayed;
            if (_fogCycleState.SimulatedDensity < 0f)
                _fogCycleState.SimulatedDensity = displayed;

            SeasonWeatherTransitionService.FogTransitionSnapshot snap = SeasonWeatherTransitionService.GetFogTransitionSnapshot();
            float target = _fogCycleState.LastTarget >= 0f ? _fogCycleState.LastTarget : displayed;
            if (snap != null && snap.TargetValue >= 0f)
                target = snap.TargetValue;
            target = Mathf.Clamp(target, profile.MinDensity, profile.MaxDensity);
            _fogCycleState.LastTarget = target;

            // If we already have an active transition for the same target, do not restart it.
            if (snap != null && snap.IsActive && Mathf.Abs(snap.TargetValue - target) <= 0.001f)
                return;

            if (Mathf.Abs(displayed - target) <= 0.001f)
            {
                season.FogDensity = target;
                _fogCycleState.DisplayedDensity = target;
                _fogCycleState.HasActiveTransition = false;
                _fogCycleState.ActiveTarget = target;
                return;
            }

            // Resume interrupted transition if present, otherwise start a smooth transition from current displayed.
            if (snap != null && (snap.WasInterrupted || snap.IsActive) && snap.RemainingSeconds > 0.05f)
            {
                SeasonWeatherTransitionService.ResumeFogTransition(
                    EnemyWaveManager.Instance,
                    () => ResolveFoggySpiritsSeason(),
                    target,
                    new SeasonWeatherTransitionService.FogTransitionSettings { DurationSeconds = snap.RemainingSeconds, UseSmoothStep = true },
                    OnFogApplied,
                    OnFogCompleted);
#if DEBUG
                OutwardGameSettings.LogMessage($"FoggySpirits@EnsureFogContinuity ({reason}) resumed from {displayed:0.000} to {target:0.000}, remaining={snap.RemainingSeconds:0.1f}s");
#endif
                _fogCycleState.HasActiveTransition = true;
                _fogCycleState.ActiveTarget = target;
                return;
            }

            float duration = 45f;
            // If no explicit transition was active but target differs (e.g. first load), use normal transition duration.
            if (snap == null || (!snap.WasInterrupted && !snap.IsActive))
                duration = SeasonFogDynamicsEvaluator.PickTransitionDurationSeconds(profile);

            StartTransition(season, target, duration, reason, forceRestart: false);
#if DEBUG
            OutwardGameSettings.LogMessage($"FoggySpirits@EnsureFogContinuity ({reason}) from {displayed:0.000} to {target:0.000} over {duration:0.1f}s");
#endif
        }

        private void StartTransition(Season season, float target, float durationSeconds, string reason, bool forceRestart = true)
        {
            if (season == null)
                return;

            SeasonFogDynamicsProfile profile = CreateFogProfile();
            float clampedTarget = Mathf.Clamp(target, profile.MinDensity, profile.MaxDensity);
            float fromFog = _fogCycleState.DisplayedDensity >= 0f ? _fogCycleState.DisplayedDensity : Mathf.Clamp(season.FogDensity, profile.MinDensity, profile.MaxDensity);
            _fogCycleState.LastTarget = clampedTarget;
            _fogCycleState.ActiveTarget = clampedTarget;
            _fogCycleState.TransitionDurationSeconds = Mathf.Max(0.1f, durationSeconds);
            _fogCycleState.TransitionElapsedSeconds = 0f;
            _fogCycleState.HasActiveTransition = true;

            // Ensure displayed baseline is known before starting.
            if (_fogCycleState.DisplayedDensity < 0f)
                _fogCycleState.DisplayedDensity = Mathf.Clamp(season.FogDensity, profile.MinDensity, profile.MaxDensity);

#if DEBUG
            OutwardGameSettings.LogMessage($"FoggySpirits@StartTransition ({reason}) fog {_fogCycleState.DisplayedDensity:0.000} -> {clampedTarget:0.000} over {_fogCycleState.TransitionDurationSeconds:0.1f}s (dir={_fogCycleState.Direction}, step={_fogCycleState.StepsInDirection}/{_fogCycleState.StepsRequired})");
#endif

            if (forceRestart)
                SeasonWeatherTransitionService.StopFogTransition(clearState: false);

            int direction = clampedTarget >= fromFog ? 1 : -1;
            EventBusPublisher.SendFoggySpiritsFogTransitionBegin(fromFog, clampedTarget, _fogCycleState.TransitionDurationSeconds, reason, direction, _fogCycleState.StepsInDirection);

            SeasonWeatherTransitionService.StartFogTransition(
                EnemyWaveManager.Instance,
                () => ResolveFoggySpiritsSeason(),
                clampedTarget,
                new SeasonWeatherTransitionService.FogTransitionSettings
                {
                    DurationSeconds = _fogCycleState.TransitionDurationSeconds,
                    UseSmoothStep = true
                },
                OnFogApplied,
                OnFogCompleted);
        }

        private void OnFogApplied(float value)
        {
            _fogCycleState.DisplayedDensity = value;
            SeasonWeatherTransitionService.FogTransitionSnapshot snap = SeasonWeatherTransitionService.GetFogTransitionSnapshot();
            if (snap != null)
            {
                _fogCycleState.TransitionElapsedSeconds = snap.ElapsedSeconds;
                _fogCycleState.TransitionDurationSeconds = snap.DurationSeconds;
                _fogCycleState.HasActiveTransition = snap.IsActive;
                _fogCycleState.ActiveTarget = snap.TargetValue;
            }
        }

        private void OnFogCompleted(SeasonWeatherTransitionService.FogTransitionSnapshot snapshot)
        {
            if (snapshot != null && snapshot.LastAppliedValue >= 0f)
                _fogCycleState.DisplayedDensity = snapshot.LastAppliedValue;
            _fogCycleState.HasActiveTransition = false;
            if (snapshot != null)
            {
                _fogCycleState.ActiveTarget = snapshot.TargetValue;
                _fogCycleState.LastTarget = snapshot.TargetValue;
                _fogCycleState.SimulatedDensity = snapshot.TargetValue;

                int direction = snapshot.TargetValue >= snapshot.StartValue ? 1 : -1;
                EventBusPublisher.SendFoggySpiritsFogTransitionEnd(snapshot.StartValue, snapshot.TargetValue, snapshot.DurationSeconds, "completed", direction, snapshot.WasInterrupted);
            }
        }

        private float GetCurrentSimulationBase(Season season)
        {
            SeasonFogDynamicsProfile profile = CreateFogProfile();
            if (_fogCycleState.SimulatedDensity >= 0f)
                return Mathf.Clamp(_fogCycleState.SimulatedDensity, profile.MinDensity, profile.MaxDensity);
            if (_fogCycleState.DisplayedDensity >= 0f)
                return Mathf.Clamp(_fogCycleState.DisplayedDensity, profile.MinDensity, profile.MaxDensity);

            float fromSeason = season != null ? season.FogDensity : (profile.MinDensity + profile.MaxDensity) * 0.5f;
            return Mathf.Clamp(fromSeason, profile.MinDensity, profile.MaxDensity);
        }

        private float GetDisplayedFogDensity(Season season, SeasonFogDynamicsProfile profile)
        {
            float serviceValue = SeasonWeatherTransitionService.GetLastAppliedFogDensity(-1f);
            if (serviceValue >= 0f)
                return Mathf.Clamp(serviceValue, profile.MinDensity, profile.MaxDensity);
            if (_fogCycleState.DisplayedDensity >= 0f)
                return Mathf.Clamp(_fogCycleState.DisplayedDensity, profile.MinDensity, profile.MaxDensity);
            if (season != null)
                return Mathf.Clamp(season.FogDensity, profile.MinDensity, profile.MaxDensity);
            return (profile.MinDensity + profile.MaxDensity) * 0.5f;
        }

        private static Season ResolveFoggySpiritsSeason()
        {
            SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
            if (identity != null && identity.IsCustomSeasonNamed(NameStatic))
                return identity.EffectiveSeason ?? EnvironmentConditions.Instance?.CurrentSeason;
            return null;
        }

        private const string NameStatic = "GameSettings_Foggy_Spirits_Season";

        public SeasonFogCycleState GetFogCycleState() => _fogCycleState;

        public void ResetFogCycle()
        {
            _fogCycleState.Reset(1, 3);
        }

        public static SeasonFogDynamicsProfile CreateFogProfile()
        {
            int intervalMinutes = Mathf.Clamp(SeasonsConfigs.FoggySpiritsFogUpdateIntervalGameMinutes?.Value ?? 60, 1, 240);
            int swingMinHours = Mathf.Max(1, SeasonsConfigs.FoggySpiritsFogSwingMinHours?.Value ?? 2);
            int swingMaxHours = Mathf.Max(swingMinHours, SeasonsConfigs.FoggySpiritsFogSwingMaxHours?.Value ?? 3);

            // Convert real game hours to update steps so "swing hours" means actual game hours.
            int minSteps = Mathf.Clamp(Mathf.RoundToInt((swingMinHours * 60f) / intervalMinutes), 1, 240);
            int maxSteps = Mathf.Clamp(Mathf.RoundToInt((swingMaxHours * 60f) / intervalMinutes), minSteps, 240);

            SeasonFogDynamicsProfile profile = new SeasonFogDynamicsProfile
            {
                MinDensity = SeasonsConfigs.FoggySpiritsFogMinDensity?.Value ?? 0.005f,
                MaxDensity = SeasonsConfigs.FoggySpiritsFogMaxDensity?.Value ?? 0.28f,
                MinStep = SeasonsConfigs.FoggySpiritsFogChangeMin?.Value ?? 0.08f,
                MaxStep = SeasonsConfigs.FoggySpiritsFogChangeMax?.Value ?? 0.20f,
                TransitionMinSeconds = Mathf.Max(1f, SeasonsConfigs.FoggySpiritsFogTransitionMinSeconds?.Value ?? 45f),
                TransitionMaxSeconds = Mathf.Max(1f, SeasonsConfigs.FoggySpiritsFogTransitionMaxSeconds?.Value ?? 90f),
                PulseChance = Mathf.Clamp01(SeasonsConfigs.FoggySpiritsFogPulseChance?.Value ?? 0.03f),
                SwingMinSteps = minSteps,
                SwingMaxSteps = maxSteps
            };

            if (profile.MaxDensity < profile.MinDensity)
                profile.MaxDensity = profile.MinDensity;
            if (profile.MaxStep < profile.MinStep)
                profile.MaxStep = profile.MinStep;
            if (profile.TransitionMaxSeconds < profile.TransitionMinSeconds)
                profile.TransitionMaxSeconds = profile.TransitionMinSeconds;

            profile.Sanitize();
            return profile;
        }

        // --- Climate swing (snowy <-> summer-like) ---
        private int _climateDirection = 1; // 1 => toward snowy, -1 => toward summer
        private int _climateStepsInDirection;
        private int _climateStepsRequired = 6;
        private float _climateTargetSnow = -1f;
        private bool _climateInitialized;

        public void EnsureClimateContinuity(Season season, string reason)
        {
            if (season == null)
                return;
            if (SeasonsConfigs.FoggySpiritsClimateSwingEnabled == null || !SeasonsConfigs.FoggySpiritsClimateSwingEnabled.Value)
                return;

            if (!_climateInitialized)
            {
                float currentSnow = GetCurrentSnowQuantity();
                float summer = Mathf.Clamp01(SeasonsConfigs.FoggySpiritsSummerSnowQuantity?.Value ?? 0f);
                float snowy = Mathf.Clamp01(SeasonsConfigs.FoggySpiritsSnowySnowQuantity?.Value ?? 0.8f);
                _climateDirection = currentSnow >= Mathf.Lerp(summer, snowy, 0.5f) ? -1 : 1;
                _climateTargetSnow = _climateDirection > 0 ? snowy : summer;
                _climateStepsInDirection = 0;
                _climateStepsRequired = PickClimateSwingSteps();
                _climateInitialized = true;
                ApplyClimateTarget(season, _climateTargetSnow, 20f, reason + ":init");
                return;
            }

            // Resume/apply current target without advancing.
            ApplyClimateTarget(season, _climateTargetSnow, 20f, reason + ":resume", forceRestart: false);
        }

        public void TickClimateSwing(Season season, int steps = 1, string reason = "tick")
        {
            if (season == null)
                return;
            if (SeasonsConfigs.FoggySpiritsClimateSwingEnabled == null || !SeasonsConfigs.FoggySpiritsClimateSwingEnabled.Value)
                return;

            if (!_climateInitialized)
            {
                EnsureClimateContinuity(season, reason);
            }

            for (int i = 0; i < Mathf.Max(1, steps); i++)
            {
                _climateStepsInDirection++;
                if (_climateStepsInDirection >= _climateStepsRequired)
                {
                    _climateDirection *= -1;
                    _climateStepsInDirection = 0;
                    _climateStepsRequired = PickClimateSwingSteps();
                }
            }

            float summer = Mathf.Clamp01(SeasonsConfigs.FoggySpiritsSummerSnowQuantity?.Value ?? 0f);
            float snowy = Mathf.Clamp01(SeasonsConfigs.FoggySpiritsSnowySnowQuantity?.Value ?? 0.8f);
            _climateTargetSnow = _climateDirection > 0 ? snowy : summer;
            ApplyClimateTarget(season, _climateTargetSnow, 45f, reason);
        }

        private void ApplyClimateTarget(Season season, float targetSnow, float durationSeconds, string reason, bool forceRestart = true)
        {
            targetSnow = Mathf.Clamp01(targetSnow);
            bool snowyPhase = targetSnow >= 0.25f;
            season.SnowEnabled = true;
            season.SnowingEnabled = snowyPhase;

            // Mild temperatures only (no VeryCold/Hottest extremes).
            if (snowyPhase)
            {
                season.MinNightTemperature = TemperatureSteps.Cold;
                season.MaxNightTemperature = TemperatureSteps.Fresh;
                season.MinDayTemperature = TemperatureSteps.Fresh;
                season.MaxDayTemperature = TemperatureSteps.Neutral;
            }
            else
            {
                season.MinNightTemperature = TemperatureSteps.Fresh;
                season.MaxNightTemperature = TemperatureSteps.Neutral;
                season.MinDayTemperature = TemperatureSteps.Neutral;
                season.MaxDayTemperature = TemperatureSteps.Warm;
            }

            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env != null)
            {
                if (forceRestart)
                    SeasonWeatherTransitionService.StartSnowTransition(EnemyWaveManager.Instance, targetSnow, new SeasonWeatherTransitionService.SnowTransitionSettings { DurationSeconds = Mathf.Max(1f, durationSeconds), UseSmoothStep = true });
                else
                    SeasonWeatherTransitionService.StartSnowTransition(EnemyWaveManager.Instance, targetSnow, new SeasonWeatherTransitionService.SnowTransitionSettings { DurationSeconds = Mathf.Max(1f, durationSeconds), UseSmoothStep = true });

                // SnowingQuantity is visual intensity; keep moderate in snowy phase, zero in summer-like.
                env.SnowingQuantity = snowyPhase ? Mathf.Clamp01(targetSnow * 0.35f) : 0f;
            }

#if DEBUG
            OutwardGameSettings.LogMessage($"FoggySpirits@Climate ({reason}) targetSnow={targetSnow:0.00} snowyPhase={snowyPhase} dir={_climateDirection} step={_climateStepsInDirection}/{_climateStepsRequired}");
#endif
        }

        private int PickClimateSwingSteps()
        {
            int intervalMinutes = Mathf.Clamp(SeasonsConfigs.FoggySpiritsFogUpdateIntervalGameMinutes?.Value ?? 60, 1, 240);
            int minHours = Mathf.Max(1, SeasonsConfigs.FoggySpiritsClimateSwingMinHours?.Value ?? 6);
            int maxHours = Mathf.Max(minHours, SeasonsConfigs.FoggySpiritsClimateSwingMaxHours?.Value ?? 10);
            int minSteps = Mathf.Clamp(Mathf.RoundToInt((minHours * 60f) / intervalMinutes), 1, 999);
            int maxSteps = Mathf.Clamp(Mathf.RoundToInt((maxHours * 60f) / intervalMinutes), minSteps, 999);
            return UnityEngine.Random.Range(minSteps, maxSteps + 1);
        }

        private static float GetCurrentSnowQuantity()
        {
            try
            {
                return EnvironmentConditions.Instance != null ? Mathf.Clamp01(EnvironmentConditions.Instance.SnowQuantity) : 0f;
            }
            catch { return 0f; }
        }
    }
}
