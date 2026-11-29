using HarmonyLib;
using OutwardGameSettings.Managers;
using System;
using System.Reflection;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.ApplySeasonData))]
    public class Patch_WorldSave_ApplySeasonData
    {
        private static readonly FieldInfo FirstSeasonUpdateField =
            AccessTools.Field(typeof(EnvironmentConditions), "m_firstSeasonUpdate");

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

                // Prevent vanilla first-update logic from re-rolling restored season timing.
                if (FirstSeasonUpdateField != null)
                    FirstSeasonUpdateField.SetValue(env, false);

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
