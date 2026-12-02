using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;

namespace OutwardGameSettings.Utility.Enemies.Loot.Filters
{
    public sealed class SilverDropTableFilter : IDropTableFilter
    {
        public const int SilverItemId = 9000010;

        private readonly bool? _excludeSilver;

        public SilverDropTableFilter(bool? excludeSilver = null)
        {
            _excludeSilver = excludeSilver;
        }

        public IEnumerable<IEnemyDropGroup> Apply(IEnumerable<IEnemyDropGroup> groups)
        {
            if (groups == null)
                yield break;

            bool exclude = _excludeSilver ?? (EnemyLootConfigs.ExcludeSilverFromDropTables?.Value ?? false);
            if (!exclude)
            {
                foreach (IEnemyDropGroup group in groups)
                    yield return group?.Clone();
                yield break;
            }

            foreach (IEnemyDropGroup group in groups)
            {
                if (group == null)
                    continue;

                List<IEnemyDropItem> filteredItems = group.Items
                    .Where(item => item != null && item.ItemId != SilverItemId)
                    .Select(item => item.Clone())
                    .ToList<IEnemyDropItem>();

                if (filteredItems.Count == 0)
                    continue;

                yield return new EnemyDropGroup(group.Mode, filteredItems, group.MinRolls, group.MaxRolls, group.NoDropWeight);
            }
        }
    }
}
