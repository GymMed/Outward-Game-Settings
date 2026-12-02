using System.Collections.Generic;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IEnemyDropTableApplier
    {
        void Apply(SL_Character template, IEnemyDropTableDefinition definition, IEnumerable<IDropTableFilter> filters = null);
    }
}
