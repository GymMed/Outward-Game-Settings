using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Policies;

namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment
{
    /// <summary>
    /// Rejects disallowed armor/item ids for the target enemy (e.g. Troglodyte-only armor on
    /// bandits). Optional replacement is handled by <see cref="IArmorSelectionPolicy.TryReplace"/>;
    /// this rule only decides allowed vs disallowed. OCP.
    /// </summary>
    public sealed class ArmorExclusionRule : IEquipmentRestoreRule
    {
        private readonly IArmorSelectionPolicy _policy;

        public ArmorExclusionRule(IArmorSelectionPolicy policy)
        {
            _policy = policy ?? NullArmorPolicy.Instance;
        }

        public bool IsSatisfied(EquipmentRestoreContext context, out string reason)
        {
            reason = null;
            if (context == null)
            {
                reason = "null context";
                return false;
            }

            if (_policy.IsAllowed(context.ItemId))
                return true;

            reason = $"item {context.ItemId} disallowed by armor policy";
            return false;
        }
    }
}
