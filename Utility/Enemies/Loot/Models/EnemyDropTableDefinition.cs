using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;

namespace OutwardGameSettings.Utility.Enemies.Loot.Models
{
    public sealed class EnemyDropTableDefinition : IEnemyDropTableDefinition
    {
        public string UID { get; }
        public IReadOnlyList<IEnemyDropGroup> Groups { get; }

        public EnemyDropTableDefinition(string uid, IEnumerable<IEnemyDropGroup> groups)
        {
            UID = uid;
            Groups = (groups ?? Enumerable.Empty<IEnemyDropGroup>()).Select(g => g.Clone()).ToList();
        }
    }
}
