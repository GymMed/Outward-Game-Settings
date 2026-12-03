using OutwardGameSettings.Utility.Logging;
using System;

namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// Safe access to item prefabs. Prefab lookups are needed when the saved slot has to be
    /// reconciled with the item's authoritative <see cref="global::Equipment.EquipSlot"/>.
    /// </summary>
    public static class EquipmentPrefabLookup
    {
        public static Item Get(int itemId)
        {
            if (itemId <= 0)
                return null;

            try
            {
                return ResourcesPrefabManager.Instance?.GetItemPrefab(itemId);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"EquipmentPrefabLookup@Get failed itemId={itemId}");
                return null;
            }
        }

        public static global::Equipment GetEquipment(int itemId)
        {
            return Get(itemId) as global::Equipment;
        }
    }
}
