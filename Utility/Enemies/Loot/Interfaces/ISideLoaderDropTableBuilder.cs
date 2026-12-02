using System.Collections.Generic;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface ISideLoaderDropTableBuilder
    {
        SL_DropTable Build(IEnemyDropTableDefinition definition, IEnumerable<IDropTableFilter> filters = null);
    }
}
