using System.Collections.Generic;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime;
using OutwardGameSettings.Utility.Enemies.Waves;
using OutwardGameSettings.Utility.Enums;
using UnityEngine;

namespace OutwardGameSettings.Utility.Waves
{
    public static class WaveSelectionService
    {
        public static EnemiesWave PickRandomWave(IReadOnlyList<EnemiesWave> waves)
        {
            if (waves == null || waves.Count == 0)
                return null;

            if (!(EnemyWaveWeightsConfigs.UseWeightedWaveSelection?.Value ?? true))
                return PickUniform(waves);

            float totalWeight = 0f;
            for (int i = 0; i < waves.Count; i++)
            {
                EnemiesWave wave = waves[i];
                if (wave == null || !wave.CanSpawnRandomly)
                    continue;

                float weight = GetWeight(wave);
                if (weight > 0f)
                    totalWeight += weight;
            }

            if (totalWeight <= 0f)
                return PickUniform(waves);

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;
            EnemiesWave lastPositive = null;

            for (int i = 0; i < waves.Count; i++)
            {
                EnemiesWave wave = waves[i];
                if (wave == null || !wave.CanSpawnRandomly)
                    continue;

                float weight = GetWeight(wave);
                if (weight <= 0f)
                    continue;

                lastPositive = wave;
                cumulative += weight;
                if (roll <= cumulative)
                    return wave;
            }

            return lastPositive ?? PickUniform(waves);
        }

        public static float GetWeight(EnemiesWave wave)
        {
            if (wave == null)
                return 0f;

            if (wave is CustomSlCharacterWave customWave)
                return Mathf.Max(0f, customWave.SelectionWeight);

            switch (wave.WaveType)
            {
                case EnemiesWaveTypes.Bandits:
                    return Mathf.Max(0f, EnemyWaveWeightsConfigs.BanditsWaveWeight?.Value ?? 12.5f);
                case EnemiesWaveTypes.Troglodytes:
                    return Mathf.Max(0f, EnemyWaveWeightsConfigs.TroglodytesWaveWeight?.Value ?? 25f);
                case EnemiesWaveTypes.Skeletons:
                    return Mathf.Max(0f, EnemyWaveWeightsConfigs.SkeletonsWaveWeight?.Value ?? 25f);
                case EnemiesWaveTypes.Ghosts:
                    return Mathf.Max(0f, EnemyWaveWeightsConfigs.GhostsWaveWeight?.Value ?? 25f);
                default:
                    return Mathf.Max(0f, wave.SelectionWeight);
            }
        }

        private static EnemiesWave PickUniform(IReadOnlyList<EnemiesWave> waves)
        {
            List<EnemiesWave> available = new List<EnemiesWave>();
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i] != null && waves[i].CanSpawnRandomly)
                    available.Add(waves[i]);
            }

            if (available.Count == 0)
                return null;

            int index = Random.Range(0, available.Count);
            return available[index];
        }
    }
}
