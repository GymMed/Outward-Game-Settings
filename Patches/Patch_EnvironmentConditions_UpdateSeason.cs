using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(EnvironmentConditions), nameof(EnvironmentConditions.UpdateSeason))]
    public class Patch_EnvironmentConditions_UpdateSeason
    {
        static void Prefix(EnvironmentConditions __instance)
        {
            try
            {
                if (__instance == null)
                    return;

                SeasonsManager.Instance.EnsureCustomSeasonsReady();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_EnvironmentConditions_UpdateSeason@Prefix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        static void Postfix(EnvironmentConditions __instance)
        {
            try
            {
                if (__instance == null)
                    return;

                SeasonsManager.Instance.EnsureSeasonRollover(__instance);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_EnvironmentConditions_UpdateSeason@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
