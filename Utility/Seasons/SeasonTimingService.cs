using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Logging;
using OutwardGameSettings.Utility.Seasons;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    /// <summary>
    /// Centralizes season timing/window decisions so load/restore patches and SeasonsManager
    /// use the same rules. Prevents the "suppressed firstSeasonUpdate + missing window" dead-end
    /// while preserving load-safety protection for unresolved custom-season restores.
    /// </summary>
    public static class SeasonTimingService
    {
        private static readonly Vector2 DefaultSeasonDuration = new Vector2(72f, 120f);
        private const float MinSeasonDurationHours = 1f;

        public static bool HasValidWindow(Vector2 nextSeasonTime)
        {
            return nextSeasonTime.y > nextSeasonTime.x;
        }

        public static bool HasValidWindow(EnvironmentConditions env)
        {
            return env != null && HasValidWindow(env.NextSeasonTime);
        }

        public static bool IsUnresolvedCustomRestore(SeasonAreaState state)
        {
            if (state == null || string.IsNullOrEmpty(state.CustomSeasonName))
                return false;

            return SeasonsManager.GetSeasonIndexByName(state.CustomSeasonName) < 0;
        }

        public static bool ShouldSuppressVanillaFirstSeasonUpdate(EnvironmentConditions env, SeasonAreaState state)
        {
            if (env == null)
                return false;

            if (IsUnresolvedCustomRestore(state))
                return true;

            return HasValidWindow(env);
        }

        public static bool CanInitializeWindow(EnvironmentConditions env)
        {
            if (env == null)
                return false;

            if (!env.SeasonsEnabled)
                return false;

            if (env.Seasons == null || env.Seasons.Count <= 1)
                return false;

            if (!PhotonNetwork.isMasterClient)
                return false;

            Season current = env.CurrentSeason;
            if (current == null)
                return false;

            // NextSeason range must be usable; vanilla StartSeasonTime reads it directly.
            if (current.NextSeason.y <= 0f && current.NextSeason.x <= 0f)
                return false;

            return true;
        }

        /// <summary>
        /// Initializes the season window when missing, using vanilla-equivalent timing.
        /// Returns true when a window was initialized by this call.
        /// </summary>
        public static bool TryInitializeWindow(EnvironmentConditions env)
        {
            try
            {
                if (env == null || HasValidWindow(env))
                    return false;

                if (!CanInitializeWindow(env))
                    return false;

                env.NextSeasonTime = BuildWindow(env);

                // Keep lerp consistent with a freshly-started window.
                env.SeasonLerp = 0f;
#if DEBUG
                OutwardGameSettings.LogMessage(
                    $"SeasonTimingService@TryInitializeWindow initialized areaId={env.SeasonAreaID} seasonIndex={env.CurrentSeasonIndex} next=({env.NextSeasonTime.x},{env.NextSeasonTime.y})");
#endif
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonTimingService@TryInitializeWindow failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        public static bool NeedsRollover(EnvironmentConditions env)
        {
            if (env == null || !env.SeasonsEnabled)
                return false;

            if (!PhotonNetwork.isMasterClient)
                return false;

            if (env.Seasons == null || env.Seasons.Count <= 1)
                return false;

            if (env.CurrentSeason == null)
                return false;

            if (!HasValidWindow(env))
                return false;

            return EnvironmentConditions.GameTimeF >= env.NextSeasonTime.y;
        }

        /// <summary>
        /// Advances to the next non-null season and creates a fresh window.
        /// Used when OGS owns timing (m_firstSeasonUpdate suppressed for managed areas).
        /// </summary>
        public static bool TryRollOver(EnvironmentConditions env)
        {
            try
            {
                if (!NeedsRollover(env))
                    return false;

                int nextIndex = GetNextSeasonIndex(env);
                if (nextIndex < 0)
                    return false;

                int previousIndex = env.CurrentSeasonIndex;
                env.CurrentSeasonIndex = nextIndex;
                env.SeasonLerp = 0f;
                env.NextSeasonTime = BuildWindow(env);

#if DEBUG
                OutwardGameSettings.LogMessage(
                    $"SeasonTimingService@TryRollOver areaId={env.SeasonAreaID} {previousIndex}->{nextIndex} next=({env.NextSeasonTime.x},{env.NextSeasonTime.y})");
#endif
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonTimingService@TryRollOver failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static Vector2 BuildWindow(EnvironmentConditions env)
        {
            Season current = env?.CurrentSeason;
            GetDurationRange(current, out float min, out float max);

            float start = EnvironmentConditions.GameTimeF;
            float duration = UnityEngine.Random.Range(min, max);
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < MinSeasonDurationHours)
                duration = Mathf.Max(MinSeasonDurationHours, min);

            return new Vector2(start, start + duration);
        }

        public static void GetDurationRange(Season season, out float min, out float max)
        {
            min = DefaultSeasonDuration.x;
            max = DefaultSeasonDuration.y;

            Vector2 source = season != null ? season.NextSeason : DefaultSeasonDuration;
            float sourceMin = source.x;
            float sourceMax = source.y;

            if (float.IsNaN(sourceMin) || float.IsInfinity(sourceMin) || sourceMin <= 0f)
                sourceMin = DefaultSeasonDuration.x;
            if (float.IsNaN(sourceMax) || float.IsInfinity(sourceMax) || sourceMax <= 0f)
                sourceMax = DefaultSeasonDuration.y;
            if (sourceMax < sourceMin)
                sourceMax = sourceMin;
            if (sourceMax < MinSeasonDurationHours)
            {
                sourceMin = DefaultSeasonDuration.x;
                sourceMax = DefaultSeasonDuration.y;
            }

#if DEBUG
            bool usedFallback = season == null || season.NextSeason.x != sourceMin || season.NextSeason.y != sourceMax;
            if (usedFallback && season != null)
            {
                OutwardGameSettings.LogMessage(
                    $"SeasonTimingService@GetDurationRange fallback season='{season.name}' source=({season.NextSeason.x},{season.NextSeason.y}) used=({sourceMin},{sourceMax})");
            }
#endif

            min = Mathf.Max(MinSeasonDurationHours, sourceMin);
            max = Mathf.Max(min, sourceMax);
        }

        private static int GetNextSeasonIndex(EnvironmentConditions env)
        {
            if (env?.Seasons == null || env.Seasons.Count == 0)
                return -1;

            int count = env.Seasons.Count;
            int start = env.CurrentSeasonIndex;
            for (int offset = 1; offset <= count; offset++)
            {
                int idx = (start + offset) % count;
                if (env.Seasons[idx] != null)
                    return idx;
            }

            return -1;
        }
    }
}
