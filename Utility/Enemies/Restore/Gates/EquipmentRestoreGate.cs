using OutwardGameSettings.Utility.Logging;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Rules.Equipment;
using System.Collections.Generic;

using OutwardGameSettings.Utility.Enemies.Restore;
namespace OutwardGameSettings.Utility.Enemies.Restore.Gates
{
    /// <summary>
    /// Composite gate (OCP): runs ordered <see cref="IEquipmentRestoreRule"/>s; first rejection
    /// wins. On rejection callers log an error and skip the entry. Default instance covers
    /// type + slot + weapon-type + can-equip; third parties can add rules or replace the gate.
    /// </summary>
    public sealed class EquipmentRestoreGate : IEquipmentRestoreGate
    {
        private readonly List<IEquipmentRestoreRule> _rules;

        public EquipmentRestoreGate(IEnumerable<IEquipmentRestoreRule> rules = null)
        {
            _rules = new List<IEquipmentRestoreRule>(rules ?? DefaultRules());
        }

        public static IEnumerable<IEquipmentRestoreRule> DefaultRules()
        {
            yield return new SlotValidRule();
            yield return new ItemIdValidRule();
            yield return new EquipmentTypeRule();
            yield return new SlotCompatibilityRule();
            yield return new WeaponTypeRule();
            yield return new BackSlotBagRule();
            yield return new CanEquipRule();
        }

        public IReadOnlyList<IEquipmentRestoreRule> Rules => _rules;

        public void AddRule(IEquipmentRestoreRule rule)
        {
            if (rule != null) _rules.Add(rule);
        }

        public EquipmentRestoreDecision Evaluate(EquipmentRestoreContext context)
        {
            if (context == null)
                return Reject(context, "null context");

            foreach (IEquipmentRestoreRule rule in _rules)
            {
                bool ok;
                string reason;
                try
                {
                    ok = rule.IsSatisfied(context, out reason);
                }
                catch (System.Exception ex)
                {
                    // A rule must never crash restoration; report and reject.
                    LogService.LogException(ex, $"Equipment restore rule {rule.GetType().Name} threw");
                    return Reject(context, $"rule {rule.GetType().Name} threw: {ex.Message}");
                }

                if (!ok)
                    return Reject(context, $"{rule.GetType().Name}: {reason}");
            }

            return EquipmentRestoreDecision.Allow();
        }

        private static EquipmentRestoreDecision Reject(EquipmentRestoreContext context, string reason)
        {
            return EquipmentRestoreDecision.Reject(reason);
        }
    }
}
