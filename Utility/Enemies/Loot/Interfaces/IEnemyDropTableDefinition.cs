using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IEnemyDropTableDefinition
    {
        string UID { get; }
        IReadOnlyList<IEnemyDropGroup> Groups { get; }
    }
}
