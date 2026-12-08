using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class EnemyWaveWeightsConfigs
    {
        public static ConfigEntry<bool> UseWeightedWaveSelection;

        public static ConfigEntry<float> BanditsWaveWeight;
        public static ConfigEntry<float> TroglodytesWaveWeight;
        public static ConfigEntry<float> SkeletonsWaveWeight;
        public static ConfigEntry<float> GhostsWaveWeight;

        public static void Init(BaseUnityPlugin plugin)
        {
            UseWeightedWaveSelection = plugin.Config.Bind(
                "EnemyWaves",
                "UseWeightedWaveSelection",
                true,
                "Use custom weights when picking a random enemy wave. If disabled, all available waves have the same chance."
            );

            BanditsWaveWeight = plugin.Config.Bind(
                "EnemyWaves",
                "BanditsWaveWeight",
                12.5f,
                "How likely the Bandits wave is when a random wave is picked. You can use any numbers (they do not need to add up to 100). 0 disables this wave."
            );

            TroglodytesWaveWeight = plugin.Config.Bind(
                "EnemyWaves",
                "TroglodytesWaveWeight",
                25f,
                "How likely the Troglodytes wave is when a random wave is picked. You can use any numbers (they do not need to add up to 100). 0 disables this wave."
            );

            SkeletonsWaveWeight = plugin.Config.Bind(
                "EnemyWaves",
                "SkeletonsWaveWeight",
                25f,
                "How likely the Skeletons wave is when a random wave is picked. You can use any numbers (they do not need to add up to 100). 0 disables this wave."
            );

            GhostsWaveWeight = plugin.Config.Bind(
                "EnemyWaves",
                "GhostsWaveWeight",
                25f,
                "How likely the Ghosts wave is when a random wave is picked. You can use any numbers (they do not need to add up to 100). 0 disables this wave."
            );
        }
    }
}
