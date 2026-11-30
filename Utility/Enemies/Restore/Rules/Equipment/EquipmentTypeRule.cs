using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>
    /// Item must actually BE a certain type (<see cref="Equipment"/>); a non-equipment item id
    /// (e.g. user-edited XML pointing at a consumable) is rejected.
    /// </summary>
    public sealed class EquipmentTypeRule : IEquipmentRestoreRule
    {
        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            global::Equipment equipment = ResolveEquipment(context);
            if (equipment != null)
                return true;

            reason = $"item {context?.ItemId} is not Equipment (type={DescribeType(context)})";
            return false;
        }

        private static global::Equipment ResolveEquipment(EquipmentRestoreContext context)
        {
            return context?.Equipment ?? (context?.Prefab as global::Equipment);
        }

        private static string DescribeType(EquipmentRestoreContext context)
        {
            Item item = context?.Equipment ?? context?.Prefab;
            return item == null ? "null" : item.GetType().Name;
        }
    }
}
