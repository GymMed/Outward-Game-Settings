using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>Saved slot id must be a real, equippable slot.</summary>
    public sealed class SlotValidRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            if (context == null)
            {
                reason = "null context";
                return false;
            }

            if (EquipmentSlotCompatibility.IsValidSlot(context.Slot))
                return true;

            reason = $"invalid slot id {(int)context.Slot}";
            return false;
        }
    }
}
