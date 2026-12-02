using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Loot.Models;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IEnemyDropGroup
    {
        EnemyDropGroupMode Mode { get; }
        IReadOnlyList<IEnemyDropItem> Items { get; }
        int MinRolls { get; }
        int MaxRolls { get; }
        float NoDropWeight { get; }

        IEnemyDropGroup Clone();
    }
}
