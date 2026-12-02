using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using OutwardGameSettings.Utility.Enums;

namespace OutwardGameSettings.Utility.Enemies.Loot.Catalogs
{
    public static class TroglodyteDropTableCatalog
    {
        public const string UidPrefix = "GymMed.OutwardGameSettings.DropTable.Troglodyte.";

        private static readonly Dictionary<TroglodyteTypes, IEnemyDropTableDefinition> _tables = new Dictionary<TroglodyteTypes, IEnemyDropTableDefinition>
        {
            { TroglodyteTypes.Simple, CreateSimple() },
            { TroglodyteTypes.Mana, CreateMana() },
            { TroglodyteTypes.Armored, CreateArmored() },
            { TroglodyteTypes.Knight, CreateKnight() },
            { TroglodyteTypes.Grenadier, CreateGrenadier() },
            { TroglodyteTypes.Annoying, CreateAnnoying() },
            { TroglodyteTypes.Archmage, CreateArchmage() }
        };

        public static bool TryGet(TroglodyteTypes type, out IEnemyDropTableDefinition definition)
        {
            return _tables.TryGetValue(type, out definition);
        }

        private static IEnemyDropTableDefinition CreateSimple()
        {
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            return new EnemyDropTableDefinition(UidPrefix + "Simple", new IEnemyDropGroup[]
            {
                BaseTroglodyteRandomTable()
            });
        }

        private static IEnemyDropTableDefinition CreateMana()
        {
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            return new EnemyDropTableDefinition(UidPrefix + "Mana", new IEnemyDropGroup[]
            {
                Guaranteed(6400130), // Mana Stone
                ManaRandomTable()
            });
        }

        private static IEnemyDropTableDefinition CreateArmored()
        {
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            return new EnemyDropTableDefinition(UidPrefix + "Armored", new IEnemyDropGroup[]
            {
                BaseTroglodyteRandomTable()
            });
        }

        private static IEnemyDropTableDefinition CreateKnight()
        {
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            // Location-specific "Lower Living Quarters Key" (5600070) is intentionally omitted:
            // it only drops from the Abandoned Living Quarters knight in vanilla.
            return new EnemyDropTableDefinition(UidPrefix + "Knight", new IEnemyDropGroup[]
            {
                Guaranteed(6400140, 2, 3), // Iron Scrap
                MetalTroglodyteRandomTable()
            });
        }

        private static IEnemyDropTableDefinition CreateGrenadier()
        {
            return new EnemyDropTableDefinition(UidPrefix + "Grenadier", new IEnemyDropGroup[]
            {
                Guaranteed(6600070), // Thick Oil
                BaseTroglodyteRandomTable(),
                new EnemyDropGroup(
                    EnemyDropGroupMode.RandomChance,
                    new IEnemyDropItem[]
                    {
                        new EnemyDropItem(4400020, 1, 1, 40f), // Poison Rag
                        new EnemyDropItem(4400021, 1, 1, 20f)  // Poison Varnish
                    },
                    minRolls: 1,
                    maxRolls: 1,
                    noDropWeight: 40f)
            });
        }

        private static IEnemyDropTableDefinition CreateAnnoying()
        {
            return new EnemyDropTableDefinition(UidPrefix + "Annoying", new IEnemyDropGroup[]
            {
                Guaranteed(6600080), // Insect Husk
                new EnemyDropGroup(
                    EnemyDropGroupMode.RandomChance,
                    new IEnemyDropItem[]
                    {
                        new EnemyDropItem(3000192, 1, 1, 30.3f), // Scholar Boots
                        new EnemyDropItem(3000232, 1, 1, 30.3f)  // Master Trader Boots
                    },
                    minRolls: 1,
                    maxRolls: 1,
                    noDropWeight: 39.39f),
                new EnemyDropGroup(
                    EnemyDropGroupMode.RandomChance,
                    new IEnemyDropItem[]
                    {
                        new EnemyDropItem(3000004, 1, 1, 20f), // Simple Shoes
                        new EnemyDropItem(3000117, 1, 1, 20f), // Dark Nobleman Boots
                        new EnemyDropItem(3000083, 1, 1, 20f), // Worker Boots
                        new EnemyDropItem(3000174, 1, 1, 20f), // Sandals
                        new EnemyDropItem(3000184, 1, 1, 20f)  // Dancer Leggings
                    },
                    minRolls: 2,
                    maxRolls: 4,
                    noDropWeight: 0f)
            });
        }

        private static IEnemyDropTableDefinition CreateArchmage()
        {
            // Equipped weapons are handled by Template.DropWeapons + WeaponDropPolicy.
            return new EnemyDropTableDefinition(UidPrefix + "Archmage", new IEnemyDropGroup[]
            {
                Guaranteed(4400070), // Dark Varnish
                Guaranteed(6400130), // Mana Stone
                ManaRandomTable()
            });
        }

        private static IEnemyDropGroup Guaranteed(int itemId, int minQty = 1, int maxQty = 1)
        {
            return new EnemyDropGroup(
                EnemyDropGroupMode.GuaranteedAll,
                new IEnemyDropItem[] { new EnemyDropItem(itemId, minQty, maxQty) });
        }

        private static IEnemyDropGroup BaseTroglodyteRandomTable()
        {
            return new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(4000220, 1, 1, 28.57f), // Common Mushroom
                    new EnemyDropItem(4000150, 1, 1, 7.14f),  // Blood Mushroom
                    new EnemyDropItem(4000180, 1, 1, 7.14f),  // Star Mushroom
                    new EnemyDropItem(6600070, 1, 1, 23.81f), // Thick Oil
                    new EnemyDropItem(6500090, 1, 1, 11.9f),  // Linen Cloth
                    new EnemyDropItem(6100010, 1, 1, 11.9f),  // Wood
                    new EnemyDropItem(9000010, 3, 5, 9.52f)   // Silver
                },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 0f);
        }

        private static IEnemyDropGroup ManaRandomTable()
        {
            return new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(4000220, 1, 1, 15.38f), // Common Mushroom
                    new EnemyDropItem(4000150, 1, 1, 7.69f),  // Blood Mushroom
                    new EnemyDropItem(4000180, 1, 1, 7.69f),  // Star Mushroom
                    new EnemyDropItem(6600070, 1, 1, 15.38f), // Thick Oil
                    new EnemyDropItem(6100010, 3, 3, 7.69f)   // Wood
                },
                minRolls: 1,
                maxRolls: 1,
                noDropWeight: 46.15f);
        }

        private static IEnemyDropGroup MetalTroglodyteRandomTable()
        {
            return new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(4000220, 1, 1, 26.67f), // Common Mushroom
                    new EnemyDropItem(4000150, 1, 1, 6.67f),  // Blood Mushroom
                    new EnemyDropItem(4000180, 1, 1, 6.67f),  // Star Mushroom
                    new EnemyDropItem(6600070, 1, 1, 22.22f), // Thick Oil
                    new EnemyDropItem(6500090, 1, 1, 11.11f), // Linen Cloth
                    new EnemyDropItem(6100010, 1, 1, 11.11f), // Wood
                    new EnemyDropItem(9000010, 3, 5, 8.89f),  // Silver
                    new EnemyDropItem(6400070, 1, 1, 6.67f)   // Palladium Scrap
                },
                minRolls: 2,
                maxRolls: 2,
                noDropWeight: 0f);
        }
    }
}
