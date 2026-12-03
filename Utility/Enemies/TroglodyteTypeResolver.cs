using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using System;

namespace OutwardGameSettings.Utility.Enemies
{
    /// <summary>
    /// Resolves troglodyte subtype from equipped trog armor (head priority), then record equipment, then name.
    /// Does not persist subtype to XML; runtime/save inference is armor-based.
    /// </summary>
    public static class TroglodyteTypeResolver
    {
        public static TroglodyteTypes Resolve(Character character, EnemySpawnRecord record = null, string fallbackName = null)
        {
            if (TryResolve(character, record, fallbackName, out TroglodyteTypes type))
                return type;

            return TroglodyteTypes.Simple;
        }

        public static bool TryResolve(Character character, EnemySpawnRecord record, string fallbackName, out TroglodyteTypes type)
        {
            if (TryResolveFromCharacterEquipment(character, out type))
                return true;

            if (TryResolveFromRecordEquipment(record, out type))
                return true;

            if (TryResolveFromName(fallbackName, out type))
                return true;

            string characterName = null;
            try { characterName = character?.Name ?? character?.name; } catch { characterName = null; }
            if (TryResolveFromName(characterName, out type))
                return true;

            if (TryResolveFromName(record?.SpawnName, out type))
                return true;

            type = TroglodyteTypes.Simple;
            return false;
        }

        public static bool TryResolveFromCharacterEquipment(Character character, out TroglodyteTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromCharacterEquipment(
                character,
                TroglodyteArmorCatalog.TryGetTypeByArmorId,
                out type);
        }

        public static bool TryResolveFromRecordEquipment(EnemySpawnRecord record, out TroglodyteTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromRecordEquipment(
                record,
                TroglodyteArmorCatalog.TryGetTypeByArmorId,
                out type);
        }

        public static bool TryResolveFromName(string name, out TroglodyteTypes type)
        {
            return EquippedArmorTypeResolver.TryResolveFromName(name, out type);
        }
    }
}
