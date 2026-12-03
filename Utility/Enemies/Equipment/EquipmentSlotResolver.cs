using OutwardGameSettings.Utility.Enemies.Restore;

namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// Resolves the canonical slot of a saved equipment entry. The item prefab's
    /// <see cref="global::Equipment.EquipSlot"/> is authoritative; the saved slot id is only a
    /// legacy fallback when the prefab is unavailable.
    /// </summary>
    public static class EquipmentSlotResolver
    {
        public static EquipmentSlot.EquipmentSlotIDs Resolve(
            EquipmentSlot.EquipmentSlotIDs savedSlot,
            Item prefab)
        {
            global::Equipment equipment = prefab as global::Equipment;
            if (equipment != null && EquipmentSlotCompatibility.IsValidSlot(equipment.EquipSlot))
                return equipment.EquipSlot;

            return savedSlot;
        }

        public static bool TryResolve(
            int savedSlotId,
            int itemId,
            out EquipmentSlot.EquipmentSlotIDs slot)
        {
            slot = default;

            if (!EquipmentSlotCompatibility.IsValidSlot(savedSlotId))
                return false;

            slot = Resolve(
                (EquipmentSlot.EquipmentSlotIDs)savedSlotId,
                EquipmentPrefabLookup.Get(itemId));

            return EquipmentSlotCompatibility.IsValidSlot(slot);
        }
    }
}
