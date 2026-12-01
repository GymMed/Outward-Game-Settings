using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;

namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// Add-only safety net for restored spawns. SideLoader applies template equipment during spawn,
    /// but a rejected/skipped item must never leave an empty slot when the template still declares
    /// one. This only equips a slot when it is empty; it never removes or replaces equipped items.
    /// </summary>
    public static class TemplateEquipmentReconciler
    {
        public static void EquipMissing(Character character, SL_Character template)
        {
            if (character?.Inventory?.Equipment == null || template == null)
                return;

            EquipIfSlotEmpty(character, template.Weapon_ID);
            EquipIfSlotEmpty(character, template.Shield_ID);
            EquipIfSlotEmpty(character, template.Helmet_ID);
            EquipIfSlotEmpty(character, template.Chest_ID);
            EquipIfSlotEmpty(character, template.Boots_ID);
            EquipIfSlotEmpty(character, template.Backpack_ID);
        }

        private static void EquipIfSlotEmpty(Character character, int? itemId)
        {
            if (!itemId.HasValue || itemId.Value <= 0 || character?.Inventory?.Equipment == null)
                return;

            try
            {
                global::Equipment prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(itemId.Value) as global::Equipment;
                if (prefab == null)
                    return;

                EquipmentSlot slot = character.Inventory.Equipment.GetMatchingSlot(prefab.EquipSlot);
                if (slot == null || slot.HasItemEquipped)
                    return;

                SL_Character.TryEquipItem(character, itemId.Value);

#if DEBUG
                OutwardGameSettings.LogMessage($"TemplateEquipmentReconciler@EquipIfSlotEmpty uid='{character.UID}' slot='{prefab.EquipSlot}' itemId={itemId.Value} result={slot.HasItemEquipped}");
#endif
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"TemplateEquipmentReconciler@EquipIfSlotEmpty failed uid='{character?.UID}' itemId={itemId}");
            }
        }
    }
}
