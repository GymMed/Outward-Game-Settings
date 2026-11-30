using HarmonyLib;
using OutwardGameSettings.Managers;
using System;
using UnityEngine;
using OutwardGameSettings.Utility.Logging;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(EnvironmentConditions), "get_CurrentSeason")]
    public class Patch_EnvironmentConditions_CurrentSeason
    {
        static bool Prefix(EnvironmentConditions __instance, ref Season __result)
        {
            try
            {
                var seasons = __instance?.Seasons;
                int id = __instance != null ? __instance.m_currentSeasonID : -1;

                if (seasons == null || seasons.Count == 0)
                {
                    __result = null;
                    return false;
                }

                if (id < 0 || id >= seasons.Count)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"Tried to get season! setting {id}");
#endif
                    SeasonsManager.Instance.MarkPendingRestore(id);

                    int availableSeasonId = GetNotNullSeasonID(__instance);
                    if (availableSeasonId < 0)
                        availableSeasonId = 0;

                    __instance.m_currentSeasonID = availableSeasonId;
                    __result = seasons[Mathf.Clamp(availableSeasonId, 0, seasons.Count - 1)];
                    return false; // skip original getter completely
                }

                var season = seasons[id];
                if (season == null)
                {
                    int availableSeasonId = GetNotNullSeasonID(__instance);
                    if (availableSeasonId < 0)
                        availableSeasonId = 0;

                    __instance.m_currentSeasonID = availableSeasonId;
                    __result = seasons[Mathf.Clamp(availableSeasonId, 0, seasons.Count - 1)];
                    return false;
                }

                __result = season;
                return false; // we fully replace the getter
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_EnvironmentConditions_CurrentSeason@Prefix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return true;
            }
        }

        private static int GetNotNullSeasonID(EnvironmentConditions env)
        {
            try
            {
                if (env?.Seasons == null)
                    return -1;

                int totalSeasons = env.Seasons.Count;
                for (int currentSeason = 0; currentSeason < totalSeasons; currentSeason++)
                {
                    if (env.Seasons[currentSeason] != null)
                    {
                        return currentSeason;
                    }
                }
            }
            catch (Exception ex)
            {
                // never swallow; report
                LogService.LogException(ex, "current season probe failed");
            }

            return -1;
        }
    }
}
