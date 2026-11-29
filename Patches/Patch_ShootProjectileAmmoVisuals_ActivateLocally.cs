using HarmonyLib;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(ShootProjectileAmmoVisuals), "ActivateLocally")]
    internal static class Patch_ShootProjectileAmmoVisuals_ActivateLocally
    {
        static Exception Finalizer(Exception __exception, ShootProjectileAmmoVisuals __instance)
        {
            if (__exception is NullReferenceException)
            {
#if DEBUG
                try
                {
                    string ownerUid = __instance?.OwnerCharacter?.UID;
                    string ownerName = __instance?.OwnerCharacter?.Name;
                    OutwardGameSettings.LogMessage($"Patch_ShootProjectileAmmoVisuals_ActivateLocally swallowed NRE ownerUid='{ownerUid}' ownerName='{ownerName}' instance='{__instance?.name}': {__exception.Message}");
                    OutwardGameSettings.LogMessage(__exception.ToString());
                }
                catch
                {
                    OutwardGameSettings.LogMessage($"Patch_ShootProjectileAmmoVisuals_ActivateLocally swallowed NRE: {__exception.Message}");
                }
#else
                _ = __instance;
#endif
                return null;
            }

            return __exception;
        }
    }
}
