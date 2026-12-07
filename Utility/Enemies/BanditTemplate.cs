using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Loot;
using OutwardGameSettings.Utility.Enemies.Loot.Catalogs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enemies.Restore.Policies;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;
using System.Collections.Generic;
using UnityEngine;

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

        /// <summary>Bandit armor policy (DIP, OCP). No Troglodyte-only or empty visual armor.</summary>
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
                LogService.LogException(e, "BanditTemplate@SpawnWithRandomEquipmentAndSkillsForPrice");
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
                LogService.LogException(e, "BanditTemplate@SpawnWithRandomEquipmentAndSkills");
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


        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            EnsureArmorSlot(EquipmentSlot.EquipmentSlotIDs.Helmet, ref forPriceAmount);
            EnsureArmorSlot(EquipmentSlot.EquipmentSlotIDs.Chest, ref forPriceAmount);
            EnsureArmorSlot(EquipmentSlot.EquipmentSlotIDs.Foot, ref forPriceAmount);

            if (Template.Backpack_ID == null)
            {
                int randomBackPackChance = UnityEngine.Random.Range(0, 101);
                if (randomBackPackChance < backPackChance)
                    EnemyEquipmentManager.Instance.SetRandomBag(this);
            }
        }

        private void EnsureArmorSlot(EquipmentSlot.EquipmentSlotIDs slot, ref int forPriceAmount)
        {
            if (Template == null || EnemyEquipmentManager.Instance == null)
                return;

            if (HasArmorSlot(slot))
                return;

            bool found;
            ArmorData armor;

            if (forPriceAmount > 0)
            {
                found = EnemyEquipmentManager.Instance.GetRandomArmorOfTypeForPrice(slot, out armor, forPriceAmount, EnemyEquipmentManager.Instance.GetMinPrice(forPriceAmount), BanditArmorOptions);
                if (!found)
                    found = EnemyEquipmentManager.Instance.GetRandomArmorOfType(slot, out armor, BanditArmorOptions);
            }
            else
            {
                found = EnemyEquipmentManager.Instance.GetRandomArmorOfType(slot, out armor, BanditArmorOptions);
            }

            if (!found)
            {
                OutwardGameSettings.LogMessage($"BanditTemplate@EnsureArmorSlot failed to fill slot={slot} name='{Name}' price={forPriceAmount}");
                return;
            }

            AssignArmorSlot(slot, armor.ItemId);
            if (forPriceAmount > 0)
                forPriceAmount = Mathf.Clamp(forPriceAmount - armor.GoldValue, 0, forPriceAmount);
        }

        private bool HasArmorSlot(EquipmentSlot.EquipmentSlotIDs slot)
        {
            switch (slot)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                    return Template.Helmet_ID.HasValue && Template.Helmet_ID.Value > 0;
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                    return Template.Chest_ID.HasValue && Template.Chest_ID.Value > 0;
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                    return Template.Boots_ID.HasValue && Template.Boots_ID.Value > 0;
                default:
                    return true;
            }
        }

        private void AssignArmorSlot(EquipmentSlot.EquipmentSlotIDs slot, int itemId)
        {
            switch (slot)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                    Template.Helmet_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                    Template.Chest_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                    Template.Boots_ID = itemId;
                    break;
            }
        }

        /// <summary>
        /// Legacy saves/corrupted state can contain disallowed armor IDs on bandits (troglodyte-only
        /// cosmetics or empty visual placeholders). Repair those entries before spawn so template
        /// and runtime state sync use the same allowed armor.
        /// </summary>
        protected override void ApplyRestoreEquipment(EnemySpawnRecord record)
        {
            SanitizeForbiddenArmorEntries(record);
            base.ApplyRestoreEquipment(record);
        }

        protected override void ApplyRestoreEquipmentSlot(EquipmentSlot.EquipmentSlotIDs slot, int itemId)
        {
            if (itemId <= 0 || Template == null)
                return;

            // Shared policy (DIP): reserved Troglodyte armor on a bandit is disallowed.
            if (ArmorSelectionPolicy.IsAllowed(itemId))
            {
                base.ApplyRestoreEquipmentSlot(slot, itemId);
                return;
            }

            if (ArmorSelectionPolicy.TryReplace(itemId, (int)slot, out int replacementId))
                base.ApplyRestoreEquipmentSlot(slot, replacementId);
            // cannot restore disallowed armor; do NOT clear existing field / destroy original model.
        }

        private static void SanitizeForbiddenArmorEntries(EnemySpawnRecord record)
        {
            if (record?.EquippedItems == null)
                return;

            foreach (EnemySpawnEquipmentEntry entry in record.EquippedItems)
            {
                if (entry == null || BanditArmorPolicy.Instance.IsAllowed(entry.ItemId))
                    continue;

                int originalId = entry.ItemId;
                if (BanditArmorPolicy.Instance.TryReplace(originalId, entry.SlotId, out int replacementId) && replacementId > 0)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"BanditTemplate@SanitizeForbiddenArmorEntries replaced uid='{record.SpawnedCharacterUID}' slot={entry.SlotId} itemId={originalId} with={replacementId}");
#endif
                    entry.ItemId = replacementId;
                }
                else
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"BanditTemplate@SanitizeForbiddenArmorEntries dropped uid='{record.SpawnedCharacterUID}' slot={entry.SlotId} itemId={originalId}");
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

        protected override void ApplyDropTables()
        {
            try
            {
                if (Template == null)
                    return;

                // Bandit Lieutenant main loot (DT_BanditMelee_Chersonese_Med).
                // IncludeEnemyDropTables / ExcludeSilverFromDropTables are enforced by EnemyDropTableService/Applier.
                if (BanditDropTableCatalog.TryGet(out IEnemyDropTableDefinition definition))
                    EnemyDropTableService.Apply(Template, definition);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "BanditTemplate@ApplyDropTables");
            }
        }
    }
}
