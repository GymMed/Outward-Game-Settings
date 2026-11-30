using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>Saved slot must match the equipment's own <see cref="global::Equipment.EquipSlot"/>.</summary>
    public sealed class SlotCompatibilityRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            global::Equipment equipment = context?.Equipment ?? (context?.Prefab as global::Equipment);
            if (equipment == null)
            {
                reason = "no equipment to check slot";
                return false;
            }

            if (EquipmentSlotCompatibility.IsSlotCompatible(equipment, context.Slot))
                return true;

            reason = $"slot mismatch: saved slot={context.Slot} item EquipSlot={equipment.EquipSlot} item={equipment.ItemID}";
            return false;
        }
    }
}
