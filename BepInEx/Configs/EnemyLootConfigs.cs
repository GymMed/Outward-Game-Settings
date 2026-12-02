using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class EnemyLootConfigs
    {
        public static ConfigEntry<bool> IncludeEnemyDropTables;
        public static ConfigEntry<bool> ExcludeSilverFromDropTables;

        public static void Init(BaseUnityPlugin plugin)
        {
            IncludeEnemyDropTables = plugin.Config.Bind(
                "EnemyLoot",
                "IncludeEnemyDropTables",
                true,
                "Include custom drop tables for spawned enemy waves."
            );

            ExcludeSilverFromDropTables = plugin.Config.Bind(
                "EnemyLoot",
                "ExcludeSilverFromDropTables",
                false,
                "Exclude silver from custom enemy wave drop tables."
            );
        }
    }
}
