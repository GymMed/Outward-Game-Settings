using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enemies.Restore.Policies;
using OutwardGameSettings.Utility.Enums;
using SideLoader;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    public class BanditTemplate : AnyWeaponEnemyTemplate
    {
        public int backPackChance = 20;

        /// <summary>
        /// Bandits must never receive the Troglodyte-only cosmetic armors. If no armor matches the
        /// budget, the cheapest allowed armor is used instead of retrying forever.
        /// </summary>
        private static EquipmentSelectionOptions BanditArmorOptions => BanditArmorPolicy.Instance.SelectionOptions;

        /// <summary>Bandit armor policy (DIP, OCP). Never Troglodyte-only armor.</summary>
        public override IArmorSelectionPolicy ArmorSelectionPolicy
            => BanditArmorPolicy.Instance;

        public void SpawnBandit(List<Weapon.WeaponType> types, bool hasSkills = true, string characterUid = null)
        {
            TryToAssignWeaponTypesWithRandomWeapons(types);
            SpawnWithRandomEquipmentAndSkills(hasSkills, characterUid);
        }

        public int SpawnBandit(List<Weapon.WeaponType> types, bool hasSkills, int forPrice, string characterUid = null)
        {
            TryToAssignWeaponTypesWithRandomWeapons(types, out int unusedMoney, forPrice);
            return SpawnWithRandomEquipmentAndSkillsForPrice(hasSkills, unusedMoney, characterUid);
        }

        public void SpawnBandit(bool hasSkills = true, string characterUid = null)
        {
            HasNotFoundWeaponsAndAssignedRandom();
            SpawnWithRandomEquipmentAndSkills(hasSkills, characterUid);
        }

        public int SpawnBandit(bool hasSkills, int forPrice, string characterUid = null)
        {
            HasNotFoundWeaponsAndAssignedRandomForPrice(out int unusedMoney, forPrice);
            return SpawnWithRandomEquipmentAndSkillsForPrice(hasSkills, unusedMoney, characterUid);
        }

        public int SpawnWithRandomEquipmentAndSkillsForPrice(bool hasSkills = true, int forPrice = 0, string characterUid = null)
        {
            try
            {
                int unusedMoney = EnemyEquipmentManager.Instance.SetRandomEquipmentForPrice(this, forPrice, BanditArmorOptions);

                if (hasSkills)
                {
                    foreach (Weapon.WeaponType weaponType in weaponTypes)
                    {
                        if (!EnemySkillsManager.Instance.GetRandomSkills(weaponType, out List<int> skillsIds))
                            continue;

                        SkillsIds.UnionWith(skillsIds);
                    }
                }

                SpawnOrReset(characterUid);
                return unusedMoney;
            }
            catch (Exception e)
            {
                OutwardGameSettings.LogMessage($"BanditTemplate@SpawnBandit: {e.Message}");
                return forPrice;
            }
        }

        public void SpawnWithRandomEquipmentAndSkills(bool hasSkills = true, string characterUid = null)
        {
            try
            {
                EnemyEquipmentManager.Instance.SetRandomEquipment(this, BanditArmorOptions);

                if (hasSkills)
                {
                    foreach (Weapon.WeaponType weaponType in weaponTypes)
                    {
                        if (!EnemySkillsManager.Instance.GetRandomSkills(weaponType, out List<int> skillsIds))
                            continue;

                        SkillsIds.UnionWith(skillsIds);
                    }
                }

                SpawnOrReset(characterUid);
            }
            catch (Exception e)
            {
                OutwardGameSettings.LogMessage($"BanditTemplate@SpawnBandit: {e.Message}");
            }
        }

        public override void ApplyStats()
        {
            if(Health == null)
            {
                int health = UnityEngine.Random.Range(100, 600);
                Template.Health = health;
                Health = health;
            }
            base.ApplyStats();
        }


        public override void ApplyCharacterVisuals()
        {
            if (this.VisualData != null)
            {
                Template.CharacterVisualsData = VisualData;
                return;
            }

            VisualData = new SL_Character.VisualData();

            int randomRace = UnityEngine.Random.Range(0, RacesHelper.races.Count);

            VisualData.SkinIndex = randomRace;

            int randomGender = UnityEngine.Random.Range(0, 2);

            RacesHelper.races.TryGetValue((Races)randomRace, out RaceData race);

            VisualData.Gender = (Character.Gender)randomGender;
            GenderData raceGenderData = race.GetGender((Character.Gender)randomGender);

            int randomHairStyle = UnityEngine.Random.Range(0, raceGenderData.TotalHairStyles);
            VisualData.HairStyleIndex = randomHairStyle;

            int randomHairColor = UnityEngine.Random.Range(0, raceGenderData.TotalHairColors);
            VisualData.HairColorIndex = randomHairColor;

            int randomHeadVariation = UnityEngine.Random.Range(0, raceGenderData.TotalHeadVariations);
            VisualData.HeadVariationIndex = randomHeadVariation;

            Template.CharacterVisualsData = VisualData;
        }

        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            if(Template.Helmet_ID == null &&
                Template.Chest_ID == null &&
                Template.Boots_ID == null
                )
            {
                EnemyEquipmentManager.Instance.SetRandomEquipmentForPrice(this, forPriceAmount, BanditArmorOptions);
            }

            if(Template.Backpack_ID == null)
            {
                int randomBackPackChance = UnityEngine.Random.Range(0, 101);

                if(randomBackPackChance < backPackChance)
                {
                    EnemyEquipmentManager.Instance.SetRandomBag(this);
                    return;
                }
            }
        }

        /// <summary>
        /// Legacy saves can contain Troglodyte-only cosmetic armor IDs on bandits. Repair those
        /// entries before spawn so the template and the runtime state sync use the same allowed armor.
        /// </summary>
        protected override void ApplyRestoreEquipment(EnemySpawnRecord record)
        {
            SanitizeReservedArmorEntries(record);
            base.ApplyRestoreEquipment(record);
        }

        protected override void ApplyRestoreEquipmentSlot(int slotId, int itemId)
        {
            if (itemId <= 0 || Template == null)
                return;

            // Shared policy (DIP): reserved Troglodyte armor on a bandit is disallowed.
            if (ArmorSelectionPolicy.IsAllowed(itemId))
            {
                base.ApplyRestoreEquipmentSlot(slotId, itemId);
                return;
            }

            if (ArmorSelectionPolicy.TryReplace(itemId, slotId, out int replacementId))
                base.ApplyRestoreEquipmentSlot(slotId, replacementId);
            // cannot restore disallowed armor; do NOT clear existing field / destroy original model.
        }

        private static void SanitizeReservedArmorEntries(EnemySpawnRecord record)
        {
            if (record?.EquippedItems == null)
                return;

            foreach (EnemySpawnEquipmentEntry entry in record.EquippedItems)
            {
                if (entry == null || !BanditArmorPolicy.Instance.IsAllowed(entry.ItemId))
                    continue;

                int originalId = entry.ItemId;
                if (BanditArmorPolicy.Instance.TryReplace(entry.ItemId, entry.SlotId, out int replacementId))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"BanditTemplate@SanitizeReservedArmorEntries replaced uid='{record.SpawnedCharacterUID}' slot={entry.SlotId} itemId={originalId} with={replacementId}");
#endif
                    entry.ItemId = replacementId;
                }
                else
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"BanditTemplate@SanitizeReservedArmorEntries dropped uid='{record.SpawnedCharacterUID}' slot={entry.SlotId} itemId={originalId}");
#endif
                    entry.ItemId = 0;
                }
            }
        }

        private static bool TryGetAllowedArmorReplacement(int slotId, out int replacementId)
        {
            replacementId = 0;

            EquipmentSlot.EquipmentSlotIDs slot = (EquipmentSlot.EquipmentSlotIDs)slotId;
            if (!IsBanditArmorSlot(slot))
                return false;

            if (!EnemyEquipmentManager.Instance.GetRandomArmorOfType(slot, out ArmorData replacement, BanditArmorOptions))
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"BanditTemplate@TryGetAllowedArmorReplacement no allowed armor slot={slot}");
#endif
                return false;
            }

            replacementId = replacement.ItemId;
            return true;
        }

        private static bool IsBanditArmorSlot(EquipmentSlot.EquipmentSlotIDs slot)
            => slot == EquipmentSlot.EquipmentSlotIDs.Helmet
                || slot == EquipmentSlot.EquipmentSlotIDs.Chest
                || slot == EquipmentSlot.EquipmentSlotIDs.Foot;
    }
}
