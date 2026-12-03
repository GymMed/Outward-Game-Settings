using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies
{
    /// <summary>
    /// Resolves skeleton subtype from equipped/recorded armor IDs, then template armor, then health.
    /// Used by restore so custom faction drop tables can be reapplied correctly.
    /// </summary>
    public static class SkeletonTypeResolver
    {
        public static bool TryResolve(
            Character character,
            EnemySpawnRecord record,
            SL_Character template,
            string fallbackName,
            out SkeletonTypes type)
        {
            if (TryResolveFromCharacterEquipment(character, out type))
                return true;

            if (TryResolveFromRecordEquipment(record, out type))
                return true;

            if (TryResolveFromTemplate(template, out type))
                return true;

            if (TryResolveFromHealth(record, out type))
                return true;

            if (TryResolveFromName(fallbackName, out type))
                return true;

            string characterName = null;
            try { characterName = character?.Name ?? character?.name; } catch { characterName = null; }
            if (TryResolveFromName(characterName, out type))
                return true;

            if (TryResolveFromName(record?.SpawnName, out type))
                return true;

            type = SkeletonTypes.Simple;
            return false;
        }

        public static SkeletonTypes Resolve(
            Character character,
            EnemySpawnRecord record,
            SL_Character template,
            string fallbackName)
        {
            return TryResolve(character, record, template, fallbackName, out SkeletonTypes type)
                ? type
                : SkeletonTypes.Simple;
        }

        public static bool TryResolveFromCharacterEquipment(Character character, out SkeletonTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromCharacterEquipment(
                character,
                TryResolveFromArmorId,
                out type);
        }

        public static bool TryResolveFromRecordEquipment(EnemySpawnRecord record, out SkeletonTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromRecordEquipment(
                record,
                TryResolveFromArmorId,
                out type);
        }

        public static bool TryResolveFromTemplate(SL_Character template, out SkeletonTypes type)
        {
            type = SkeletonTypes.Simple;
            try
            {
                if (template == null)
                    return false;

                if (TryResolveFromArmorId(template.Helmet_ID, out type))
                    return true;
                if (TryResolveFromArmorId(template.Chest_ID, out type))
                    return true;
                if (TryResolveFromArmorId(template.Boots_ID, out type))
                    return true;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SkeletonTypeResolver@TryResolveFromTemplate");
            }

            return false;
        }

        public static bool TryResolveFromHealth(EnemySpawnRecord record, out SkeletonTypes type)
        {
            type = SkeletonTypes.Simple;
            try
            {
                if (record == null)
                    return false;

                float maxHealth = record.MaxHealth > 0f ? record.MaxHealth : record.DefensiveStats?.Health ?? 0f;
                if (maxHealth <= 0f)
                    return false;

                // AncientBlue is 300, Simple is 150. Use midpoint to be tolerant of stale/base values.
                if (maxHealth >= 225f)
                {
                    type = SkeletonTypes.AncientBlue;
                    return true;
                }

                type = SkeletonTypes.Simple;
                return true;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SkeletonTypeResolver@TryResolveFromHealth");
            }

            return false;
        }

        public static bool TryResolveFromName(string name, out SkeletonTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromName(name, out type);
        }

        private static bool TryResolveFromArmorId(int? itemId, out SkeletonTypes type)
        {
            type = SkeletonTypes.Simple;
            if (!itemId.HasValue || itemId.Value <= 0)
                return false;

            return TryResolveFromArmorId(itemId.Value, out type);
        }

        private static bool TryResolveFromArmorId(int itemId, out SkeletonTypes type)
        {
            type = SkeletonTypes.Simple;
            if (itemId <= 0)
                return false;

            foreach (KeyValuePair<SkeletonTypes, SkeletonTypeData> pair in SkeletonTypesHelper.types)
            {
                SkeletonTypeData data = pair.Value;
                if (itemId == data.HelmetId || itemId == data.ChestId || itemId == data.BootsId)
                {
                    type = pair.Key;
                    return true;
                }
            }

            return false;
        }
    }
}
