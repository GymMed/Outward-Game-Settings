using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>Back slot must hold a <see cref="Bag"/>.</summary>
    public sealed class BackSlotBagRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            if (context == null || context.Slot != EquipmentSlot.EquipmentSlotIDs.Back)
                return true;

            global::Equipment equipment = context.Equipment ?? (context.Prefab as global::Equipment);
            if (equipment is Bag)
                return true;

            reason = $"Back slot requires Bag; got {equipment?.GetType().Name ?? "null"} item={context?.ItemId}";
            return false;
        }
    }
}
