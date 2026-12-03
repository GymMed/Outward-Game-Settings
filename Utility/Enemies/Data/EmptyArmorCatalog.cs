using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Data
{
    /// <summary>
    /// Empty visual armor placeholders. These IDs are not real equipment and are rejected by
    /// policies that require visible armor. Shared data only; each policy decides who rejects them.
    /// </summary>
    public static class EmptyArmorCatalog
    {
        public const int EmptyChestId = 3200000; // 3200000_EmptyChest_e_v
        public const int EmptyHelmetId = 3200001; // 3200001_EmptyHelm_e_v
        public const int EmptyBootsId = 3200002; // 3200002_EmptyBoots_e_v

        private static readonly Dictionary<EquipmentSlot.EquipmentSlotIDs, int> _idsBySlot = new()
        {
            { EquipmentSlot.EquipmentSlotIDs.Chest, EmptyChestId },
            { EquipmentSlot.EquipmentSlotIDs.Helmet, EmptyHelmetId },
            { EquipmentSlot.EquipmentSlotIDs.Foot, EmptyBootsId }
        };

        private static readonly HashSet<int> _ids = new HashSet<int>(_idsBySlot.Values);

        public static IReadOnlyDictionary<EquipmentSlot.EquipmentSlotIDs, int> IdsBySlot => _idsBySlot;

        public static IReadOnlyCollection<int> AllIds => _ids;

        public static bool IsEmptyArmor(int itemId) => _ids.Contains(itemId);

        public static bool TryGetSlot(int itemId, out EquipmentSlot.EquipmentSlotIDs slot)
        {
            foreach (KeyValuePair<EquipmentSlot.EquipmentSlotIDs, int> pair in _idsBySlot)
            {
                if (pair.Value == itemId)
                {
                    slot = pair.Key;
                    return true;
                }
            }

            slot = default;
            return false;
        }
    }
}
