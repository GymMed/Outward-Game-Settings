using OutwardGameSettings.Utility.Enemies.Defense.Interfaces;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Gates;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using SideLoader;
using System;

namespace OutwardGameSettings.Utility.Enemies.Defense.Application
{
    /// <summary>
    /// Default <see cref="IEquipmentReconciler"/>. Delegates the allowed/disallowed decision to an
    /// <see cref="IEquipmentRestoreGate"/>. Returns null (keep template original) when the saved
    /// entry is disallowed, so the original Weapon_ID/armor is preserved and never destroyed.
    /// </summary>
    public sealed class DefaultEquipmentReconciler : IEquipmentReconciler
    {
        private readonly IEquipmentRestoreGate _gate;

        public DefaultEquipmentReconciler(IEquipmentRestoreGate gate = null)
        {
            _gate = gate ?? new EquipmentRestoreGate();
        }

        public int? ReconcileSlot(int slotId, int? templateItemId, int savedItemId)
        {
            if (savedItemId <= 0)
                return templateItemId; // nothing saved -> keep template original

            try
            {
                EquipmentSlot.EquipmentSlotIDs slot = (EquipmentSlot.EquipmentSlotIDs)slotId;
                Item prefab = null;
                try
                {
                    prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(savedItemId.ToString());
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"DefaultEquipmentReconciler@ReconcileSlot GetItemPrefab threw itemId={savedItemId}: {ex.Message}");
                }

                EquipmentRestoreDecision decision = _gate.Evaluate(new EquipmentRestoreContext
                {
                    Slot = slot,
                    ItemId = savedItemId,
                    RecordUid = null,
                    Character = null, // template-time; runtime re-checks on generated instance
                    Equipment = prefab as global::Equipment,
                    Prefab = prefab
                });

                return decision.Allowed ? (int?)savedItemId : null; // null -> keep template original
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"DefaultEquipmentReconciler@ReconcileSlot failed slot={slotId} savedItemId={savedItemId}: {ex.Message}");
                return null; // keep template original on error
            }
        }
    }
}
