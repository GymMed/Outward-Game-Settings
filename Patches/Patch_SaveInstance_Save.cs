using HarmonyLib;
using OutwardGameSettings.Managers;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(SaveInstance), nameof(SaveInstance.Save))]
    public class Patch_SaveInstance_Save
    {
        static void Postfix(SaveInstance __instance, bool _saveChar, bool _saveWorld)
        {
            try
            {
                string uid = __instance?.SaveID;
                if (string.IsNullOrEmpty(uid))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"Patch_SaveInstance_Save@Postfix skipped: empty SaveID saveChar={_saveChar} saveWorld={_saveWorld}");
#endif
                    return;
                }

                if (!_saveChar && !_saveWorld)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"Patch_SaveInstance_Save@Postfix skipped: saveChar=false saveWorld=false uid='{uid}'");
#endif
                    return;
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"Patch_SaveInstance_Save@Postfix uid='{uid}' saveChar={_saveChar} saveWorld={_saveWorld}");
#endif
                SeasonsManager.Instance.EnsureCustomSeasonsReady();
                SeasonsManager.Instance.CaptureCurrentSeasonState();
                SeasonsManager.Instance.SaveSeasonStateForCharacter(uid);
                DataSerializer.Instance.SaveCharacterEvents(uid);
                EnemyWaveManager.Instance.SpawnPersistence?.SaveForCharacter(uid);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"Patch_SaveInstance_Save@Postfix failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
