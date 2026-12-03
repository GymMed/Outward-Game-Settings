using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Loot;
using OutwardGameSettings.Utility.Enemies.Loot.Catalogs;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using OutwardGameSettings.Utility.Enemies.Loot.Policies;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Logging;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    public class SkeletonTemplate : AnyWeaponEnemyTemplate
    {
        public int backPackChance = 20;
        private SkeletonTypes? _currentType;
        private EnemyDefensiveStats _currentDefensiveStats;

        public void SpawnRandomSkeleton(string characterUid = null)
        {
            int skeletonType = UnityEngine.Random.Range(0, Enum.GetValues(typeof(SkeletonTypes)).Length);
            SpawnSkeletonOfType((SkeletonTypes)skeletonType, characterUid);
        }

        public int SpawnRandomSkeletonForPrice(int equipmentPrice = 0, string characterUid = null)
        {
            int skeletonType = UnityEngine.Random.Range(0, Enum.GetValues(typeof(SkeletonTypes)).Length);
            return SpawnSkeletonOfType((SkeletonTypes)skeletonType, equipmentPrice, characterUid);
        }

        public void SpawnRandomSkeleton(List<Weapon.WeaponType> types, string characterUid = null)
        {
            int skeletonType = UnityEngine.Random.Range(0, Enum.GetValues(typeof(SkeletonTypes)).Length);
            SpawnSkeletonOfTypeWithWeaponTypes((SkeletonTypes)skeletonType, types, characterUid);
        }

        public int SpawnRandomSkeletonForPrice(List<Weapon.WeaponType> types, int equipmentPrice = 0, string characterUid = null)
        {
            int skeletonType = UnityEngine.Random.Range(0, Enum.GetValues(typeof(SkeletonTypes)).Length);
            return SpawnSkeletonOfTypeWithWeaponTypesForPrice((SkeletonTypes)skeletonType, types, equipmentPrice, characterUid);
        }

        public void SpawnSkeletonOfTypeWithWeaponTypes(SkeletonTypes type, List<Weapon.WeaponType> types, string characterUid = null)
        {
            TryToAssignWeaponTypesWithRandomWeapons(types);
            SpawnSkeletonOfTypeWeaponless(type, true, characterUid);
        }

        public int SpawnSkeletonOfTypeWithWeaponTypesForPrice(SkeletonTypes type, List<Weapon.WeaponType> types, int withMoney = 0, string characterUid = null)
        {
            TryToAssignWeaponTypesWithRandomWeapons(types, out int unusedMoney, withMoney);
            SpawnSkeletonOfTypeWeaponless(type, true, characterUid);
            return unusedMoney;
        }

        public void SpawnSkeletonOfTypeWeaponless(SkeletonTypes type, bool hasSkills = true, string characterUid = null)
        {
            try
            {
                if (!SkeletonTypesHelper.types.TryGetValue(type, out SkeletonTypeData typeData))
                    typeData = new SkeletonTypeData();

                _currentType = type;
                _currentDefensiveStats = typeData.DefensiveStats?.Clone();

                Template.Health = typeData.Health;
                Template.Helmet_ID = typeData.HelmetId;
                Template.Chest_ID = typeData.ChestId;
                Template.Boots_ID = typeData.BootsId;

                if (hasSkills)
                {
                    foreach (Weapon.WeaponType weaponType in weaponTypes)
                    {
                        int randomSkillsLearnCount = UnityEngine.Random.Range(1, 3);
                        if (!EnemySkillsManager.Instance.GetRandomSkillsOfWeaponType(weaponType, out List<int> skillsIds, randomSkillsLearnCount))
                            continue;

                        SkillsIds.UnionWith(skillsIds);
                    }
                }

                ApplySkeletonWeaponDropPolicy();
                SpawnOrReset(characterUid);
            }
            catch (Exception e)
            {
                LogService.LogException(e, "SkeletonTemplate@SpawnSkeletonOfTypeWeaponless");
            }
        }

        public int SpawnSkeletonOfType(SkeletonTypes type, int equipmentPrice = 0, string characterUid = null)
        {
            HasNotFoundWeaponsAndAssignedRandomForPrice(out int unusedMoney, equipmentPrice);
            SpawnSkeletonOfTypeWeaponless(type, true, characterUid);
            return unusedMoney;
        }

        public void SpawnSkeletonOfType(SkeletonTypes type, string characterUid = null)
        {
            HasNotFoundWeaponsAndAssignedRandom();
            SpawnSkeletonOfTypeWeaponless(type, true, characterUid);
        }

        public override EnemyDefensiveStats DefensiveStats => _currentDefensiveStats;

        public override void PrepareRestoreSpawn(EnemySpawnRecord record)
        {
            base.PrepareRestoreSpawn(record);

            try
            {
                _currentType = ResolveSkeletonType(record);

                // Prefer the saved stats (applied to the template by the base restore) so a later
                // ApplyStats/re-registration cannot fall back to type defaults and clobber them.
                if (_currentType.HasValue && _currentDefensiveStats == null)
                {
                    _currentDefensiveStats = record?.DefensiveStats?.Clone();
                    if (_currentDefensiveStats == null
                        && SkeletonTypesHelper.types.TryGetValue(_currentType.Value, out SkeletonTypeData typeData))
                    {
                        _currentDefensiveStats = typeData.DefensiveStats?.Clone();
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SkeletonTemplate@PrepareRestoreSpawn");
            }
        }

        protected override void ApplyDropTables()
        {
            try
            {
                if (Template == null)
                    return;

                SkeletonTypes type = _currentType ?? ResolveSkeletonType(null);
                _currentType = type;
                ApplySkeletonDropTable(type);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SkeletonTemplate@ApplyDropTables");
            }
        }

        private SkeletonTypes ResolveSkeletonType(EnemySpawnRecord record)
        {
            if (SkeletonTypeResolver.TryResolve(Character, record, Template, record?.SpawnName ?? Template?.Name, out SkeletonTypes resolved))
                return resolved;

            return _currentType ?? SkeletonTypes.Simple;
        }

        protected virtual float RandomVisualChancePercent => 20f;

        public override void ApplyCharacterVisuals()
        {
            if (VisualData != null)
            {
                VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(VisualData);
                Template.CharacterVisualsData = VisualData;
                return;
            }

            float roll = UnityEngine.Random.Range(0f, 100f);
            VisualData = roll < RandomVisualChancePercent
                ? HumanVisualsFactory.CreateRandomHuman()
                : HumanVisualsFactory.CreateBasicHuman();

            VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(VisualData);
            Template.CharacterVisualsData = VisualData;
        }

        public override void ApplyStats()
        {
            Template.HealthRegen = DefaultHealthRegen;
            ApplyDefensiveStats(_currentDefensiveStats);
        }

        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            if (Template.Helmet_ID == null)
                Template.Helmet_ID = 3200031;

            if (Template.Chest_ID == null)
                Template.Chest_ID = 3200030;

            if (Template.Boots_ID == null)
                Template.Boots_ID = 3200032;

            if (Template.Backpack_ID == null)
            {
                int randomBackPackChance = UnityEngine.Random.Range(0, 101);
                if (randomBackPackChance < backPackChance)
                {
                    EnemyEquipmentManager.Instance.SetRandomBagForPrice(this, forPriceAmount);
                    return;
                }
            }
        }

        protected override void ApplyWeaponDropPolicy()
        {
            // Skeleton weapon drop policy is applied with skeleton-specific context.
        }

        private void ApplySkeletonWeaponDropPolicy()
        {
            if (Template == null)
                return;

            int weaponId = Template.Weapon_ID ?? 0;
            int partyGoldWorth = 0;
            try { partyGoldWorth = CharacterHelpers.GetLobbiesSilverWorth(); } catch { partyGoldWorth = 0; }

            WeaponDropContext context = new WeaponDropContext
            {
                Faction = Template.Faction ?? Character.Factions.Mercs,
                WeaponItemId = weaponId,
                DefaultWeaponItemId = null,
                IsRandomizedWeapon = false,
                PartyGoldWorth = partyGoldWorth
            };

            Template.DropWeapons = WeaponDropPolicy.Instance.ShouldDropWeapon(context);
        }

        private void ApplySkeletonDropTable(SkeletonTypes type)
        {
            if (Template == null)
                return;

            if (SkeletonDropTableCatalog.TryGet(type, out var definition))
                EnemyDropTableService.Apply(Template, definition);
        }
    }
}
