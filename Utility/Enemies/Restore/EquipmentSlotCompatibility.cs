using System;

namespace OutwardGameSettings.Utility.Enemies.Restore
{
    /// <summary>
    /// Pure slot/type compatibility checks shared by template-time and runtime restore
    /// (DRY, no Unity side effects). <see cref="Equipment"/>'s own <c>EquipSlot</c> is
    /// authoritative; a saved slot id must match it.
    /// </summary>
    public static class EquipmentSlotCompatibility
    {
        public static bool IsValidSlot(int slotId)
        {
            return slotId >= 0
                && slotId < (int)EquipmentSlot.EquipmentSlotIDs.Count
                && Enum.IsDefined(typeof(EquipmentSlot.EquipmentSlotIDs), slotId);
        }

        public static bool IsValidSlot(EquipmentSlot.EquipmentSlotIDs slot)
        {
            return slot != EquipmentSlot.EquipmentSlotIDs.Count
                && Enum.IsDefined(typeof(EquipmentSlot.EquipmentSlotIDs), slot);
        }

        public static bool IsSlotCompatible(global::Equipment equipment, EquipmentSlot.EquipmentSlotIDs slot)
        {
            if (equipment == null || !IsValidSlot(slot))
                return false;

            EquipmentSlot.EquipmentSlotIDs equipSlot = equipment.EquipSlot;
            if (equipSlot == slot)
                return true;

            // Two-handed weapons occupy the off-hand as well.
            if (slot == EquipmentSlot.EquipmentSlotIDs.LeftHand
                && equipSlot == EquipmentSlot.EquipmentSlotIDs.RightHand
                && equipment.TwoHanded)
                return true;

            return false;
        }

        public static bool IsWeaponSlot(EquipmentSlot.EquipmentSlotIDs slot)
        {
            return slot == EquipmentSlot.EquipmentSlotIDs.RightHand
                || slot == EquipmentSlot.EquipmentSlotIDs.LeftHand;
        }
    }
}
