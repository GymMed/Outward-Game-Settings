using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enums;

namespace OutwardGameSettings.Utility.Enemies.Restore.Policies
{
    /// <summary>
    /// Bandit-specific armor policy. Reuses <see cref="EquipmentSelectionOptions"/> +
    /// catalog rules; no duplicated ID lists. Bandits never receive Troglodyte-only cosmetic armor
    /// or forbidden empty-visual armor such as 3200001 EmptyHelm_e_v.
    /// </summary>
    public sealed class BanditArmorPolicy : IArmorSelectionPolicy
    {
        public static readonly BanditArmorPolicy Instance = new BanditArmorPolicy();

        public EquipmentSelectionOptions SelectionOptions { get; } =
            EquipmentSelectionOptions
                .Excluding(TroglodyteArmorCatalog.ReservedArmorIds)
                .ExcludeItems(BanditForbiddenArmorCatalog.ForbiddenArmorIds)
                .UseCheapestFallback();

        public bool IsAllowed(int itemId)
            => !TroglodyteArmorCatalog.IsReservedArmor(itemId)
                && !BanditForbiddenArmorCatalog.IsForbidden(itemId);

        public bool TryReplace(int itemId, int slotId, out int replacementId)
        {
            replacementId = 0;

            if (IsAllowed(itemId))
            {
                replacementId = itemId;
                return true;
            }

            if (EnemyEquipmentManager.Instance == null)
                return false;

            EquipmentSlot.EquipmentSlotIDs slot = (EquipmentSlot.EquipmentSlotIDs)slotId;
            if (!IsBanditArmorSlot(slot))
                return false;

            if (!EnemyEquipmentManager.Instance.GetRandomArmorOfType(slot, out ArmorData replacement, SelectionOptions))
                return false;

            replacementId = replacement.ItemId;
            return IsAllowed(replacementId);
        }

        private static bool IsBanditArmorSlot(EquipmentSlot.EquipmentSlotIDs slot)
            => slot == EquipmentSlot.EquipmentSlotIDs.Helmet
                || slot == EquipmentSlot.EquipmentSlotIDs.Chest
                || slot == EquipmentSlot.EquipmentSlotIDs.Foot;
    }
}
