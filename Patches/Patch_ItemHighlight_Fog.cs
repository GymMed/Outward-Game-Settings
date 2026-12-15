using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(ItemHighlight))]
    internal static class Patch_ItemHighlight_Fog
    {
        [HarmonyPatch("OnEnable")]
        [HarmonyPostfix]
        private static void OnEnable_Postfix(ItemHighlight __instance)
        {
            if (__instance == null)
                return;
            ItemHighlightFogTuner.Register(__instance);
        }

        [HarmonyPatch("ShouldShowHighlight")]
        [HarmonyPostfix]
        private static void ShouldShowHighlight_Postfix(ItemHighlight __instance, bool __result)
        {
            if (__instance == null || !__result)
                return;
            ItemHighlightFogTuner.Register(__instance);
        }
    }
}
