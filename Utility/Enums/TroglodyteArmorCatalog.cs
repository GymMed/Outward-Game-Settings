using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using System;
using System.Collections.Generic;
using System.Linq;


namespace OutwardGameSettings.Utility.Enums
{
    public static class TroglodyteArmorCatalog
    {
        private static readonly HashSet<int> _reservedArmorIds = new HashSet<int>(
            TroglodyteTypesHelper.types.Values
                .Where(data => data.ArmorId.HasValue && data.ArmorId.Value > 0)
                .Select(data => data.ArmorId.Value)
        );

        private static readonly Dictionary<int, TroglodyteTypes> _armorIdToType = BuildArmorIdToTypeMap();

        public static IReadOnlyCollection<int> ReservedArmorIds => _reservedArmorIds;

        public static bool IsReservedArmor(int itemId)
            => _reservedArmorIds.Contains(itemId);

        public static bool TryGetTypeByArmorId(int itemId, out TroglodyteTypes type)
        {
            return _armorIdToType.TryGetValue(itemId, out type);
        }

        private static Dictionary<int, TroglodyteTypes> BuildArmorIdToTypeMap()
        {
            Dictionary<int, TroglodyteTypes> map = new Dictionary<int, TroglodyteTypes>();
            try
            {
                foreach (KeyValuePair<TroglodyteTypes, TroglodyteTypeData> pair in TroglodyteTypesHelper.types)
                {
                    if (pair.Value.ArmorId.HasValue && pair.Value.ArmorId.Value > 0)
                        map[pair.Value.ArmorId.Value] = pair.Key;
                }
            }
            catch (System.Exception ex)
            {
                global::OutwardGameSettings.Utility.Logging.LogService.LogException(ex, "TroglodyteArmorCatalog@BuildArmorIdToTypeMap");
            }

            return map;
        }
    }
}
