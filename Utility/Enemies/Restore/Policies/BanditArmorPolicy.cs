using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enums;

namespace OutwardGameSettings.Utility.Enemies.Restore.Policies
{
    /// <summary>
    /// Bandit-specific armor policy. Reuses <see cref="EquipmentSelectionOptions"/> +
    /// <see cref="TroglodyteArmorCatalog"/>; no duplicated reserved-id list. Bandits never
    /// receive Troglodyte-only cosmetic armor.
    /// </summary>
    public sealed class BanditArmorPolicy : IArmorSelectionPolicy
    {
        public static readonly BanditArmorPolicy Instance = new BanditArmorPolicy();

        public EquipmentSelectionOptions SelectionOptions { get; } =
            EquipmentSelectionOptions
                .Excluding(TroglodyteArmorCatalog.ReservedArmorIds)
                .UseCheapestFallback();

        public bool IsAllowed(int itemId) => !TroglodyteArmorCatalog.IsReservedArmor(itemId);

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
