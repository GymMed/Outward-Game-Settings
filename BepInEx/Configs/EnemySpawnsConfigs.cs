using BepInEx;
using BepInEx.Configuration;
using OutwardGameSettings.Utility.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class EnemySpawnsConfigs
    {
        public static ConfigEntry<bool> EnableRandomEnemySpawns;
        public static ConfigEntry<float> ChanceToMeetWanderer;

        /// <summary>
        /// Gate reading stored EnemySpawns skills. Default true. See description in Init.
        /// </summary>
        public static ConfigEntry<bool> RestoreStoredSkills;

        public static ConfigEntry<bool> PersistDeadEnemyState;
        public static ConfigEntry<int> MaxDeadEnemyRecords;

        public static void Init(BaseUnityPlugin plugin)
        {
            EnableRandomEnemySpawns = plugin.Config.Bind(
                "Enemy Random Spawn",
                "EnableRandomEnemySpawns",
                true,
                "Enable random enemy wanderer spawn scenarios?"
            );

            var chanceEnemySpawnDescription = new ConfigDescription(
                "What is the chance(%) of enemy wanderer to appear within 2 days?",
                new AcceptableValueRange<float>(0, 100)
            );

            ChanceToMeetWanderer = plugin.Config.Bind(
                "Enemy Random Spawn",
                "ChanceToMeetWanderer",
                3f,
                chanceEnemySpawnDescription
            );

            ChanceToMeetWanderer.SettingChanged += (sender, args) =>
            {
                EnemyHourlyEventsHelper.Events[EnemyHourlyEvents.Wanderer].CalculateHourlyChances(ChanceToMeetWanderer.Value);
            };

            RestoreStoredSkills = plugin.Config.Bind(
                "Enemy Spawn Persistence",
                "RestoreStoredSkills",
                true,
                "Read and re-apply skills stored in EnemySpawns XML when restoring enemies. " +
                "Default true. Stored skills are still validated and skipped (with an error log) " +
                "if they cannot be attached. WARNING: certain skills, when cast without this gate, " +
                "can cause the game to crash with no error output. Third-party mods that depend on " +
                "OGS and provide their own skill-restore workaround can set this to false."
            );

            PersistDeadEnemyState = plugin.Config.Bind(
                "Enemy Spawn Persistence",
                "PersistDeadEnemyState",
                false,
                "Persist dead spawned enemy lootables in EnemySpawns and restore them on scene load. " +
                "Default false. When disabled, dead enemies are removed from persistence as before."
            );

            var maxDeadDescription = new ConfigDescription(
                "Maximum number of dead enemy records to keep per character save. When exceeded, oldest dead records are evicted when a new dead enemy is recorded. 0 disables the cap.",
                new AcceptableValueRange<int>(0, 500)
            );

            MaxDeadEnemyRecords = plugin.Config.Bind(
                "Enemy Spawn Persistence",
                "MaxDeadEnemyRecords",
                50,
                maxDeadDescription
            );
        }
    }
}
