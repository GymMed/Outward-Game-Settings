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

                    int availableSeasonId = GetNextNonNullSeasonID(__instance, Mathf.Max(0, id));
                    if (availableSeasonId < 0)
                        availableSeasonId = 0;

                    __instance.m_currentSeasonID = availableSeasonId;
                    __result = seasons[Mathf.Clamp(availableSeasonId, 0, seasons.Count - 1)];
                    return false; // skip original getter completely
                }

                var season = seasons[id];
                if (season == null)
                {
                    int availableSeasonId = GetNextNonNullSeasonID(__instance, id);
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

        private static int GetNextNonNullSeasonID(EnvironmentConditions env, int startIndex)
        {
            try
            {
                if (env?.Seasons == null || env.Seasons.Count == 0)
                    return -1;

                int totalSeasons = env.Seasons.Count;
                int start = Mathf.Clamp(startIndex, 0, totalSeasons - 1);
                for (int offset = 0; offset < totalSeasons; offset++)
                {
                    int index = (start + offset) % totalSeasons;
                    if (env.Seasons[index] != null)
                        return index;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "Patch_EnvironmentConditions_CurrentSeason@GetNextNonNullSeasonID");
            }

            return -1;
        }
    }
}
