using HarmonyLib;
using OutwardGameSettings.Managers;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.StoreSeasonData))]
    public class Patch_WorldSave_StoreSeasonData
    {
        static void Postfix(WorldSave __instance)
        {
            SeasonsManager.Instance.CaptureCurrentSeasonState();
        }
    }
}