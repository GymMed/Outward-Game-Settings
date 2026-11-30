using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>Saved item id must be positive.</summary>
    public sealed class ItemIdValidRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            if (context == null)
            {
                reason = "null context";
                return false;
            }

            if (context.ItemId > 0)
                return true;

            reason = $"invalid item id {context.ItemId}";
            return false;
        }
    }
}
