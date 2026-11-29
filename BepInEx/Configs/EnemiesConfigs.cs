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

        public static ConfigEntry<int> MaxEnemiesPerScene;

        // Restore/crash-isolation settings
        public static ConfigEntry<bool> RestoreSkillsEnabled;
        public static ConfigEntry<bool> RestoreAnimationFixEnabled;
        public static ConfigEntry<float> RestoreSettleSeconds;
        public static ConfigEntry<int> RestoreSkillAIAttachMode;
        public static ConfigEntry<float> RestoreAIAfterRestoreGraceSeconds;
        public static ConfigEntry<int> RestoreSpawnBatchSize;
        public static ConfigEntry<float> RestoreSpawnInterBatchSeconds;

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

            var maxEnemiesDescription = new ConfigDescription(
                "Maximum number of mod-managed spawned enemies allowed per scene. New spawns are skipped when this limit is reached. Persisted alive enemies are restored up to this limit.",
                new AcceptableValueRange<int>(1, 1000)
            );

            MaxEnemiesPerScene = plugin.Config.Bind(
                "Enemies",
                "MaxEnemiesPerScene",
                100,
                maxEnemiesDescription
            );

            RestoreAnimationFixEnabled = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreAnimationFixEnabled",
                true,
                "Apply post-restore animation/pose stabilization after persisted enemies are restored. Disable to isolate scene-load crash/spin issues."
            );

            var restoreSettleDescription = new ConfigDescription(
                "Seconds to wait after restoring a persisted enemy before optional animation stabilization. Used to let scene/AI settle; lower for faster restore, higher for stability.",
                new AcceptableValueRange<float>(0f, 10f)
            );

            RestoreSettleSeconds = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreSettleSeconds",
                0.75f,
                restoreSettleDescription
            );

            var restoreSkillAIModeDescription = new ConfigDescription(
                "How mod-managed enemy skills are attached to AI during restore and template/spawn setup. 0=KnownOnly (add to SkillKnowledge, no AI attach/init), 1=AttachNoInit (attach missing AI conditions/effects, no AISCombat.Init), 2=AttachAndInit (attach and single AISCombat.Init/finalize per batch). Use 0/1 to isolate restore/spawn crashes.",
                new AcceptableValueRange<int>(0, 2)
            );

            RestoreSkillAIAttachMode = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreSkillAIAttachMode",
                2,
                restoreSkillAIModeDescription
            );

            RestoreSkillsEnabled = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreSkillsEnabled",
                true,
                "Restore persisted learned skills / AI skill attachments for restored enemies. Set false temporarily to isolate restore crashes caused by skill/AI state."
            );

            var restoreGraceDescription = new ConfigDescription(
                "Seconds after restored enemy combat AI is re-enabled before grace is considered over. Restore flow owns AI enablement; grace is a soft post-restore window for diagnostics/stability. 0 disables grace.",
                new AcceptableValueRange<float>(0f, 10f)
            );

            RestoreAIAfterRestoreGraceSeconds = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreAIAfterRestoreGraceSeconds",
                1f,
                restoreGraceDescription
            );

            var restoreBatchSizeDescription = new ConfigDescription(
                "How many persisted enemies to spawn in one restore batch before waiting for the batch to settle. Larger batches restore faster but increase spawn/init burst load. 1 preserves the old serialized behavior.",
                new AcceptableValueRange<int>(1, 50)
            );

            RestoreSpawnBatchSize = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreSpawnBatchSize",
                5,
                restoreBatchSizeDescription
            );

            var restoreInterBatchDescription = new ConfigDescription(
                "Seconds to wait between persisted-enemy restore batches after the current batch has finished spawning and restoring. Increase if scene loads are unstable; decrease for faster restores.",
                new AcceptableValueRange<float>(0f, 10f)
            );

            RestoreSpawnInterBatchSeconds = plugin.Config.Bind(
                "Enemies.Restore",
                "RestoreSpawnInterBatchSeconds",
                0.75f,
                restoreInterBatchDescription
            );
        }
    }
}
