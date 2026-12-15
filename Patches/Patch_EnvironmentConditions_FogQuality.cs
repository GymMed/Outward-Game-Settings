using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(EnvironmentConditions), "UpdateAtmosphere")]
    internal static class Patch_EnvironmentConditions_FogQuality
    {
        private static void Postfix(EnvironmentConditions __instance)
        {
            FogQualityService.ApplyToEnvironmentConditions(__instance);
        }
    }
}
