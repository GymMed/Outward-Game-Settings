using OutwardGameSettings.Utility.Enemies.Data;

namespace OutwardGameSettings.Utility.Enemies.Restore.Policies
{
    /// <summary>No exclusions; everything allowed. Default for non-bandit enemies.</summary>
    public sealed class NullArmorPolicy : IArmorSelectionPolicy
    {
        public static readonly NullArmorPolicy Instance = new NullArmorPolicy();

        public EquipmentSelectionOptions SelectionOptions { get; } = new EquipmentSelectionOptions();

        public bool IsAllowed(int itemId) => true;

        public bool TryReplace(int itemId, int slotId, out int replacementId)
        {
            replacementId = itemId;
            return true;
        }
    }
}
