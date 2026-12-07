using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Loot.Catalogs
{
    public static class GhostDropTableCatalog
    {
        public const string UidPrefix = "GymMed.OutwardGameSettings.DropTable.Ghost.";

        // Item UIDs (from Outward wiki item pages)
        private const int GhostsEye = 6000040;      // Ghost's Eye
        private const int ManaStone = 6400130;      // Mana Stone
        private const int BlueSand = 6400110;       // Blue Sand
        private const int SmallSapphire = 6200100;  // Small Sapphire
        private const int MediumRuby = 6200110;     // Medium Ruby
        private const int OccultRemains = 6600110;  // Occult Remains
        private const int DarkVarnish = 4400070;    // Dark Varnish
        private const int BoltVarnish = 4400031;    // Bolt Varnish
        private const int FireVarnish = 4400041;    // Fire Varnish
        private const int IceVarnish = 4400051;     // Ice Varnish

        private static readonly IReadOnlyList<IEnemyDropTableDefinition> _tables = new IEnemyDropTableDefinition[]
        {
            CreatePurpleGhost(),
            CreateRedGhostManaRelicsNoGhostEyes(),
            CreateRedGhostVarnishesNoGhostEyes()
        };

        public static IReadOnlyList<IEnemyDropTableDefinition> All => _tables;

        /// <summary>
        /// Picks exactly one ghost loot table (G1/G2/G3). Never returns multiple tables.
        /// </summary>
        public static IEnemyDropTableDefinition GetRandom()
        {
            int index = Random.Range(0, _tables.Count);
            return _tables[index];
        }

        /// <summary>
        /// G1: Purple Ghost loot (https://outward.fandom.com/wiki/Ghost_(Purple))
        /// 1 roll.
        /// </summary>
        private static IEnemyDropTableDefinition CreatePurpleGhost()
        {
            EnemyDropGroup table = new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(GhostsEye, 1, 1, 40f),     // Ghost's Eye
                    new EnemyDropItem(ManaStone, 1, 1, 40f),     // Mana Stone
                    new EnemyDropItem(BlueSand, 1, 1, 8f),       // Blue Sand
                    new EnemyDropItem(SmallSapphire, 1, 1, 12f)  // Small Sapphire
                },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 0f);

            return new EnemyDropTableDefinition(UidPrefix + "Purple", new IEnemyDropGroup[] { table });
        }

        /// <summary>
        /// G2: Red Ghost loot variant (DT_GhostHigh Drop Table 1), without guaranteed Ghost Eyes.
        /// Source: https://outward.fandom.com/wiki/Ghost_(Red)
        /// 1 roll.
        /// </summary>
        private static IEnemyDropTableDefinition CreateRedGhostManaRelicsNoGhostEyes()
        {
            EnemyDropGroup table = new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(ManaStone, 1, 1, 47.62f),     // Mana Stone
                    new EnemyDropItem(BlueSand, 1, 1, 14.29f),      // Blue Sand
                    new EnemyDropItem(MediumRuby, 1, 1, 14.29f),    // Medium Ruby
                    new EnemyDropItem(OccultRemains, 1, 1, 23.81f)  // Occult Remains
                },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 0f);

            return new EnemyDropTableDefinition(UidPrefix + "Red.ManaRelicsNoEyes", new IEnemyDropGroup[] { table });
        }

        /// <summary>
        /// G3: Red Ghost loot variant (DT_GhostHigh Drop Table 2), without guaranteed Ghost Eyes.
        /// Source: https://outward.fandom.com/wiki/Ghost_(Red)
        /// 1 roll, can drop nothing.
        /// </summary>
        private static IEnemyDropTableDefinition CreateRedGhostVarnishesNoGhostEyes()
        {
            EnemyDropGroup table = new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(DarkVarnish, 1, 1, 14.29f), // Dark Varnish
                    new EnemyDropItem(BoltVarnish, 1, 1, 14.29f), // Bolt Varnish
                    new EnemyDropItem(FireVarnish, 1, 1, 14.29f), // Fire Varnish
                    new EnemyDropItem(IceVarnish, 1, 1, 14.29f)   // Ice Varnish
                },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 42.86f);

            return new EnemyDropTableDefinition(UidPrefix + "Red.VarnishesNoEyes", new IEnemyDropGroup[] { table });
        }
    }
}
