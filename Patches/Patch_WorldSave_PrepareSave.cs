using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.PrepareSave))]
    public class Patch_WorldSave_PrepareSave
    {
        static void Postfix()
        {
            try
            {
                if (!PathsManager.TryGetLocalCharacterUID(out string uid))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage("Patch_WorldSave_PrepareSave@Postfix skipped: no local character UID");
#endif
                    return;
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"Patch_WorldSave_PrepareSave@Postfix uid='{uid}'");
#endif
                SeasonsManager.Instance.EnsureCustomSeasonsReady();
                SeasonsManager.Instance.CaptureCurrentSeasonState();
                SeasonsManager.Instance.SaveSeasonStateForCharacter(uid);
                DataSerializer.Instance.SaveCharacterEvents(uid);
                EnemyWaveManager.Instance.SpawnPersistence?.SaveForCharacter(uid);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_WorldSave_PrepareSave@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
