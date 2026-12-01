using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Defense.Stats
{
    /// <summary>
    /// Reusable defensive-stat profile applied to an enemy. One type, no per-template duplication.
    /// Maps to SideLoader.SL_Character fields (SetStats) and Outward CharacterStats. Defaults = 0.
    ///
    /// Values are percents: 80 = 80% resistance, -100 = -100%, -40 = lightning vulnerability.
    /// SideLoader only applies the first six resistances (Physical..Fire).
    /// </summary>
    public sealed class EnemyDefensiveStats
    {
        public static readonly EnemyDefensiveStats None = new EnemyDefensiveStats();

        public float Health = 100f;                 // SL_Character.Health; SetStats uses Health - 100
        public float HealthRegen = 0f;
        public float ImpactResist = 0f;             // 30 = 30% impact resistance
        public float Protection = 0f;               // m_damageProtection[0]
        public float Barrier = 0f;
        public DamageResistances Resistances = new DamageResistances(); // length-6 for SideLoader
        public StatusImmunity StatusImmunity = StatusImmunity.None; // Bleeding, Poison, Burning

        public EnemyDefensiveStats Clone()
        {
            return new EnemyDefensiveStats
            {
                Health = Health,
                HealthRegen = HealthRegen,
                ImpactResist = ImpactResist,
                Protection = Protection,
                Barrier = Barrier,
                Resistances = Resistances?.Clone() ?? new DamageResistances(),
                StatusImmunity = StatusImmunity?.Clone() ?? StatusImmunity.None
            };
        }

        /// <summary>Merge: override stats replace this profile; null override keeps this.</summary>
        public EnemyDefensiveStats Merge(EnemyDefensiveStats overrideStats)
        {
            if (overrideStats == null) return Clone();
            return overrideStats.Clone();
        }
    }
}
