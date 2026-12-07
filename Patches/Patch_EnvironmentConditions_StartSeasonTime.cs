using HarmonyLib;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(EnvironmentConditions), nameof(EnvironmentConditions.StartSeasonTime))]
    public class Patch_EnvironmentConditions_StartSeasonTime
    {
        static bool Prefix(EnvironmentConditions __instance)
        {
            try
            {
                SeasonsManager.Instance.HasAddedSeasonEffects = false;
                SeasonsManager.Instance.LoadCurrentSeasonStateIfNeeded();

                if (SeasonsManager.Instance.HasPendingSeasonRestore)
                {
                    SeasonsManager.Instance.EnsureCustomSeasonsReady();
                    if (SeasonsManager.Instance.TryApplyPendingRestore())
                        return false;
                }

                // Self-heal broken/missing windows (e.g. 0,0 from interrupted load/restore).
                // Do not skip when a valid window exists: vanilla StartSeasonTime is used for
                // normal season rollover and must be allowed to set a fresh window.
                if (__instance != null && !SeasonTimingService.HasValidWindow(__instance)
                    && SeasonsManager.Instance.IsCurrentAreaManaged(__instance))
                {
                    SeasonsManager.Instance.EnsureCustomSeasonsReady();
                    SeasonsManager.Instance.EnsureSeasonTimingReady(__instance);
                    if (SeasonTimingService.HasValidWindow(__instance))
                        return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_EnvironmentConditions_StartSeasonTime@Prefix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return true;
            }
        }

        static void Postfix(EnvironmentConditions __instance)
        {
            try
            {
                SeasonsManager.Instance.EnsureCustomSeasonsReady();
                SeasonsManager.Instance.CaptureCurrentSeasonState();
                SeasonsManager.Instance.SaveCurrentSeasonState();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_EnvironmentConditions_StartSeasonTime@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
