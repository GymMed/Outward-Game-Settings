using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Loot;
using OutwardGameSettings.Utility.Enemies.Loot.Catalogs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Utility.Enemies
{
    public class GhostTemplate : EnemyTemplate
    {
        public void SpawGhost(string characterUid = null)
        {
            int buffGrog = 8200702;
            SkillsIds.Add(buffGrog);

            SpawnOrReset(characterUid);
        }

        public override EnemyDefensiveStats DefensiveStats
            => GhostDefensiveStats.Create();

        public override void ApplyStats()
        {
            // Shared applier; no per-template duplicate stat assignment.
            ApplyDefensiveStats();
        }

        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            if(Template.Weapon_ID == null)
            {
                int randomWeapon = UnityEngine.Random.Range(0, 2);
                
                if(randomWeapon == 0)
                    Template.Weapon_ID = 2000042;
                else
                    Template.Weapon_ID = 2010002;
            }

            if(Template.Helmet_ID == null)
            {
                Template.Helmet_ID = 3200041;
            }

            if(Template.Chest_ID == null)
            {
                Template.Chest_ID = 3200040;
            }

            if(Template.Boots_ID == null)
            {
                Template.Boots_ID = 3200042;
            }
        }

        protected override void ApplyWeaponDropPolicy()
        {
            // Ghosts should not drop their originally hardcoded weapons.
            if (Template != null)
                Template.DropWeapons = false;
        }

        protected override void ApplyDropTables()
        {
            try
            {
                if (Template == null)
                    return;

                // Pick exactly one ghost loot table (G1 purple OR G2 red-no-eyes OR G3 red-no-eyes). Never multiple.
                IEnemyDropTableDefinition definition = GhostDropTableCatalog.GetRandom();
                if (definition == null)
                    return;

                EnemyDropTableService.Apply(Template, definition);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "GhostTemplate@ApplyDropTables");
            }
        }
    }
}
