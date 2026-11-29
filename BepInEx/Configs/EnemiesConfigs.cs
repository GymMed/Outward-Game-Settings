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
                "Adjust enemy gear to match your party’s wealth for fairer early battles."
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
                "Should default world enemies be scaling with power and size?"
            );

            MinimumScaleEnemy = plugin.Config.Bind(
                "Enemies",
                "MinimumScaleEnemy",
                0.5f,
                "Minimum scaling value."
            );

            MaximumScaleEnemy = plugin.Config.Bind(
                "Enemies",
                "MaximumScaleEnemy",
                2.0f,
                "Maximum scaling value."
            );
        }
    }
}
