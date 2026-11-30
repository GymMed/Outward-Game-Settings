using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>
    /// Weapon-slot gate ("restoring that weapon is certain type"): right hand requires a
    /// <see cref="Weapon"/>; left hand requires a weapon or a left-hand equippable (shield).
    /// </summary>
    public sealed class WeaponTypeRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            if (context == null || !EquipmentSlotCompatibility.IsWeaponSlot(context.Slot))
                return true;

            global::Equipment equipment = context.Equipment ?? (context.Prefab as global::Equipment);
            if (equipment == null)
            {
                reason = "no equipment for weapon slot";
                return false;
            }

            if (equipment is Weapon)
                return true;

            // Left hand may hold a non-weapon off-hand (e.g. shield) bound to LeftHand.
            if (context.Slot == EquipmentSlot.EquipmentSlotIDs.LeftHand
                && equipment.EquipSlot == EquipmentSlot.EquipmentSlotIDs.LeftHand)
                return true;

            reason = $"weapon slot {context.Slot} requires Weapon type; got {equipment.GetType().Name} item={equipment.ItemID}";
            return false;
        }
    }
}
