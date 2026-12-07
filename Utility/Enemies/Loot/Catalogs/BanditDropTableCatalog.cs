using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;

namespace OutwardGameSettings.Utility.Enemies.Loot.Catalogs
{
    public static class BanditDropTableCatalog
    {
        public const string UidPrefix = "GymMed.OutwardGameSettings.DropTable.Bandit.";

        // Item UIDs (from Outward wiki item pages)
        private const int Bandages = 4400010;       // Bandages
        private const int LinenCloth = 6500090;      // Linen Cloth
        private const int TravelRation = 4100550;   // Travel Ration
        private const int Waterskin = 4200040;      // Waterskin
        private const int Jerky = 4100012;           // Jerky
        private const int DryMushroomBar = 4100250; // Dry Mushroom Bar
        private const int Bread = 4100170;           // Bread
        private const int Salt = 6000070;            // Salt
        private const int Antidote = 4300110;        // Antidote
        private const int ScavengerMask = 3000031;  // Scavenger Mask
        private const int ScavengerCoat = 3000030;  // Scavenger Coat
        private const int ScavengerBoots = 3000034; // Scavenger Boots
        private const int PaddedArmor = 3000010;    // Padded Armor
        private const int PaddedHelm = 3000011;     // Padded Helm
        private const int PaddedBoots = 3000012;    // Padded Boots
        private const int TripwireTrap = 5020010;   // Tripwire Trap
        private const int SpikesIron = 6500100;     // Spikes – Iron
        private const int Silver = 9000010;          // Silver

        private static readonly IEnemyDropTableDefinition _lieutenantMain = CreateLieutenantMain();

        public static bool TryGet(out IEnemyDropTableDefinition definition)
        {
            definition = _lieutenantMain;
            return definition != null;
        }

        /// <summary>
        /// Bandit Lieutenant main loot (DT_BanditMelee_Chersonese_Med).
        /// Source: https://outward.fandom.com/wiki/Bandit_Lieutenant
        /// 2-3 rolls, no no-drop. Equipped weapons are handled separately by Template.DropWeapons/WeaponDropPolicy.
        /// </summary>
        private static IEnemyDropTableDefinition CreateLieutenantMain()
        {
            EnemyDropGroup table = new EnemyDropGroup(
                EnemyDropGroupMode.RandomChance,
                new IEnemyDropItem[]
                {
                    new EnemyDropItem(Bandages, 1, 1, 5.43f),        // Bandages
                    new EnemyDropItem(LinenCloth, 1, 3, 16.3f),      // Linen Cloth
                    new EnemyDropItem(TravelRation, 1, 1, 10.87f),   // Travel Ration
                    new EnemyDropItem(Waterskin, 1, 1, 1.09f),        // Waterskin
                    new EnemyDropItem(Jerky, 1, 1, 8.15f),            // Jerky
                    new EnemyDropItem(DryMushroomBar, 1, 1, 8.15f),  // Dry Mushroom Bar
                    new EnemyDropItem(Bread, 1, 1, 8.15f),            // Bread
                    new EnemyDropItem(Salt, 1, 1, 8.15f),             // Salt
                    new EnemyDropItem(Antidote, 1, 1, 4.35f),         // Antidote
                    new EnemyDropItem(ScavengerMask, 1, 1, 1.63f),   // Scavenger Mask
                    new EnemyDropItem(ScavengerCoat, 1, 1, 1.63f),   // Scavenger Coat
                    new EnemyDropItem(ScavengerBoots, 1, 1, 1.63f),  // Scavenger Boots
                    new EnemyDropItem(PaddedArmor, 1, 1, 1.63f),     // Padded Armor
                    new EnemyDropItem(PaddedHelm, 1, 1, 1.63f),      // Padded Helm
                    new EnemyDropItem(PaddedBoots, 1, 1, 1.63f),     // Padded Boots
                    new EnemyDropItem(TripwireTrap, 1, 1, 4.35f),    // Tripwire Trap
                    new EnemyDropItem(SpikesIron, 1, 1, 4.35f),      // Spikes – Iron
                    new EnemyDropItem(Silver, 4, 6, 10.87f)           // Silver
                },
                minRolls: 2,
                maxRolls: 3,
                noDropWeight: 0f);

            return new EnemyDropTableDefinition(UidPrefix + "LieutenantMain", new IEnemyDropGroup[] { table });
        }
    }
}
