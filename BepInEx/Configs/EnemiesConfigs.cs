using BepInEx;
using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class EnemiesConfigs
    {
        public static ConfigEntry<bool> ScaleScenarioEnemiesPower;
        public static ConfigEntry<bool> AllowEnemyScenariosInTowns;

        public static ConfigEntry<bool> HasScalingEnemies;
        public static ConfigEntry<float> MinimumScaleEnemy;
        public static ConfigEntry<float> MaximumScaleEnemy;

        public static void Init(BaseUnityPlugin plugin)
        {
            ScaleScenarioEnemiesPower = plugin.Config.Bind(
                "Enemies",
                "ScaleScenarioEnemiesPower",
                true,
                "Adjust scenario enemy gear to match your party wealth (gear/power scaling, not enemy size)."
            );

            AllowEnemyScenariosInTowns = plugin.Config.Bind(
                "Enemies",
                "AllowEnemyScenariosInTowns",
                true,
                "Allow enemy scenario spawns (ambushes) in towns and cities?"
            );

            HasScalingEnemies = plugin.Config.Bind(
                "Enemies",
                "HasScalingEnemies",
                true,
                "Enable random size scaling for spawned enemies (changes enemy size only, not gear or stats)."
            );

            MinimumScaleEnemy = plugin.Config.Bind(
                "Enemies",
                "MinimumScaleEnemy",
                0.6f,
                "Minimum enemy size multiplier when HasScalingEnemies is enabled (1 = normal size). Default: 0.6."
            );

            MaximumScaleEnemy = plugin.Config.Bind(
                "Enemies",
                "MaximumScaleEnemy",
                1.4f,
                "Maximum enemy size multiplier when HasScalingEnemies is enabled (1 = normal size). Default: 1.4."
            );
        }
    }
}
