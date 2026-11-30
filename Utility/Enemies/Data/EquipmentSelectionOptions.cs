using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Data
{
    /// <summary>
    /// Declarative filter for random equipment selection. Selection is performed from a bounded
    /// candidate list, so exclusions never require unbounded rerolls.
    /// </summary>
    public sealed class EquipmentSelectionOptions
    {
        private readonly HashSet<int> _excludedItemIds = new HashSet<int>();

        public IReadOnlyCollection<int> ExcludedItemIds => _excludedItemIds;

        public bool FallbackToCheapest { get; set; }

        public EquipmentSelectionOptions ExcludeItems(IEnumerable<int> itemIds)
        {
            if (itemIds == null)
                return this;

            foreach (int itemId in itemIds)
            {
                if (itemId > 0)
                    _excludedItemIds.Add(itemId);
            }

            return this;
        }

        public EquipmentSelectionOptions UseCheapestFallback(bool enabled = true)
        {
            FallbackToCheapest = enabled;
            return this;
        }

        public bool IsExcluded(int itemId)
            => _excludedItemIds.Contains(itemId);

        public static EquipmentSelectionOptions Excluding(IEnumerable<int> itemIds)
            => new EquipmentSelectionOptions().ExcludeItems(itemIds);
    }
}
