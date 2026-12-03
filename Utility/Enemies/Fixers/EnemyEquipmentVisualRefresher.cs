using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Logging;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// OGS fallback for OCD/SEP equipment-visual refresh when SEP/OCD is absent.
    /// Safety-first: never displaces another equipped item (prevents loot/pouch leaks).
    /// </summary>
    internal static class EnemyEquipmentVisualRefresher
    {
        private static readonly EquipmentSlot.EquipmentSlotIDs[] Slots =
        {
            EquipmentSlot.EquipmentSlotIDs.RightHand,
            EquipmentSlot.EquipmentSlotIDs.LeftHand,
            EquipmentSlot.EquipmentSlotIDs.Helmet,
            EquipmentSlot.EquipmentSlotIDs.Chest,
            EquipmentSlot.EquipmentSlotIDs.Foot,
            EquipmentSlot.EquipmentSlotIDs.Back,
        };

        public static void Refresh(Character character)
        {
            if (character == null || character.Inventory?.Equipment == null)
                return;

            if (!EnemyModCompatibility.ShouldApplyOgsAnimationFix(character))
                return;

            RefreshEquipmentVisuals(character);
            ApplyTroglodyteModelMaintenance(character);
        }

        /// <summary>
        /// Re-registers equipped visuals only when safe.
        /// If a slot already has a different equipped item, skip to avoid EquipmentSlot.Equip moving it to pouch.
        /// </summary>
        public static void RefreshEquipmentVisuals(Character character)
        {
            if (character == null || character.Inventory?.Equipment == null)
                return;

            bool headWasActive = character.Visuals?.Head != null && character.Visuals.Head.gameObject.activeSelf;
            try
            {
                foreach (EquipmentSlot.EquipmentSlotIDs slotId in Slots)
                {
                    try
                    {
                        global::Equipment equip = GetEquipmentInSlot(character, slotId);
                        if (equip == null || !equip.UsesVisuals)
                            continue;

                        Transform slotTransform = equip.transform.parent;
                        EquipmentSlot equipmentSlot = slotTransform != null ? slotTransform.GetComponent<EquipmentSlot>() : null;
                        if (equipmentSlot == null)
                            continue;

                        if (equipmentSlot.EquippedItem == equip)
                            continue;

                        // Unsafe case: slot has another equipped item. ForceUpdateParentChange -> OnUpdateEquip
                        // -> slot.Equip can move that item to pouch/lootable. Skip.
                        if (equipmentSlot.EquippedItem != null)
                        {
#if DEBUG
                            OutwardGameSettings.LogMessage(
                                $"EnemyEquipmentVisualRefresher@RefreshEquipmentVisuals skipped unsafe refresh uid='{character.UID}' slot={slotId} item={equip.ItemID} equipped={equipmentSlot.EquippedItem.ItemID}");
#endif
                            continue;
                        }

                        equip.ForceUpdateParentChange();
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemyEquipmentVisualRefresher@RefreshEquipmentVisuals re-equipped uid='{character.UID}' slot={slotId} item={equip.ItemID}");
#endif
                    }
                    catch (Exception ex)
                    {
                        LogService.LogException(ex, $"EnemyEquipmentVisualRefresher@RefreshEquipmentVisuals slot={slotId}");
                    }
                }
            }
            finally
            {
                try
                {
                    if (character.Visuals?.Head != null)
                        character.Visuals.Head.gameObject.SetActive(headWasActive);
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemyEquipmentVisualRefresher@RefreshEquipmentVisuals.RestoreHead");
                }
            }
        }

        /// <summary>
        /// Reapplies troglodyte base model visibility when OCD/SEP is absent.
        /// Cheap for non-trogs (single hierarchy lookup, no repeated polling expected).
        /// </summary>
        public static void ApplyTroglodyteModelMaintenance(Character character)
        {
            try
            {
                if (character == null)
                    return;

                if (!EnemyModCompatibility.ShouldApplyOgsAnimationFix(character))
                    return;

                if (!IsLikelyTroglodyte(character))
                    return;

                if (!TroglodyteModelVisualHelper.TryGetModelObject(character, out _))
                    return;

                TroglodyteTypes type = TroglodyteTypeResolver.Resolve(character, null, character.Name ?? character.name);
                TroglodyteModelVisibilityPolicy.Apply(character, type);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemyEquipmentVisualRefresher@ApplyTroglodyteModelMaintenance");
            }
        }

        private static bool IsLikelyTroglodyte(Character character)
        {
            try
            {
                if (character?.Visuals?.VisualData != null && character.Visuals.VisualData.SkinIndex == HumanVisualsFactory.TroglodyteSkinIndex)
                    return true;

                string name = character?.Name ?? character?.name ?? string.Empty;
                return name.IndexOf("troglodyte", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("trog", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemyEquipmentVisualRefresher@IsLikelyTroglodyte");
                return false;
            }
        }

        private static global::Equipment GetEquipmentInSlot(Character character, EquipmentSlot.EquipmentSlotIDs slot)
        {
            try
            {
                CharacterInventory inventory = character?.Inventory;
                CharacterEquipment eq = inventory?.Equipment;
                if (eq == null)
                    return null;

                Transform slotTransform = eq.GetMatchingEquipmentSlotTransform(slot);
                if (slotTransform == null)
                    return null;

                foreach (Transform child in slotTransform)
                {
                    global::Equipment equip = child.GetComponent<global::Equipment>();
                    if (equip != null)
                        return equip;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemyEquipmentVisualRefresher@GetEquipmentInSlot");
            }

            return null;
        }
    }
}
