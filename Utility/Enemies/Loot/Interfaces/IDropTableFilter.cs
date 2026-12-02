using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IDropTableFilter
    {
        IEnumerable<IEnemyDropGroup> Apply(IEnumerable<IEnemyDropGroup> groups);
    }
}
