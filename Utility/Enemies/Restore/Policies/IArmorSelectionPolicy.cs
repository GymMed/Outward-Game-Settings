using OutwardGameSettings.Utility.Enemies.Data;

namespace OutwardGameSettings.Utility.Enemies.Restore.Policies
{
    /// <summary>
    /// Armor selection policy (SRP, OCP, DIP). Does NOT own equipment application or skill logic.
    /// Reusable for restored + random-spawned enemies; third parties can supply their own.
    /// </summary>
    public interface IArmorSelectionPolicy
    {
        /// <summary>Underlying exclusion filter (e.g. exclude Troglodyte-only armor for bandits).</summary>
        EquipmentSelectionOptions SelectionOptions { get; }

        /// <summary>True if this item id is allowed by this policy.</summary>
        bool IsAllowed(int itemId);

        /// <summary>If <paramref name="itemId"/> is disallowed, try to find an allowed replacement.</summary>
        bool TryReplace(int itemId, int slotId, out int replacementId);
    }
}
