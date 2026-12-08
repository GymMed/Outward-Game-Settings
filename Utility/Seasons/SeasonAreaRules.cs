using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Seasons.Custom;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Seasons
{
    public static class SeasonAreaRules
    {
        private static readonly Dictionary<AreaManager.AreaEnum, SeasonAreaRule> Rules = BuildRules();

        public static bool TryGetRule(AreaManager.AreaEnum area, out SeasonAreaRule rule)
        {
            return Rules.TryGetValue(area, out rule);
        }

        public static bool HasInsertableSeason(AreaManager.AreaEnum area)
        {
            if (!Rules.TryGetValue(area, out SeasonAreaRule rule))
                return false;

            foreach (SeasonRuleEntry entry in rule.Entries)
            {
                if (entry.IsEnabled)
                    return true;
            }

            return false;
        }

        private static Dictionary<AreaManager.AreaEnum, SeasonAreaRule> BuildRules()
        {
            return new Dictionary<AreaManager.AreaEnum, SeasonAreaRule>
            {
                {
                    AreaManager.AreaEnum.CierzoVillage,
                    new SeasonAreaRule(AreaManager.AreaEnum.CierzoVillage, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToChersonese, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToChersonese, true),
                    })
                },
                {
                    AreaManager.AreaEnum.CierzoOutside,
                    new SeasonAreaRule(AreaManager.AreaEnum.CierzoOutside, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToChersonese),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToChersonese),
                    })
                },
                {
                    AreaManager.AreaEnum.Monsoon,
                    new SeasonAreaRule(AreaManager.AreaEnum.Monsoon, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToHallowedMarsh, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToHallowedMarsh, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToHallowedMarsh, true),
                    })
                },
                {
                    AreaManager.AreaEnum.HallowedMarsh,
                    new SeasonAreaRule(AreaManager.AreaEnum.HallowedMarsh, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToHallowedMarsh),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToHallowedMarsh),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToHallowedMarsh),
                    })
                },
                {
                    AreaManager.AreaEnum.Berg,
                    new SeasonAreaRule(AreaManager.AreaEnum.Berg, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToEnmerkarForest, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToEnmerkarForest, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToEnmerkarForest, true),
                    })
                },
                {
                    AreaManager.AreaEnum.Emercar,
                    new SeasonAreaRule(AreaManager.AreaEnum.Emercar, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToEnmerkarForest),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToEnmerkarForest),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToEnmerkarForest),
                    })
                },
                {
                    AreaManager.AreaEnum.Levant,
                    new SeasonAreaRule(AreaManager.AreaEnum.Levant, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToAbrassar, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToAbrassar, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToAbrassar, true),
                    })
                },
                {
                    AreaManager.AreaEnum.Abrassar,
                    new SeasonAreaRule(AreaManager.AreaEnum.Abrassar, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToAbrassar),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToAbrassar),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToAbrassar),
                    })
                },
                {
                    AreaManager.AreaEnum.Harmattan,
                    new SeasonAreaRule(AreaManager.AreaEnum.Harmattan, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToAntiquePlateau, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToAntiquePlateau, true),
                    })
                },
                {
                    AreaManager.AreaEnum.AntiqueField,
                    new SeasonAreaRule(AreaManager.AreaEnum.AntiqueField, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToAntiquePlateau),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToAntiquePlateau),
                    })
                },
                {
                    AreaManager.AreaEnum.NewSirocco,
                    new SeasonAreaRule(AreaManager.AreaEnum.NewSirocco, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToCaldera, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToCaldera, true),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToCaldera, true),
                    })
                },
                {
                    AreaManager.AreaEnum.Caldera,
                    new SeasonAreaRule(AreaManager.AreaEnum.Caldera, new[]
                    {
                        new SeasonRuleEntry(CustomSeasonRegistry.Winter, () => SeasonsConfigs.AddWinterToCaldera),
                        new SeasonRuleEntry(CustomSeasonRegistry.FoggySpirits, () => SeasonsConfigs.AddFoggySpiritsToCaldera),
                        new SeasonRuleEntry(CustomSeasonRegistry.GreatWar, () => SeasonsConfigs.AddGreatWarToCaldera),
                    })
                },
            };
        }
    }
}
