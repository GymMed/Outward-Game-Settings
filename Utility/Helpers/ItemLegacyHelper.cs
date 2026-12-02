using OutwardGameSettings.Utility.Logging;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Helpers
{
    /// <summary>
    /// Resolves legacy Outward item IDs. A legacy item is an item whose ID is referenced by another
    /// prefab's LegacyItemID mapping (old pre-DE item replaced by a DE item).
    /// </summary>
    public static class ItemLegacyHelper
    {
        private static readonly object Sync = new object();
        private static HashSet<int> _legacyItemIds;

        public static bool IsLegacyItem(Item item)
        {
            if (item == null)
                return false;

            return IsLegacyItem(item.ItemID);
        }

        public static bool IsLegacyItem(int itemId)
        {
            if (itemId <= 0)
                return false;

            EnsureInitialized();
            return _legacyItemIds != null && _legacyItemIds.Contains(itemId);
        }

        public static bool HasLegacyMapping(Item item)
        {
            if (item == null)
                return false;

            return item.LegacyItemID != -1;
        }

        private static void EnsureInitialized()
        {
            if (_legacyItemIds != null)
                return;

            lock (Sync)
            {
                if (_legacyItemIds != null)
                    return;

                HashSet<int> ids = new HashSet<int>();
                try
                {
                    Dictionary<string, Item> prefabs = ResourcesPrefabManager.ITEM_PREFABS;
                    if (prefabs != null)
                    {
                        foreach (KeyValuePair<string, Item> pair in prefabs)
                        {
                            Item prefab = pair.Value;
                            if (prefab == null)
                                continue;

                            int legacyId = prefab.LegacyItemID;
                            if (legacyId > 0)
                                ids.Add(legacyId);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "ItemLegacyHelper@EnsureInitialized");
                }

                _legacyItemIds = ids;
            }
        }
    }
}