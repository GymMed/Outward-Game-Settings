using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;

namespace OutwardGameSettings.Utility.Enemies.Loot.Filters
{
    public sealed class CompositeDropTableFilter : IDropTableFilter
    {
        private readonly IReadOnlyList<IDropTableFilter> _filters;

        public CompositeDropTableFilter(params IDropTableFilter[] filters)
        {
            _filters = (filters ?? new IDropTableFilter[0]).Where(f => f != null).ToList();
        }

        public IEnumerable<IEnemyDropGroup> Apply(IEnumerable<IEnemyDropGroup> groups)
        {
            IEnumerable<IEnemyDropGroup> current = groups ?? Enumerable.Empty<IEnemyDropGroup>();
            foreach (IDropTableFilter filter in _filters)
                current = filter.Apply(current);
            return current.Select(g => g?.Clone()).Where(g => g != null).ToList();
        }
    }
}
