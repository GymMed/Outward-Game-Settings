using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enums;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    public class SkeletonTemplate : AnyWeaponEnemyTemplate
    {
        protected override bool AllowRestoreWeaponlessPoolSkills => false;

        public int backPackChance = 20;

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
                SkeletonTypesHelper.types.TryGetValue(type, out SkeletonTypeData typeData);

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

                SpawnOrReset(characterUid);
            }
            catch(Exception e)
            {
                OutwardGameSettings.LogMessage($"SkeletonTemplate@SpawnSkeletonOfType: {e.Message}");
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

        public override void ApplyStats()
        {
            Template.HealthRegen = 5;
        }

        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            if(Template.Helmet_ID == null)
            {
                Template.Helmet_ID = 3200031;
            }

            if(Template.Chest_ID == null)
            {
                Template.Chest_ID = 3200030;
            }

            if(Template.Boots_ID == null)
            {
                Template.Boots_ID = 3200032;
            }

            if(Template.Backpack_ID == null)
            {
                int randomBackPackChance = UnityEngine.Random.Range(0, 101);

                if (randomBackPackChance < backPackChance)
                {
                    EnemyEquipmentManager.Instance.SetRandomBagForPrice(this, forPriceAmount);
                    return;
                }
            }
        }
    }
}
