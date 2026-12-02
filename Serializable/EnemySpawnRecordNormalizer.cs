using OutwardGameSettings.Utility.Enums;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    /// <summary>
    /// Repairs legacy or partially written spawn records before they are used for restoration.
    /// Normalization is deliberately conservative: unknown values are left for the restore path
    /// to infer rather than being replaced with a guessed archetype.
    /// </summary>
    public static class EnemySpawnRecordNormalizer
    {
        private const float MinScale = 0.1f;
        private const float MaxScale = 10f;
        private const float FloatTolerance = 0.00001f;

        public static bool Normalize(EnemySpawnRecord record)
        {
            if (record == null)
                return false;

            bool changed = false;

            changed |= NormalizeWaveType(record);
            changed |= NormalizeAIType(record);
            changed |= NormalizeScale(record);
            changed |= NormalizeVitals(record);
            changed |= NormalizeEquipment(record);
            changed |= NormalizeSkills(record);
            changed |= NormalizePouchItems(record);
            changed |= NormalizeDeadState(record);

            return changed;
        }

        private static bool NormalizeWaveType(EnemySpawnRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.WaveType))
                return false;

            if (!EnemiesWaveTypesHelper.TryNormalizeWaveTypeName(record.WaveType, out string normalized)
                || string.Equals(record.WaveType, normalized, StringComparison.Ordinal))
                return false;

            record.WaveType = normalized;
            return true;
        }

        private static bool NormalizeAIType(EnemySpawnRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.AIType))
                return false;

            if (!Enum.TryParse(record.AIType, true, out AIClassTypes parsed))
                return false;

            string normalized = parsed.ToString();
            if (string.Equals(record.AIType, normalized, StringComparison.Ordinal))
                return false;

            record.AIType = normalized;
            return true;
        }

        private static bool NormalizeScale(EnemySpawnRecord record)
        {
            float x = SanitizeScaleAxis(record.ScaleX);
            float y = SanitizeScaleAxis(record.ScaleY);
            float z = SanitizeScaleAxis(record.ScaleZ);

            bool changed = !ValuesEqual(x, record.ScaleX)
                || !ValuesEqual(y, record.ScaleY)
                || !ValuesEqual(z, record.ScaleZ);

            record.ScaleX = x;
            record.ScaleY = y;
            record.ScaleZ = z;
            return changed;
        }

        private static bool NormalizeVitals(EnemySpawnRecord record)
        {
            bool changed = false;

            if (!IsFinite(record.CurrentHealth))
            {
                record.CurrentHealth = -1f;
                changed = true;
            }

            if (!IsFinite(record.MaxHealth))
            {
                record.MaxHealth = -1f;
                changed = true;
            }
            else if (record.MaxHealth > 0f && record.MaxHealth < 1f)
            {
                record.MaxHealth = 1f;
                changed = true;
            }

            return changed;
        }

        private static bool NormalizeEquipment(EnemySpawnRecord record)
        {
            if (record.EquippedItems == null)
            {
                record.EquippedItems = new List<EnemySpawnEquipmentEntry>();
                return true;
            }

            int originalCount = record.EquippedItems.Count;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<EnemySpawnEquipmentEntry> normalized = new List<EnemySpawnEquipmentEntry>(originalCount);

            foreach (EnemySpawnEquipmentEntry entry in record.EquippedItems)
            {
                if (entry == null || entry.ItemId <= 0)
                    continue;

                string key = $"{entry.SlotId}:{entry.ItemId}";
                if (!seen.Add(key))
                    continue;

                normalized.Add(entry);
            }

            if (normalized.Count == originalCount)
                return false;

            record.EquippedItems = normalized;
            return true;
        }

        private static bool NormalizeSkills(EnemySpawnRecord record)
        {
            if (record.LearnedSkillItemIds == null)
            {
                record.LearnedSkillItemIds = new List<int>();
                return true;
            }

            int originalCount = record.LearnedSkillItemIds.Count;
            HashSet<int> seen = new HashSet<int>();
            List<int> normalized = new List<int>(originalCount);

            foreach (int skillId in record.LearnedSkillItemIds)
            {
                if (skillId <= 0 || !seen.Add(skillId))
                    continue;

                normalized.Add(skillId);
            }

            if (normalized.Count == originalCount)
                return false;

            record.LearnedSkillItemIds = normalized;
            return true;
        }

        private static bool NormalizePouchItems(EnemySpawnRecord record)
        {
            if (record.PouchItems == null)
            {
                record.PouchItems = new List<EnemySpawnPouchItem>();
                return true;
            }

            int originalCount = record.PouchItems.Count;
            List<EnemySpawnPouchItem> normalized = new List<EnemySpawnPouchItem>(originalCount);
            bool changed = false;

            foreach (EnemySpawnPouchItem entry in record.PouchItems)
            {
                if (entry == null || entry.ItemId <= 0)
                {
                    changed = true;
                    continue;
                }

                int quantity = entry.Quantity;
                if (quantity < 1)
                {
                    quantity = 1;
                    changed = true;
                }

                if (entry.Quantity != quantity)
                {
                    changed = true;
                }

                normalized.Add(new EnemySpawnPouchItem
                {
                    ItemId = entry.ItemId,
                    Quantity = quantity
                });
            }

            if (normalized.Count != originalCount)
                changed = true;

            if (!changed)
                return false;

            record.PouchItems = normalized;
            return true;
        }

        private static bool NormalizeDeadState(EnemySpawnRecord record)
        {
            if (record.DeadRecordedAtUnix < 0)
            {
                record.DeadRecordedAtUnix = 0;
                return true;
            }

            if (!record.IsDead && record.DeadRecordedAtUnix != 0)
            {
                record.DeadRecordedAtUnix = 0;
                return true;
            }

            return false;
        }

        private static float SanitizeScaleAxis(float value)
        {
            if (!IsFinite(value) || value <= 0.001f)
                return 1f;

            if (value < MinScale)
                return MinScale;
            if (value > MaxScale)
                return MaxScale;

            return value;
        }

        private static bool IsFinite(float value)
            => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool ValuesEqual(float left, float right)
            => IsFinite(left) && IsFinite(right) && Math.Abs(left - right) <= FloatTolerance;
    }
}
