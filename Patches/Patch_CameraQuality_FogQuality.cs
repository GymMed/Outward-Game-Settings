using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(CameraQuality))]
    internal static class Patch_CameraQuality_FogQuality
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(CameraQuality.RefreshQuality))]
        private static void RefreshQuality_Postfix(CameraQuality __instance)
        {
            FogQualityService.ApplyToCameraQuality(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch("Update")]
        private static void Update_Postfix(CameraQuality __instance)
        {
            FogQualityService.ApplyToCameraQuality(__instance);
        }
    }
}
