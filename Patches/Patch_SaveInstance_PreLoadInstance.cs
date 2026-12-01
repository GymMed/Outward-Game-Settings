using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(SaveInstance), nameof(SaveInstance.PreLoadInstance))]
    public class Patch_SaveInstance_PreLoadInstance
    {
        static void Postfix(SaveInstance __instance)
        {
            try
            {
                string uid = __instance?.SaveID;
                if (string.IsNullOrEmpty(uid))
                    uid = __instance?.CharSave?.PSave?.UID;

                if (string.IsNullOrEmpty(uid))
                    return;

#if DEBUG
                OutwardGameSettings.LogMessage($"Patch_SaveInstance_PreLoadInstance@Postfix uid='{uid}'");
#endif
                EnemyWaveManager.Instance?.SpawnPersistence?.InvalidateDiskCache(uid);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_SaveInstance_PreLoadInstance@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
