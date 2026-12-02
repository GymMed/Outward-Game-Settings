using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enums
{
    public enum SkeletonTypes
    {
        Simple,
        AncientBlue
    }

    public static class SkeletonTypesHelper
    {
        public static readonly Dictionary<SkeletonTypes, SkeletonTypeData> types = new()
        {
            {
                SkeletonTypes.Simple,
                new SkeletonTypeData(150, 3200031, 3200030, 3200032, CreateSimpleDefensiveStats())
            },
            {
                SkeletonTypes.AncientBlue,
                new SkeletonTypeData(300, 3300301, 3300300, 3300302, CreateAncientBlueDefensiveStats())
            }
        };

        private static EnemyDefensiveStats CreateSimpleDefensiveStats()
        {
            var stats = new EnemyDefensiveStats
            {
                Health = 150f,
                HealthRegen = 5f,
                ImpactResist = 15f,
                Protection = 3f,
                Barrier = 0f
            };
            stats.Resistances.Physical = 10f;
            stats.Resistances.Ethereal = 20f;
            stats.Resistances.Decay = 20f;
            stats.Resistances.Electric = 20f;
            stats.Resistances.Frost = 20f;
            stats.Resistances.Fire = 20f;
            stats.StatusImmunity = StatusImmunity.From("Bleeding", "Poison");
            return stats;
        }

        private static EnemyDefensiveStats CreateAncientBlueDefensiveStats()
        {
            var stats = new EnemyDefensiveStats
            {
                Health = 300f,
                HealthRegen = 5f,
                ImpactResist = 0f,
                Protection = 0f,
                Barrier = 0f
            };
            stats.Resistances.Decay = 100f;
            stats.StatusImmunity = StatusImmunity.From("Poison", "Bleeding");
            return stats;
        }
    }
}
