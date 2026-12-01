using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;
using System.Linq;

namespace OutwardGameSettings.Utility.Enemies.Defense.Application
{
    /// <summary>
    /// Reads the defensive profile that was assigned to a spawn from the public
    /// <see cref="SL_Character"/> fields (the same values SideLoader writes as "SL_Stat" stacks).
    ///
    /// Reading the template at spawn is intentional: it captures exactly what the mod assigned and
    /// excludes equipment and learned-skill stacks, so restoring the profile cannot double-apply
    /// armor or skill bonuses. No reflection, no Harmony, no private game fields.
    /// </summary>
    public static class TemplateDefensiveStatsReader
    {
        public static EnemyDefensiveStats Read(SL_Character template)
        {
            if (template == null)
                return null;

            try
            {
                var stats = new EnemyDefensiveStats
                {
                    Health = template.Health ?? 100f,
                    HealthRegen = template.HealthRegen ?? 0f,
                    ImpactResist = template.ImpactResist ?? 0f,
                    Protection = template.Protection ?? 0f,
                    Barrier = template.Barrier ?? 0f,
                    StatusImmunity = template.Status_Immunity != null
                        ? StatusImmunity.From(template.Status_Immunity.ToArray())
                        : StatusImmunity.None
                };

                stats.Resistances.SetFrom(template.Damage_Resists);
                return stats;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "TemplateDefensiveStatsReader@Read failed");
                return null;
            }
        }
    }
}
