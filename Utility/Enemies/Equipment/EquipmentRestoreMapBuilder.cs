using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.Restore;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// Builds the canonical slot-to-item map used by template restore, runtime restore and save
    /// migration. Duplicate hand entries for the same two-handed weapon collapse into the main
    /// hand, and a two-handed main hand removes the redundant off-hand entry.
    /// </summary>
    public static class EquipmentRestoreMapBuilder
    {
        public static Dictionary<EquipmentSlot.EquipmentSlotIDs, int> Build(
            IEnumerable<EnemySpawnEquipmentEntry> entries)
        {
            Dictionary<EquipmentSlot.EquipmentSlotIDs, int> desired =
                new Dictionary<EquipmentSlot.EquipmentSlotIDs, int>();

            if (entries == null)
                return desired;

            foreach (EnemySpawnEquipmentEntry entry in entries)
            {
                if (entry == null || entry.ItemId <= 0)
                    continue;

                if (!EquipmentSlotCompatibility.IsValidSlot(entry.SlotId))
                    continue;

                Item prefab = EquipmentPrefabLookup.Get(entry.ItemId);
                EquipmentSlot.EquipmentSlotIDs slot = EquipmentSlotResolver.Resolve(
                    (EquipmentSlot.EquipmentSlotIDs)entry.SlotId,
                    prefab);

                if (!EquipmentSlotCompatibility.IsValidSlot(slot))
                    continue;

                // Stable first-wins behaviour: records are captured in enum slot order, so a real
                // right-hand entry wins over a duplicated left-hand entry for the same weapon.
                if (!desired.ContainsKey(slot))
                    desired[slot] = entry.ItemId;
            }

            RemoveRedundantOffHand(desired);
            return desired;
        }

        public static void RemoveRedundantOffHand(
            Dictionary<EquipmentSlot.EquipmentSlotIDs, int> desired)
        {
            if (desired == null)
                return;

            if (!desired.TryGetValue(EquipmentSlot.EquipmentSlotIDs.RightHand, out int rightItemId))
                return;

            if (EquipmentHandPairPolicy.OwnsOffHand(rightItemId))
                desired.Remove(EquipmentSlot.EquipmentSlotIDs.LeftHand);
        }
    }
}
