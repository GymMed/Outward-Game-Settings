using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Filters;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Services;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Loot
{
    public static class EnemyDropTableService
    {
        private static readonly ISideLoaderDropTableBuilder Builder = new SideLoaderDropTableBuilder();
        private static readonly IEnemyDropTableApplier Applier = new EnemyDropTableApplier(Builder);
        private static readonly IDropTableFilter[] DefaultFilters =
        {
            new SilverDropTableFilter()
        };

        public static void Apply(SL_Character template, IEnemyDropTableDefinition definition)
        {
            Applier.Apply(template, definition, DefaultFilters);
        }

        public static void Apply(SL_Character template, IEnemyDropTableDefinition definition, IEnumerable<IDropTableFilter> filters)
        {
            Applier.Apply(template, definition, filters);
        }
    }
}
