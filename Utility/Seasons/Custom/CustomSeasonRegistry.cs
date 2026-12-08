using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public static class CustomSeasonRegistry
    {
        public static readonly WinterSeasonDefinition Winter = WinterSeasonDefinition.Instance;
        public static readonly FoggySpiritsSeasonDefinition FoggySpirits = FoggySpiritsSeasonDefinition.Instance;
        public static readonly GreatWarSeasonDefinition GreatWar = GreatWarSeasonDefinition.Instance;

        public static readonly IReadOnlyList<CustomSeasonDefinition> All = new CustomSeasonDefinition[]
        {
            Winter,
            FoggySpirits,
            GreatWar
        };

        private static readonly Dictionary<string, CustomSeasonDefinition> ByName = new Dictionary<string, CustomSeasonDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            { Winter.Name, Winter },
            { FoggySpirits.Name, FoggySpirits },
            { GreatWar.Name, GreatWar }
        };

        public static bool TryGetByName(string name, out CustomSeasonDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return ByName.TryGetValue(name, out definition) && definition != null;
        }
    }
}
