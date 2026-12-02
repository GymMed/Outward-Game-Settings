using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;

namespace OutwardGameSettings.Utility.Enemies.Loot.Models
{
    public sealed class EnemyDropGroup : IEnemyDropGroup
    {
        public EnemyDropGroupMode Mode { get; }
        public IReadOnlyList<IEnemyDropItem> Items { get; }
        public int MinRolls { get; }
        public int MaxRolls { get; }
        public float NoDropWeight { get; }

        public EnemyDropGroup(
            EnemyDropGroupMode mode,
            IEnumerable<IEnemyDropItem> items,
            int minRolls = 1,
            int maxRolls = 1,
            float noDropWeight = 0f)
        {
            Mode = mode;
            Items = (items ?? Enumerable.Empty<IEnemyDropItem>()).Select(i => i.Clone()).ToList();
            MinRolls = minRolls < 0 ? 0 : minRolls;
            MaxRolls = maxRolls < MinRolls ? MinRolls : maxRolls;
            NoDropWeight = noDropWeight < 0f ? 0f : noDropWeight;
        }

        public IEnemyDropGroup Clone()
        {
            return new EnemyDropGroup(Mode, Items.Select(i => i.Clone()), MinRolls, MaxRolls, NoDropWeight);
        }
    }
}
