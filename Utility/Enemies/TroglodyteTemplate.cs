using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Loot;
using OutwardGameSettings.Utility.Enemies.Loot.Catalogs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using OutwardGameSettings.Utility.Enemies.Loot.Policies;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using SideLoader;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    public class TroglodyteTemplate : EnemyTemplate
    {
        public int chanceForRandomWeapon = 20;
        private bool _usedRandomNonDefaultWeapon;
        private int? _defaultWeaponItemId;
        private TroglodyteTypes _troglodyteType = TroglodyteTypes.Simple;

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
                _defaultWeaponItemId = typeData.WeaponId;
                _usedRandomNonDefaultWeapon = false;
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

                _defaultWeaponItemId = typeData.WeaponId;
                _usedRandomNonDefaultWeapon = !typeData.WeaponId.HasValue || Template.Weapon_ID != typeData.WeaponId.Value;
            }
        }

        public int GiveTrogRandomWeaponForPrice(TroglodyteTypeData typeData, int forPrice = 0)
        {
            try
            {
                int useDefaultDice = UnityEngine.Random.Range(0, 100);

                if (typeData.WeaponId != null && useDefaultDice < 100 - chanceForRandomWeapon)
                {
                    Template.Weapon_ID = typeData.WeaponId;
                    _defaultWeaponItemId = typeData.WeaponId;
                    _usedRandomNonDefaultWeapon = false;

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
                    if (!EnemyEquipmentManager.Instance.GetRandomWeaponOfTypeForPrice(Weapon.WeaponType.Spear_2H, out WeaponData randomSpear, forPrice))
                    {
                        EnemyEquipmentManager.Instance.GetCheapestRandomWeaponOfType(Weapon.WeaponType.Spear_2H, out WeaponData randomCheapestSpear);
                        Template.Weapon_ID = randomCheapestSpear.ItemId;
                    }
                    else
                        Template.Weapon_ID = randomSpear.ItemId;
                }

                _defaultWeaponItemId = typeData.WeaponId;
                _usedRandomNonDefaultWeapon = !typeData.WeaponId.HasValue || Template.Weapon_ID != typeData.WeaponId.Value;

                if (Template.Weapon_ID == null)
                    return forPrice;

                Item weapon = ResourcesPrefabManager.Instance.GetItemPrefab(Template.Weapon_ID.Value);
                return weapon.RawCurrentValue;
            }
            catch (Exception e)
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
                _troglodyteType = type;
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
                ApplyTroglodyteWeaponDropPolicy(typeData, type);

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
                _troglodyteType = type;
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
                ApplyTroglodyteWeaponDropPolicy(typeData, type);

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

        protected override void ApplyWeaponDropPolicy()
        {
            // Troglodyte weapon drop policy is applied in SpawnTrogOfType with trog-specific context.
        }

        private void ApplyTroglodyteWeaponDropPolicy(TroglodyteTypeData typeData, TroglodyteTypes type)
        {
            if (Template == null)
                return;

            if (_defaultWeaponItemId == null)
                _defaultWeaponItemId = typeData.WeaponId;

            int weaponId = Template.Weapon_ID ?? 0;
            bool isRandomNonDefault = _usedRandomNonDefaultWeapon;
            if (!isRandomNonDefault && _defaultWeaponItemId.HasValue && weaponId > 0)
                isRandomNonDefault = weaponId != _defaultWeaponItemId.Value;

            int partyGoldWorth = 0;
            try { partyGoldWorth = CharacterHelpers.GetLobbiesSilverWorth(); } catch { partyGoldWorth = 0; }

            WeaponDropContext context = new WeaponDropContext
            {
                Faction = Template.Faction ?? Character.Factions.Tuanosaurs,
                WeaponItemId = weaponId,
                DefaultWeaponItemId = _defaultWeaponItemId,
                IsRandomizedWeapon = isRandomNonDefault,
                PartyGoldWorth = partyGoldWorth
            };

            Template.DropWeapons = WeaponDropPolicy.Instance.ShouldDropWeapon(context);
        }

        protected override void ApplyDropTables()
        {
            try
            {
                if (Template == null)
                    return;

                // PrepareRestoreSpawn (restore) and SpawnTrogOfType (normal) resolve and store the
                // type before this hook runs. Use it directly so restore doesn't lose record-based
                // inference by re-resolving without the record.
                ApplyTroglodyteDropTable(_troglodyteType);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@ApplyDropTables: {ex.Message}");
            }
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
            // Troglodytes use TrogPlayerPrefab (SkinIndex -999) for armor/model compatibility.
            // Do not switch to human NewPlayerPrefab visuals: trog armors render over human visuals.
            if (VisualData == null || VisualData.SkinIndex != HumanVisualsFactory.TroglodyteSkinIndex)
                VisualData = HumanVisualsFactory.CreateTroglodyte();

            VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(VisualData);
            Template.CharacterVisualsData = VisualData;
        }

        public override void PrepareRestoreSpawn(EnemySpawnRecord record)
        {
            base.PrepareRestoreSpawn(record);
            try
            {
                _troglodyteType = ResolveTroglodyteType(null, record);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@PrepareRestoreSpawn: {ex.Message}");
            }
        }

        protected override void OnCharacterSpawned(Character character, bool isRestoreSpawn)
        {
            try
            {
                RefreshTroglodyteTypeAndModel(character);
                if (EnemyWaveManager.Instance != null)
                    EnemyWaveManager.Instance.StartCoroutine(ApplyModelVisibilityDelayed(character));
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@OnCharacterSpawned: {ex.Message}");
            }
        }

        private System.Collections.IEnumerator ApplyModelVisibilityDelayed(Character character)
        {
            for (int i = 0; i < 24; i++)
            {
                yield return new UnityEngine.WaitForSeconds(0.25f);
                if (character == null)
                    yield break;
                RefreshTroglodyteTypeAndModel(character);
            }
        }

        private void RefreshTroglodyteTypeAndModel(Character character)
        {
            _troglodyteType = ResolveTroglodyteType(character, null);
            TroglodyteModelVisibilityPolicy.Apply(character, _troglodyteType);
        }

        private TroglodyteTypes ResolveTroglodyteType(Character character, EnemySpawnRecord record)
        {
            try
            {
                if (TroglodyteTypeResolver.TryResolve(character, record, record?.SpawnName ?? Template?.Name, out TroglodyteTypes resolved))
                    return resolved;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"TroglodyteTemplate@ResolveTroglodyteType: {ex.Message}");
            }

            return _troglodyteType;
        }
    }
}
