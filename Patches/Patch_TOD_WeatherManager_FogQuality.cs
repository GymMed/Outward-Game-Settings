using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(TOD_WeatherManager), "Update")]
    internal static class Patch_TOD_WeatherManager_FogQuality
    {
        private static void Postfix()
        {
            // TOD_WeatherManager.Update lerps Atmosphere.Fogginess every frame.
            // Re-apply our sky fog target after it so custom-season sky mist is not overwritten.
            FogQualityService.ApplySkyFogAfterWeatherManager();
        }
    }
}
