using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardGameSettings.Utility.Enums
{
    public enum TroglodyteTypes
    {
        Simple,
        Mana,
        Armored,
        Knight,
        Grenadier,
        Annoying,
        Archmage
    }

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

    public static class TroglodyteTypesHelper
    {
        /// <summary>
        /// Type -> data catalog. DefensiveStats are the per-type wiki defaults (damage/impact
        /// resistances, immunities). Health/WeaponId/ArmorId remain the type data; armor stats
        /// still come from the equipped Armor piece (no double-counting).
        /// </summary>
        public static readonly Dictionary<TroglodyteTypes, TroglodyteTypeData> types = new()
        {
            {
                TroglodyteTypes.Simple,
                new TroglodyteTypeData(90, 2130080, null, null, true)
                {
                    // no armor; resistances are intrinsic to the trog type
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 90f,
                        Resistances = { Decay = 40f, Electric = -40f },
                    },
                }
            },//2130083
            {
                TroglodyteTypes.Mana,
                new TroglodyteTypeData(200, 2150040, 3900000)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 200f,
                        ImpactResist = 10f,
                        Resistances = { Ethereal = 40f, Decay = 40f, Electric = -40f },
                    },
                }
            },
            {
                TroglodyteTypes.Armored,
                new TroglodyteTypeData(225, 2140050, 3900001)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 225f,
                        ImpactResist = 30f,
                        Protection = 9f,
                        Resistances = { Physical = 20f, Decay = 40f, Electric = -40f },
                    },
                }
            },
            {
                TroglodyteTypes.Knight,
                new TroglodyteTypeData(275, 2130081, 3900002)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 275f,
                        ImpactResist = 30f,
                        Resistances = { Physical = 35f, Decay = 40f, Electric = -40f },
                    },
                }
            },//2130084
            {
                TroglodyteTypes.Grenadier,
                new TroglodyteTypeData(120, 2140050, 3900003)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 120f,
                        ImpactResist = 10f,
                        Resistances = { Decay = 40f, Electric = -40f },
                    },
                }
            },
            {
                TroglodyteTypes.Annoying,
                new TroglodyteTypeData(125, 2140051, 3900004)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 125f,
                        ImpactResist = 0f,
                        Resistances = { Decay = 100f, Electric = -40f },
                        StatusImmunity = StatusImmunity.From("Poison", "Bleeding", "Burning"),
                    },
                }
            },
            {
                TroglodyteTypes.Archmage,
                new TroglodyteTypeData(300, 2150041, 3900005)
                {
                    DefensiveStats = new EnemyDefensiveStats
                    {
                        Health = 300f,
                        ImpactResist = 25f,
                        Resistances = { Ethereal = 40f, Decay = 40f, Electric = -40f },
                    },
                }
            },
        };
    }
}
