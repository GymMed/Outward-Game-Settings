using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Defense.Interfaces
{
    /// <summary>Applies an <see cref="EnemyDefensiveStats"/> profile to a template/character (DIP, OCP).</summary>
    public interface IDefensiveStatsApplier
    {
        void Apply(SL_Character template, EnemyDefensiveStats stats);
        void Apply(Character character, EnemyDefensiveStats stats);
    }
}
