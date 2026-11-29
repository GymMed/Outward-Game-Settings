using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using System.Collections;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies
{
    /// <summary>
    /// Reusable pacing helper for enemy spawn and restore operations.
    /// Centralizes delay and batch policy so restore/spawn flows can scale load without
    /// duplicating timing logic or breaking initialization-sensitive spawn paths.
    /// </summary>
    public static class EnemySpawnThrottle
    {
        public const float BaseDelaySeconds = 0.025f;
        public const float StepDelaySeconds = 0.025f;
        public const float MaxDelaySeconds = 0.25f;
        public const int DefaultRestoreBatchSize = 5;
        public const float DefaultRestoreInterBatchSeconds = 0.75f;

        /// <summary>
        /// Computes a scaled delay in seconds based on managed alive enemies in scene.
        /// Formula: base + 0.025s at >=10, +0.025s at >=50, +0.025s for each 100-enemy block starting at 100.
        /// </summary>
        public static float GetDelaySeconds(int managedAliveEnemiesInScene)
        {
            int count = Mathf.Max(0, managedAliveEnemiesInScene);
            float delay = BaseDelaySeconds;

            if (count >= 10)
                delay += StepDelaySeconds;

            if (count >= 50)
                delay += StepDelaySeconds;

            if (count >= 100)
            {
                int hundredBlocks = ((count - 100) / 100) + 1;
                delay += hundredBlocks * StepDelaySeconds;
            }

            return Mathf.Clamp(delay, 0f, MaxDelaySeconds);
        }

        /// <summary>
        /// Computes delay using current active scene managed alive enemy count.
        /// </summary>
        public static float GetDelaySecondsForActiveScene()
        {
            return GetDelaySeconds(GetManagedAliveEnemiesInActiveScene());
        }

        public static int GetManagedAliveEnemiesInActiveScene()
        {
            try
            {
                string sceneName = SceneManagerHelper.ActiveSceneName;
                if (string.IsNullOrEmpty(sceneName))
                    return 0;

                return EnemyWaveManager.Instance?.SpawnPersistence?.GetAliveManagedSpawnCountForScene(sceneName) ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        public static IEnumerator WaitForDelay(int managedAliveEnemiesInScene)
        {
            float delay = GetDelaySeconds(managedAliveEnemiesInScene);
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);
        }

        public static IEnumerator WaitForActiveSceneDelay()
        {
            yield return WaitForDelay(GetManagedAliveEnemiesInActiveScene());
        }

        /// <summary>
        /// Returns configured restore batch size. Batch restore spawns N enemies, waits for batch completion,
        /// then waits inter-batch delay before spawning next batch. This preserves per-spawn initialization
        /// timing better than reducing per-enemy init waits.
        /// </summary>
        public static int GetRestoreBatchSize()
        {
            try
            {
                int configured = EnemiesConfigs.RestoreSpawnBatchSize?.Value ?? DefaultRestoreBatchSize;
                return Mathf.Clamp(configured, 1, 50);
            }
            catch
            {
                return DefaultRestoreBatchSize;
            }
        }

        /// <summary>
        /// Returns configured delay between restore batches.
        /// </summary>
        public static float GetRestoreInterBatchDelaySeconds()
        {
            try
            {
                float configured = EnemiesConfigs.RestoreSpawnInterBatchSeconds?.Value ?? DefaultRestoreInterBatchSeconds;
                return Mathf.Clamp(configured, 0f, 10f);
            }
            catch
            {
                return DefaultRestoreInterBatchSeconds;
            }
        }

        public static IEnumerator WaitForRestoreInterBatchDelay()
        {
            float delay = GetRestoreInterBatchDelaySeconds();
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
        }
    }
}
