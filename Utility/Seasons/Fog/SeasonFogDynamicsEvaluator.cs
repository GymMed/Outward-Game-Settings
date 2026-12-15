using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Fog
{
    /// <summary>
    /// Pure decision logic for fog target selection. Keeps random-walk rules out of season definitions.
    /// </summary>
    public static class SeasonFogDynamicsEvaluator
    {
        public static float PickNextTarget(float currentDensity, SeasonFogDynamicsProfile profile)
        {
            return PickNextTarget(currentDensity, profile, null);
        }

        public static float PickNextTarget(float currentDensity, SeasonFogDynamicsProfile profile, SeasonFogCycleState state)
        {
            if (profile == null)
                return Mathf.Clamp01(currentDensity);

            profile.Sanitize();
            float min = profile.MinDensity;
            float max = profile.MaxDensity;
            float range = Mathf.Max(0.0001f, max - min);
            float current = Mathf.Clamp(currentDensity, min, max);
            float normalized = Mathf.Clamp01((current - min) / range);

            if (state == null)
                return PickSimpleTarget(current, min, max, range, normalized, profile);

            EnsureState(state, profile, normalized);

            // Build up toward the current direction's extreme.
            state.StepsInDirection++;

            int required = Mathf.Max(1, state.StepsRequired);
            float progress = Mathf.Clamp01((float)state.StepsInDirection / required);
            bool pulse = Random.value < profile.PulseChance;

            float start = state.Direction > 0 ? min : max;
            float end = state.Direction > 0 ? max : min;
            float target = Mathf.Lerp(start, end, Ease(progress));

            // Keep some natural variation but preserve clear buildup.
            float jitter = range * 0.05f;
            target += Random.Range(-jitter, jitter);
            if (pulse)
                target += (end - target) * Random.Range(0.15f, 0.35f);
            target = Mathf.Clamp(target, min, max);

            // Ensure every hourly step is visible.
            float minVisible = Mathf.Max(profile.MinStep, range / required * 0.60f);
            if (Mathf.Abs(target - current) < minVisible)
                target = Mathf.Clamp(current + (state.Direction * minVisible), min, max);

            // Complete phase only by scheduled steps (same random range/chance for foggy and clear phases).
            bool reachedEnd = state.StepsInDirection >= required;
            if (reachedEnd)
            {
                target = end;
                state.Direction = state.Direction > 0 ? -1 : 1;
                state.StepsInDirection = 0;
                state.StepsRequired = Random.Range(profile.SwingMinSteps, profile.SwingMaxSteps + 1);
            }

            return StoreTarget(state, target, state.Direction);
        }

        public static float PickTransitionDurationSeconds(SeasonFogDynamicsProfile profile)
        {
            if (profile == null)
                return 20f;

            profile.Sanitize();
            return Random.Range(profile.TransitionMinSeconds, profile.TransitionMaxSeconds);
        }

        private static void EnsureState(SeasonFogCycleState state, SeasonFogDynamicsProfile profile, float normalized)
        {
            if (state.StepsRequired < 1)
                state.StepsRequired = Random.Range(profile.SwingMinSteps, profile.SwingMaxSteps + 1);

            // Config may change swing hours/interval. Keep progress but clamp to the new range.
            if (state.StepsRequired < profile.SwingMinSteps || state.StepsRequired > profile.SwingMaxSteps)
            {
                int oldRequired = Mathf.Max(1, state.StepsRequired);
                float progress = Mathf.Clamp01((float)state.StepsInDirection / oldRequired);
                state.StepsRequired = Random.Range(profile.SwingMinSteps, profile.SwingMaxSteps + 1);
                state.StepsInDirection = Mathf.Clamp(Mathf.RoundToInt(progress * state.StepsRequired), 0, Mathf.Max(0, state.StepsRequired - 1));
            }

            if (state.Direction == 0)
                state.Direction = normalized >= 0.5f ? -1 : 1;

            // If starting near an extreme, move away from that extreme.
            if (state.StepsInDirection == 0 && state.LastTarget < 0f)
            {
                if (normalized >= 0.7f)
                    state.Direction = -1;
                else if (normalized <= 0.3f)
                    state.Direction = 1;
                else
                    state.Direction = -1; // default first move: clear up so change is obvious
            }
        }

        private static float PickSimpleTarget(float current, float min, float max, float range, float normalized, SeasonFogDynamicsProfile profile)
        {
            int direction = normalized >= 0.5f ? -1 : 1;
            float target = direction < 0 ? min : max;
            if (Mathf.Abs(target - current) < 0.01f)
                target = direction < 0 ? max : min;
            return Mathf.Clamp(target, min, max);
        }

        private static float Ease(float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        private static float StoreTarget(SeasonFogCycleState state, float target, int nextDirection)
        {
            if (state != null)
            {
                state.LastTarget = target;
                state.Direction = nextDirection == 0 ? state.Direction : nextDirection;
            }

            return target;
        }
    }
}
