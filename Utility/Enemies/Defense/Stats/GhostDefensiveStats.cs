namespace OutwardGameSettings.Utility.Enemies.Defense.Stats
{
    /// <summary>Ghost profile. Reused; no per-template duplication.</summary>
    public static class GhostDefensiveStats
    {
        public static EnemyDefensiveStats Create()
        {
            var s = new EnemyDefensiveStats
            {
                Health = 175f,
                HealthRegen = 2f,
                ImpactResist = 30f,
                Protection = 0f,
                Barrier = 0f
            };
            s.Resistances.Physical = 80f;
            s.Resistances.Ethereal = -100f;
            s.StatusImmunity = StatusImmunity.From("Bleeding", "Poison");
            return s;
        }
    }
}
