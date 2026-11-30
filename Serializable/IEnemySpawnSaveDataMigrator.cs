namespace OutwardGameSettings.Serializable
{
    /// <summary>Document-level schema migration (SRP, OCP).</summary>
    public interface IEnemySpawnSaveDataMigrator
    {
        EnemySpawnSaveData Migrate(EnemySpawnSaveData data, string sourceDescription);
    }
}
