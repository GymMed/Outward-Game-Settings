using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Loot;
using OutwardGameSettings.Utility.Enemies.Loot.Catalogs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enums;
using SideLoader;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    public class TroglodyteTemplate : EnemyTemplate
    {
        public int chanceForRandomWeapon = 20;

        public void SpawnRandomTrog(string characterUid = null)
        {
            int randomTrogDice = UnityEngine.Random.Range(0, Enum.GetValues(typeof(TroglodyteTypes)).Length);

            SpawnTrogOfType((TroglodyteTypes)randomTrogDice, characterUid);
        }

        public int SpawnRandomTrogForPrice(int forPrice = 0, string characterUid = null)
        {
            int randomTrogDice = UnityEngine.Random.Range(0, Enum.GetValues(typeof(TroglodyteTypes)).Length);

            return SpawnTrogOfType((TroglodyteTypes)randomTrogDice, forPrice, characterUid);
        }

        public void GiveTrogRandomWeapon(TroglodyteTypeData typeData)
        {
            int useDefaultDice = UnityEngine.Random.Range(0, 100);

            if (useDefaultDice < 100 - chanceForRandomWeapon)
            {
                Template.Weapon_ID = typeData.WeaponId;
            }
            else
            {
                int weaponType = UnityEngine.Random.Range(0, 2);

                if (weaponType == 0)
                {
                    EnemyEquipmentManager.Instance.GetRandomWeaponOfType(Weapon.WeaponType.Halberd_2H, out WeaponData randomHalberd);
                    Template.Weapon_ID = randomHalberd.ItemId;
                }
                else
                {
                    EnemyEquipmentManager.Instance.GetRandomWeaponOfType(Weapon.WeaponType.Spear_2H, out WeaponData randomSpear);
                    Template.Weapon_ID = randomSpear.ItemId;
                }
            }
        }

        public int GiveTrogRandomWeaponForPrice(TroglodyteTypeData typeData, int forPrice = 0)
        {
            try {
            int useDefaultDice = UnityEngine.Random.Range(0, 100);

            if (typeData.WeaponId != null && useDefaultDice < 100 - chanceForRandomWeapon)
            {
                Template.Weapon_ID = typeData.WeaponId;
                Item weaponPrefab = ResourcesPrefabManager.Instance.GetItemPrefab(typeData.WeaponId.Value);

                if (weaponPrefab == null)
                    return forPrice;

                return weaponPrefab.RawCurrentValue;
            }

            int weaponType = UnityEngine.Random.Range(0, 2);

            if (weaponType == 0)
            {
                if (!EnemyEquipmentManager.Instance.GetRandomWeaponOfTypeForPrice(Weapon.WeaponType.Halberd_2H, out WeaponData randomHalberd, forPrice))
                {
                    EnemyEquipmentManager.Instance.GetCheapestRandomWeaponOfType(Weapon.WeaponType.Halberd_2H, out WeaponData randomCheapestHalberd);
                    Template.Weapon_ID = randomCheapestHalberd.ItemId;
                }
                else
                    Template.Weapon_ID = randomHalberd.ItemId;
            }
            else
            {
                if(!EnemyEquipmentManager.Instance.GetRandomWeaponOfTypeForPrice(Weapon.WeaponType.Spear_2H, out WeaponData randomSpear, forPrice))
                {
                    EnemyEquipmentManager.Instance.GetCheapestRandomWeaponOfType(Weapon.WeaponType.Spear_2H, out WeaponData randomCheapestSpear);
                    Template.Weapon_ID = randomCheapestSpear.ItemId;
                }
                else
                    Template.Weapon_ID = randomSpear.ItemId;
            }

            if (Template.Weapon_ID == null)
                return forPrice;

            Item weapon = ResourcesPrefabManager.Instance.GetItemPrefab(Template.Weapon_ID.Value);
            return weapon.RawCurrentValue;
            }
            catch(Exception e)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@GiveTrogRandomWeaponForPrice: {e.Message}");
                return forPrice;
            }
        }

        public int SpawnTrogOfType(TroglodyteTypes type, int forPrice = 0, string characterUid = null, EnemyDefensiveStats defensiveStats = null)
        {
            int unusedMoney = forPrice;

            try
            {
                if(!TroglodyteTypesHelper.types.TryGetValue(type, out TroglodyteTypeData typeData))
                {
                    OutwardGameSettings.LogMessage($"TroglodyteTemplate@SpawnTrogOfType [price] provided incorrect trog type.");
                }

                Template.Health = typeData.Health;
                ApplyTroglodyteArmor(typeData);
                // shared applier; explicit override wins, then type-data profile, then built defaults.
                ApplyDefensiveStats(defensiveStats ?? typeData.DefensiveStats ?? BuildTrogDefensiveStats(type, typeData));

                if (Template.Weapon_ID == null)
                {
                    unusedMoney = GiveTrogRandomWeaponForPrice(typeData, forPrice);
                }

                if(type == TroglodyteTypes.Grenadier)
                    AddGrenadierAI();

                AssignSkills(type);
                ApplyTroglodyteDropTable(type);

                SpawnOrReset(characterUid);
            }
            catch(Exception e)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@SpawnTrogOfType: {e.Message} \n{e.StackTrace}");
            }

            return unusedMoney;
        }

        public void SpawnTrogOfType(TroglodyteTypes type, string characterUid = null, EnemyDefensiveStats defensiveStats = null)
        {
            try
            {
                if(!TroglodyteTypesHelper.types.TryGetValue(type, out TroglodyteTypeData typeData))
                {
                    OutwardGameSettings.LogMessage($"TroglodyteTemplate@SpawnTrogOfType provided incorrect trog type.");
                }

                Template.Health = typeData.Health;
                ApplyTroglodyteArmor(typeData);
                // shared applier; explicit override wins, then type-data profile, then built defaults.
                ApplyDefensiveStats(defensiveStats ?? typeData.DefensiveStats ?? BuildTrogDefensiveStats(type, typeData));

                if (Template.Weapon_ID == null)
                {
                    GiveTrogRandomWeapon(typeData);
                }

                if(type == TroglodyteTypes.Grenadier)
                    AddGrenadierAI();

                AssignSkills(type);
                ApplyTroglodyteDropTable(type);

                SpawnOrReset(characterUid);

            }
            catch(Exception e)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@SpawnTrogOfType: {e.Message}");
            }
        }

        private void ApplyTroglodyteArmor(TroglodyteTypeData typeData)
        {
            // Troglodyte cosmetic armors are Head-slot equipment. SideLoader.TryEquipItem uses the
            // item's own EquipSlot, but the template field must still be the matching one.
            if (typeData.ArmorId.HasValue && typeData.ArmorId.Value > 0)
                Template.Helmet_ID = typeData.ArmorId.Value;
        }

        private void ApplyTroglodyteDropTable(TroglodyteTypes type)
        {
            if (Template == null)
                return;

            if (TroglodyteDropTableCatalog.TryGet(type, out IEnemyDropTableDefinition definition))
                EnemyDropTableService.Apply(Template, definition);
        }

        private static EnemyDefensiveStats BuildTrogDefensiveStats(TroglodyteTypes type, TroglodyteTypeData typeData)
        {
            // Reusable per-type defaults (SOLID OCP). Developer can override via TroglodyteTypeData.DefensiveStats
            // or SpawnTrogOfType(..., overrideStats). 'no extra bandit stats' analogy; trog stats explicit.
            var s = new EnemyDefensiveStats { Health = typeData.Health, HealthRegen = 2f };
            switch (type)
            {
                case TroglodyteTypes.Simple:
                    s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; break;
                case TroglodyteTypes.Mana:
                    s.Resistances.Ethereal = 40f; s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; s.ImpactResist = 10f; break;
                case TroglodyteTypes.Armored:
                    s.Resistances.Physical = 20f; s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; s.ImpactResist = 30f; s.Protection = 9f; break;
                case TroglodyteTypes.Knight:
                    s.Resistances.Physical = 35f; s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; s.ImpactResist = 30f; break;
                case TroglodyteTypes.Grenadier:
                    s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; s.ImpactResist = 10f; break;
                case TroglodyteTypes.Annoying:
                    s.Resistances.Decay = 100f; s.Resistances.Electric = -40f;
                    s.StatusImmunity.Add("Poison"); s.StatusImmunity.Add("Bleeding"); s.StatusImmunity.Add("Burning"); break;
                case TroglodyteTypes.Archmage:
                    s.Resistances.Ethereal = 40f; s.Resistances.Decay = 40f; s.Resistances.Electric = -40f; s.ImpactResist = 25f; break;
            }
            return s;
        }

        public void AddGrenadierAI()
        {
            if(AddCombatAI)
            {
                SL_CharacterAIMelee_RegenaratingInventoryItems ai = new SL_CharacterAIMelee_RegenaratingInventoryItems();
                ai.RegenerationQuantity = 2;
                ai.ItemIdToRegenerate = 6600070; //oil

                Template.AI = ai;

                Template.AI.CanBlock = this.CanBlock;
                Template.AI.CanDodge = this.CanDodge;
            }

            AddCombatAI = false;
        }

        public void AssignSkills(TroglodyteTypes type)
        {
            switch(type)
            {
                case TroglodyteTypes.Mana:
                case TroglodyteTypes.Archmage:
                    {
                        // buff
                        int buffGrog = 8200702;
                        // debuff
                        int buffGurg = 8200701;
                        SkillsIds.Add(buffGrog);
                        SkillsIds.Add(buffGurg);

                        SkillsIds.Add(8300064);
                        SkillsIds.Add(8300063);
                        SkillsIds.Add(8300062);
                        SkillsIds.Add(8300061);
                        break;
                    }
                case TroglodyteTypes.Grenadier:
                    {
                        int bombThrowGarg = 8200700;

                        SkillsIds.Add(bombThrowGarg);
                        SkillsIds.Add(8300068);
                        SkillsIds.Add(8300060);
                        break;
                    }
                default:
                    break;
            }
        }

        protected override float DefaultHealthRegen => 2f;

        public override void ApplyStats()
        {
            Template.HealthRegen = DefaultHealthRegen;
            ApplyDefensiveStats();
        }

        protected override bool UsesTroglodyteVisuals => true;

        public override void ApplyCharacterVisuals()
        {
            if (VisualData == null || VisualData.SkinIndex != HumanVisualsFactory.TroglodyteSkinIndex)
                VisualData = HumanVisualsFactory.CreateTroglodyte();

            VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(VisualData);
            Template.CharacterVisualsData = VisualData;
        }
    }
}
