using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(TOD_Sky), "LateUpdate")]
    internal static class Patch_TOD_Sky_FogQuality
    {
        private static void Postfix()
        {
            FogQualityService.ApplySkyFogAfterSkyLateUpdate();
        }
    }
}
