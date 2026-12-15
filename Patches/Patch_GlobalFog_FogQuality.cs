using HarmonyLib;
using OutwardGameSettings.Utility.Graphics.Fog;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch]
    internal static class Patch_GlobalFog_FogQuality
    {
        private static MethodBase TargetMethod()
        {
            System.Type type = AccessTools.TypeByName("GlobalFog");
            if (type == null)
                return null;

            return AccessTools.Method(type, "OnRenderImage", new[] { typeof(RenderTexture), typeof(RenderTexture) });
        }

        private static void Prefix(Component __instance)
        {
            if (__instance == null)
                return;

            Camera camera = __instance.GetComponent<Camera>();
            if (camera == null)
                return;

            FogQualityService.ApplyBeforeGlobalFog(camera);
        }
    }
}
