using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Utility.Enemies.Data
{
    public struct TroglodyteTypeData
    {
        public int Health;
        public int? WeaponId;
        public int? ArmorId;

        /// <summary>Per-type defensive stats; null -> use only health. OCP.</summary>
        public EnemyDefensiveStats DefensiveStats;

        /// <summary>When true, uses troglodyte prefab visual (-999). Configurable per type.</summary>
        public bool UsesTrogPrefabVisual;

        public TroglodyteTypeData(
            int health = 100,
            int? weaponId = null,
            int? armorId = null,
            EnemyDefensiveStats defensiveStats = null,
            bool usesTrogPrefabVisual = false)
        {
            Health = health;
            WeaponId = weaponId;
            ArmorId = armorId;
            DefensiveStats = defensiveStats;
            UsesTrogPrefabVisual = usesTrogPrefabVisual;
        }
    }
}
