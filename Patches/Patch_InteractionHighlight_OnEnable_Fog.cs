using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(InteractionHighlight), "OnEnable")]
    internal static class Patch_InteractionHighlight_OnEnable_Fog
    {
        [HarmonyPostfix]
        private static void Postfix(InteractionHighlight __instance)
        {
            if (__instance == null)
                return;
            ItemHighlightFogTuner.Register(__instance);
        }
    }
}
