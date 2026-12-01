using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;

namespace OutwardGameSettings.Utility.Enemies.Defense.Interfaces
{
    /// <summary>
    /// Decides whether a saved equipment entry should replace the template's original slot value.
    /// Keeps the original (Weapon_ID / Helmet_ID / Chest_ID / Boots_ID / Backpack_ID / Shield_ID)
    /// when the saved entry is disallowed by the gate; never destroys the original model.
    /// </summary>
    public interface IEquipmentReconciler
    {
        /// <summary>
        /// Reconciles a single equipment slot at template time.
        /// </summary>
        /// <param name="slotId">The equipment slot id.</param>
        /// <param name="templateItemId">The template's current value for that slot (null = none).</param>
        /// <param name="savedItemId">The saved item id for that slot (&lt;= 0 = none).</param>
        /// <returns>
        /// The item id to apply, or null to keep the template's original value untouched.
        /// Returning a value different from templateItemId replaces the slot.
        /// </returns>
        int? ReconcileSlot(int slotId, int? templateItemId, int savedItemId);
    }
}
