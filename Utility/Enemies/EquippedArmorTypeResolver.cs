using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Logging;
using System;

namespace OutwardGameSettings.Utility.Enemies
{
    /// <summary>
    /// Reusable armor-slot scanning shared by enemy subtype resolvers. Concrete resolvers supply
    /// only the armor-id to subtype mapping; slot priority and character/record traversal live here.
    /// </summary>
    public static class EquippedArmorTypeResolver
    {
        public static readonly EquipmentSlot.EquipmentSlotIDs[] DefaultArmorSlotPriority =
        {
            EquipmentSlot.EquipmentSlotIDs.Helmet,
            EquipmentSlot.EquipmentSlotIDs.Chest,
            EquipmentSlot.EquipmentSlotIDs.Foot
        };

        public delegate bool ArmorIdMatcher<T>(int itemId, out T type);

        public static bool TryResolveFromCharacterEquipment<T>(
            Character character,
            ArmorIdMatcher<T> matcher,
            out T type,
            EquipmentSlot.EquipmentSlotIDs[] slotPriority = null)
        {
            type = default;
            if (matcher == null)
                return false;

            try
            {
                CharacterEquipment equipment = character?.Inventory?.Equipment;
                if (equipment == null)
                    return false;

                EquipmentSlot.EquipmentSlotIDs[] slots = slotPriority ?? DefaultArmorSlotPriority;
                for (int i = 0; i < slots.Length; i++)
                {
                    EquipmentSlot slot = equipment.GetMatchingSlot(slots[i]);
                    if (slot == null || !slot.HasItemEquipped)
                        continue;

                    if (matcher(slot.EquippedItemID, out type))
                        return true;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EquippedArmorTypeResolver@TryResolveFromCharacterEquipment");
            }

            return false;
        }

        public static bool TryResolveFromRecordEquipment<T>(
            EnemySpawnRecord record,
            ArmorIdMatcher<T> matcher,
            out T type,
            EquipmentSlot.EquipmentSlotIDs[] slotPriority = null)
        {
            type = default;
            if (matcher == null)
                return false;

            try
            {
                if (record?.EquippedItems == null || record.EquippedItems.Count == 0)
                    return false;

                EquipmentSlot.EquipmentSlotIDs[] slots = slotPriority ?? DefaultArmorSlotPriority;
                for (int i = 0; i < slots.Length; i++)
                {
                    int slotId = (int)slots[i];
                    for (int j = 0; j < record.EquippedItems.Count; j++)
                    {
                        EnemySpawnEquipmentEntry entry = record.EquippedItems[j];
                        if (entry == null || entry.SlotId != slotId)
                            continue;

                        if (matcher(entry.ItemId, out type))
                            return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EquippedArmorTypeResolver@TryResolveFromRecordEquipment");
            }

            return false;
        }

        public static bool TryResolveFromName<T>(string name, out T type) where T : struct, Enum
        {
            type = default;
            if (string.IsNullOrEmpty(name))
                return false;

            try
            {
                foreach (T candidate in Enum.GetValues(typeof(T)))
                {
                    if (name.IndexOf(candidate.ToString(), StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        type = candidate;
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EquippedArmorTypeResolver@TryResolveFromName");
            }

            return false;
        }
    }
}
