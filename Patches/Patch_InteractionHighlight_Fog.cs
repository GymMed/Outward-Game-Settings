using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(InteractionHighlight), "Update")]
    internal static class Patch_InteractionHighlight_Fog
    {
        [HarmonyPostfix]
        private static void Postfix(InteractionHighlight __instance)
        {
            if (__instance == null)
                return;
            ItemHighlightFogTuner.ReapplyIfRegistered(__instance);
        }
    }
}
