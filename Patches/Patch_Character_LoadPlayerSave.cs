using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(Character), nameof(Character.LoadPlayerSave))]
    public class Patch_Character_LoadPlayerSave
    {
        static void Postfix(Character __instance)
        {
            try
            {
                if (__instance == null || !__instance.IsLocalPlayer)
                    return;

                string uid = __instance.UID;
                if (string.IsNullOrEmpty(uid))
                    return;

#if DEBUG
                OutwardGameSettings.LogMessage($"Patch_Character_LoadPlayerSave@Postfix uid='{uid}'");
#endif
                SeasonsManager.Instance.LoadSeasonStateForCharacter(uid);
                SeasonsManager.Instance.EnsureCustomSeasonsReady();
                EnemyWaveManager.Instance.SpawnPersistence?.LoadForCharacter(uid);
                EnemyWaveManager.Instance.SpawnPersistence?.BeginRespawnForCurrentScene(); // idempotent; covers load flows where scene hook timing differs
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_Character_LoadPlayerSave@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
