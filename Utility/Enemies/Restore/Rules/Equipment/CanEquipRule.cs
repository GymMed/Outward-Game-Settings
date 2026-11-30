using OutwardGameSettings.Utility.Logging;

using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>
    /// Runtime eligibility: <see cref="Item.IsEquippable"/> + <see cref="Item.GetCanEquip(Character)"/>,
    /// matching slot exists. Skipped when no character/slot context is available (template time).
    /// </summary>
    public sealed class CanEquipRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            global::Equipment equipment = context?.Equipment ?? (context?.Prefab as global::Equipment);
            if (equipment == null)
            {
                reason = "no equipment";
                return false;
            }

            if (!equipment.IsEquippable)
            {
                reason = $"item {equipment.ItemID} IsEquippable=false";
                return false;
            }

            Character character = context?.Character;
            if (character == null)
                return true; // template-time; runtime re-checks

            // Slot must exist for this character.
            if (character.Inventory?.Equipment?.GetMatchingSlot(context.Slot) == null)
            {
                reason = $"character has no slot {context.Slot}";
                return false;
            }

            bool canEquip;
            try
            {
                canEquip = equipment.GetCanEquip(character);
            }
            catch (System.Exception ex)
            {
                // never swallow; report and reject
                LogService.LogException(ex, $"GetCanEquip threw for item={equipment.ItemID} slot={context.Slot}");
                reason = $"GetCanEquip threw: {ex.Message}";
                return false;
            }

            if (!canEquip)
            {
                reason = $"GetCanEquip=false item={equipment.ItemID} slot={context.Slot}";
                return false;
            }

            return true;
        }
    }
}
