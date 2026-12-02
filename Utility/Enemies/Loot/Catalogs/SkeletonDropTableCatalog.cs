using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using OutwardGameSettings.Utility.Enums;

namespace OutwardGameSettings.Utility.Enemies.Loot.Catalogs
{
    public static class SkeletonDropTableCatalog
    {
        public const string UidPrefix = "GymMed.OutwardGameSettings.DropTable.Skeleton.";

        private static readonly Dictionary<SkeletonTypes, IEnemyDropTableDefinition> _tables = new Dictionary<SkeletonTypes, IEnemyDropTableDefinition>
        {
            { SkeletonTypes.Simple, CreateSimple() },
            { SkeletonTypes.AncientBlue, CreateAncientBlue() }
        };

        public static bool TryGet(SkeletonTypes type, out IEnemyDropTableDefinition definition)
        {
            return _tables.TryGetValue(type, out definition);
        }

        private static IEnemyDropTableDefinition CreateSimple()
        {
            // Animated Skeleton guaranteed weapons pick-one commented out for now.
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            // EnemyDropGroup guaranteedWeapons = new EnemyDropGroup(
            //     EnemyDropGroupMode.PickOneGuaranteed,
            //     new IEnemyDropItem[]
            //     {
            //         new EnemyDropItem(2100080, 1, 1, 1f), // Iron Claymore
            //         new EnemyDropItem(2300070, 1, 1, 1f), // Old Legion Shield
            //         new EnemyDropItem(2010000, 1, 1, 1f), // Iron Axe
            //         new EnemyDropItem(6600110, 1, 1, 1f)  // Occult Remains
            //     });

            EnemyDropGroup guaranteedItems = new EnemyDropGroup(
                EnemyDropGroupMode.GuaranteedAll,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(5200001, 5, 10) // Arrow
                });

            EnemyDropGroup randomTable1 = new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(4400010, 1, 1, 5.35f),  // Bandages
                    new EnemyDropItem(6500090, 1, 3, 16.04f), // Linen Cloth
                    new EnemyDropItem(4100550, 1, 1, 10.7f),  // Travel Ration
                    new EnemyDropItem(4200040, 1, 1, 1.07f),  // Waterskin
                    new EnemyDropItem(4100012, 1, 1, 8.02f),  // Jerky
                    new EnemyDropItem(4100250, 1, 1, 8.02f),  // Dry Mushroom Bar
                    new EnemyDropItem(4100170, 1, 1, 8.02f),  // Bread
                    new EnemyDropItem(6000070, 1, 1, 8.02f),  // Salt
                    new EnemyDropItem(4300110, 1, 1, 4.28f),  // Antidote
                    new EnemyDropItem(3000220, 1, 1, 1.07f),  // Ash Armor
                    new EnemyDropItem(3000221, 1, 1, 1.07f),  // Ash-Filter Mask
                    new EnemyDropItem(3000222, 1, 1, 1.07f),  // Ash Boots
                    new EnemyDropItem(5020010, 1, 1, 4.28f),  // Tripwire Trap
                    new EnemyDropItem(6500100, 1, 1, 4.28f),  // Spikes - Iron
                    new EnemyDropItem(9000010, 4, 6, 10.7f),  // Silver
                    new EnemyDropItem(4000190, 1, 1, 2.67f),  // Marshmelon
                    new EnemyDropItem(5110003, 1, 1, 2.67f),  // Shiv Dagger
                    new EnemyDropItem(5100060, 1, 1, 2.67f)   // Makeshift Torch
                },
                minRolls: 2,
                maxRolls: 2,
                noDropWeight: 0f);

            return new EnemyDropTableDefinition(UidPrefix + "Simple", new IEnemyDropGroup[]
            {
                guaranteedItems,
                randomTable1
            });
        }

        private static IEnemyDropTableDefinition CreateAncientBlue()
        {
            // Ancestral General guaranteed items converted to 5% independent chance each.
            IEnemyDropGroup[] groups = new IEnemyDropGroup[]
            {
                CreateIndependentChanceGroup(4400060, 2, 2, 5f), // Spiritual Varnish
                CreateIndependentChanceGroup(4300090, 1, 1, 5f), // Mist Potion
                CreateIndependentChanceGroup(4300400, 1, 1, 5f), // Shimmer Potion
                CreateIndependentChanceGroup(6000150, 1, 1, 5f)  // Elemental Particle - Ether
            };

            return new EnemyDropTableDefinition(UidPrefix + "AncientBlue", groups);
        }

        private static IEnemyDropGroup CreateIndependentChanceGroup(int itemId, int minQty, int maxQty, float chancePercent)
        {
            float clampedChance = chancePercent < 0f ? 0f : (chancePercent > 100f ? 100f : chancePercent);
            return new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[] { new EnemyDropItem(itemId, minQty, maxQty, clampedChance) },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 100f - clampedChance);
        }
    }
}
