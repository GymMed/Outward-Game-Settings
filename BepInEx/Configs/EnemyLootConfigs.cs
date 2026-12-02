using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class EnemyLootConfigs
    {
        public static ConfigEntry<bool> IncludeEnemyDropTables;
        public static ConfigEntry<bool> ExcludeSilverFromDropTables;

        public static ConfigEntry<float> WeaponDropMaxValueDivisor;
        public static ConfigEntry<bool> AllowLegacyWeaponDropsBandits;
        public static ConfigEntry<bool> AllowLegacyWeaponDropsTroglodytes;
        public static ConfigEntry<bool> AllowLegacyWeaponDropsSkeletons;
        public static ConfigEntry<bool> AllowLegacyWeaponDropsGhosts;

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

            WeaponDropMaxValueDivisor = plugin.Config.Bind(
                "EnemyLoot",
                "WeaponDropMaxValueDivisor",
                3f,
                "Equipped weapons can drop only when weapon value <= party inventory total value / divisor. Set <= 0 to disable the value gate."
            );

            AllowLegacyWeaponDropsBandits = plugin.Config.Bind(
                "EnemyLoot",
                "AllowLegacyWeaponDropsBandits",
                false,
                "Allow bandit faction enemies to drop legacy weapons."
            );

            AllowLegacyWeaponDropsTroglodytes = plugin.Config.Bind(
                "EnemyLoot",
                "AllowLegacyWeaponDropsTroglodytes",
                false,
                "Allow troglodyte faction enemies to drop legacy weapons."
            );

            AllowLegacyWeaponDropsSkeletons = plugin.Config.Bind(
                "EnemyLoot",
                "AllowLegacyWeaponDropsSkeletons",
                false,
                "Allow skeleton faction enemies to drop legacy weapons."
            );

            AllowLegacyWeaponDropsGhosts = plugin.Config.Bind(
                "EnemyLoot",
                "AllowLegacyWeaponDropsGhosts",
                false,
                "Allow ghost faction enemies to drop legacy weapons."
            );
        }
    }
}
