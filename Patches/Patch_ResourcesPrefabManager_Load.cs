using HarmonyLib;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Services;
using System;

namespace OutwardGameSettings.Patches
{
    [HarmonyPatch(typeof(ResourcesPrefabManager), nameof(ResourcesPrefabManager.Load))]
    internal static class Patch_ResourcesPrefabManager_Load
    {
        static void Postfix(ResourcesPrefabManager __instance)
        {
#if DEBUG
            OutwardGameSettings.LogMessage("ResourcesPrefabManager@Load called!");
#endif
            try
            {
                EnchantmentsHelper.FixFilterRecipe();
                EnemyEquipmentManager.Instance.Init();
                if (OutwardGameSettings.Instance != null)
                {
                    OutwardGameSettings.Instance.CustomWaveCatalog = new CustomWaveCatalog();
                    OutwardGameSettings.Instance.CustomWaveCatalog.Reload();
                }
                EnemyWaveManager.Instance.Init();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"ResourcesPrefabManager@Load error: \"{ex.Message}\"");
            }
        }
    }
}
