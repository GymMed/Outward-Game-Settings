using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.ApplySeasonData))]
    public class Patch_WorldSave_ApplySeasonData
    {
        static void Prefix(WorldSave __instance)
        {
            try
            {
                EnvironmentConditions env = EnvironmentConditions.Instance;
                if (env == null)
                    return;

                SeasonsManager.Instance.LoadCurrentSeasonStateIfNeeded();
                SeasonsManager.Instance.CaptureCurrentSeasonState();
                SeasonsManager.Instance.CaptureVanillaSeasonData(__instance);

#if DEBUG
                OutwardGameSettings.LogMessage($"season Data {env.SeasonsEnabled} {env.Seasons?.Count} {env.SeasonAreaID}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_WorldSave_ApplySeasonData@Prefix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        static void Postfix(WorldSave __instance)
        {
            try
            {
                EnvironmentConditions env = EnvironmentConditions.Instance;
                if (env == null)
                    return;

                SeasonsManager.Instance.EnsureCustomSeasonsReady();
                SeasonsManager.Instance.EnsureSeasonTimingReady(env);

                SeasonsManager.Instance.CaptureCurrentSeasonState();
                SeasonsManager.Instance.SaveCurrentSeasonState();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_WorldSave_ApplySeasonData@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
