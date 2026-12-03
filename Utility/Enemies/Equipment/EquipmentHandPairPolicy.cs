namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// A two-handed weapon occupies the off-hand too. When a two-handed weapon is desired in the
    /// main hand, any saved off-hand entry is a duplicate and must not be restored separately.
    /// </summary>
    public static class EquipmentHandPairPolicy
    {
        public static bool IsHandSlot(EquipmentSlot.EquipmentSlotIDs slot)
        {
            return slot == EquipmentSlot.EquipmentSlotIDs.RightHand
                || slot == EquipmentSlot.EquipmentSlotIDs.LeftHand;
        }

        public static bool OwnsOffHand(Item prefab)
        {
            global::Equipment equipment = prefab as global::Equipment;
            return equipment != null && equipment.TwoHanded;
        }

        public static bool OwnsOffHand(int itemId)
        {
            return OwnsOffHand(EquipmentPrefabLookup.Get(itemId));
        }
    }
}
