using OutwardGameSettings.Utility.Enemies.Defense.Interfaces;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Defense.Application
{
    /// <summary>
    /// Single shared applier (DRY). Uses SideLoader.SL_Character.SetStats fields rather than each
    /// template hand-setting m_damageResistance. No extra stats added on top of armor; armor
    /// contributes through CharacterEquipment. Bandit template does not duplicate armor stats.
    /// </summary>
    public sealed class SideLoaderDefensiveStatsApplier : IDefensiveStatsApplier
    {
        public void Apply(SL_Character template, EnemyDefensiveStats stats)
        {
            if (template == null || stats == null) return;

            template.Health = stats.Health;
            template.HealthRegen = stats.HealthRegen;
            template.ImpactResist = stats.ImpactResist;
            template.Protection = stats.Protection;
            template.Barrier = stats.Barrier;
            template.Damage_Resists = stats.Resistances?.ToSideLoaderArray() ?? new float[DamageResistances.SideLoaderCount];
            template.Status_Immunity = stats.StatusImmunity?.ToList() ?? new List<string>();
        }

        public void Apply(Character character, EnemyDefensiveStats stats)
        {
            // Runtime restoration uses SL_Character pre-apply + EnemySpawnStateService; kept for DIP.
            // No-op here; runtime applier can be injected if needed.
            _ = character; _ = stats;
        }
    }
}
