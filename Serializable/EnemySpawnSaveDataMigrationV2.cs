using OutwardGameSettings.Utility.Enemies.Equipment;
using OutwardGameSettings.Utility.Logging;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    /// <summary>
    /// Schema v2 cleanup for documents produced by the early enemy-restore path.
    ///
    /// This is cleanup, not the correctness fix: it repairs already-persisted records that
    /// accumulated duplicate two-handed hand entries and pouch copies of equipped items. New
    /// saves are kept correct by the canonical capture/restore paths.
    /// </summary>
    public static class EnemySpawnSaveDataMigrationV2
    {
        public const int Version = 2;

        public static bool Apply(EnemySpawnSaveData data)
        {
            if (data?.Records == null)
                return false;

            int repaired = 0;
            for (int i = 0; i < data.Records.Count; i++)
            {
                try
                {
                    if (RepairRecord(data.Records[i]))
                        repaired++;
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, $"EnemySpawnSaveDataMigrationV2@Apply recordIndex={i}");
                }
            }

            if (repaired > 0)
                LogService.LogInfo($"EnemySpawnSaveDataMigrationV2@Apply repaired {repaired} record(s)");

            return repaired > 0;
        }

        private static bool RepairRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return false;

            bool changed = CanonicalizeEquipment(record);
            changed |= RemoveEquippedPouchCopies(record);
            return changed;
        }

        private static bool CanonicalizeEquipment(EnemySpawnRecord record)
        {
            if (record.EquippedItems == null)
                return false;

            Dictionary<EquipmentSlot.EquipmentSlotIDs, int> desired =
                EquipmentRestoreMapBuilder.Build(record.EquippedItems);

            List<EnemySpawnEquipmentEntry> repaired = new List<EnemySpawnEquipmentEntry>(desired.Count);
            List<EquipmentSlot.EquipmentSlotIDs> slots =
                new List<EquipmentSlot.EquipmentSlotIDs>(desired.Keys);
            slots.Sort((left, right) => ((int)left).CompareTo((int)right));

            for (int i = 0; i < slots.Count; i++)
            {
                repaired.Add(new EnemySpawnEquipmentEntry
                {
                    SlotId = (int)slots[i],
                    ItemId = desired[slots[i]]
                });
            }

            if (SameEntries(record.EquippedItems, repaired))
                return false;

            record.EquippedItems = repaired;
            return true;
        }

        private static bool SameEntries(
            List<EnemySpawnEquipmentEntry> existing,
            List<EnemySpawnEquipmentEntry> repaired)
        {
            if (existing == null || existing.Count != repaired.Count)
                return false;

            for (int i = 0; i < existing.Count; i++)
            {
                EnemySpawnEquipmentEntry left = existing[i];
                EnemySpawnEquipmentEntry right = repaired[i];

                if (left == null || right == null)
                    return false;

                if (left.SlotId != right.SlotId || left.ItemId != right.ItemId)
                    return false;
            }

            return true;
        }

        private static bool RemoveEquippedPouchCopies(EnemySpawnRecord record)
        {
            if (record.PouchItems == null || record.PouchItems.Count == 0)
                return false;

            HashSet<int> equippedIds = new HashSet<int>();
            if (record.EquippedItems != null)
            {
                for (int i = 0; i < record.EquippedItems.Count; i++)
                {
                    EnemySpawnEquipmentEntry entry = record.EquippedItems[i];
                    if (entry != null && entry.ItemId > 0)
                        equippedIds.Add(entry.ItemId);
                }
            }

            if (equippedIds.Count == 0)
                return false;

            int before = record.PouchItems.Count;
            record.PouchItems.RemoveAll(item =>
                item == null || item.ItemId <= 0 || equippedIds.Contains(item.ItemId));

            return record.PouchItems.Count != before;
        }
    }
}
