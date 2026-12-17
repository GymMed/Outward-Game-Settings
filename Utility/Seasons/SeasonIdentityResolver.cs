using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Utility.Seasons
{
    /// <summary>
    /// Resolves the effective custom-season identity for the current runtime state.
    /// Handles the fallback window where EnvironmentConditions.CurrentSeason returns a vanilla season
    /// because the real custom season index is temporarily out of range/pending restore.
    /// </summary>
    public static class SeasonIdentityResolver
    {
        public static SeasonIdentityContext Resolve(EnvironmentConditions env = null)
        {
            if (env == null)
                env = EnvironmentConditions.Instance;

            Season reported = env != null ? env.CurrentSeason : null;
            string reportedName = SeasonsManager.GetCustomSeasonName(reported);

            if (!string.IsNullOrEmpty(reportedName))
            {
                return new SeasonIdentityContext
                {
                    ReportedSeason = reported,
                    EffectiveSeason = reported,
                    EffectiveCustomSeasonName = reportedName,
                    EffectiveSeasonIndex = env != null ? env.CurrentSeasonIndex : -1,
                    IsCustomSeason = true,
                    IsPendingRestoreFallback = false
                };
            }

            // Prefer current index when it already resolves to a custom season (prevents stale pending-restore blur/fog lock).
            if (env != null)
            {
                string byIndex = ResolveCustomNameByIndex(env.CurrentSeasonIndex);
                if (!string.IsNullOrEmpty(byIndex))
                {
                    return new SeasonIdentityContext
                    {
                        ReportedSeason = reported,
                        EffectiveSeason = GetSeasonByIndex(env, env.CurrentSeasonIndex) ?? reported,
                        EffectiveCustomSeasonName = byIndex,
                        EffectiveSeasonIndex = env.CurrentSeasonIndex,
                        IsCustomSeason = true,
                        IsPendingRestoreFallback = reportedName == null
                    };
                }
            }

            SeasonsManager sm = SeasonsManager.Instance;
            if (sm != null && (!sm.HasAddedTempSeasonIndex || sm.HasPendingSeasonRestore))
            {
                string pendingName = ResolveCustomNameByIndex(sm.TempSeasonIndex);
                if (!string.IsNullOrEmpty(pendingName))
                {
                    return new SeasonIdentityContext
                    {
                        ReportedSeason = reported,
                        EffectiveSeason = GetSeasonByIndex(env, sm.TempSeasonIndex) ?? reported,
                        EffectiveCustomSeasonName = pendingName,
                        EffectiveSeasonIndex = sm.TempSeasonIndex,
                        IsCustomSeason = true,
                        IsPendingRestoreFallback = true
                    };
                }
            }

            return new SeasonIdentityContext
            {
                ReportedSeason = reported,
                EffectiveSeason = reported,
                EffectiveCustomSeasonName = null,
                EffectiveSeasonIndex = env != null ? env.CurrentSeasonIndex : -1,
                IsCustomSeason = false,
                IsPendingRestoreFallback = false
            };
        }

        public static string ResolveCustomNameByIndex(int seasonIndex)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env?.Seasons == null || seasonIndex < 0 || seasonIndex >= env.Seasons.Count)
                return null;

            return SeasonsManager.GetCustomSeasonName(env.Seasons[seasonIndex]);
        }

        public static Season GetSeasonByIndex(EnvironmentConditions env, int seasonIndex)
        {
            if (env?.Seasons == null || seasonIndex < 0 || seasonIndex >= env.Seasons.Count)
                return null;
            return env.Seasons[seasonIndex];
        }
    }
}
