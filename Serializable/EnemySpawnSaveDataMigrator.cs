using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    public sealed class EnemySpawnSaveDataMigrator : IEnemySpawnSaveDataMigrator
    {
        public EnemySpawnSaveData Migrate(EnemySpawnSaveData data, string sourceDescription)
        {
            if (data == null)
                return new EnemySpawnSaveData();

            int version = data.SaveVersion;

            // Unversioned documents are the original pre-schema format.
            if (version <= 0)
                version = 1;

            if (version > EnemySpawnSaveData.CurrentSaveVersion)
            {
                // Don't silently downgrade a newer document; surface it. Caller decides.
                throw new NotSupportedException(
                    $"EnemySpawnSaveData document '{sourceDescription}' has SaveVersion {version} " +
                    $"which is newer than supported {EnemySpawnSaveData.CurrentSaveVersion}.");
            }

            if (version < EnemySpawnSaveDataMigrationV2.Version)
                EnemySpawnSaveDataMigrationV2.Apply(data);

            data.SaveVersion = EnemySpawnSaveData.CurrentSaveVersion;
            data.Records ??= new List<EnemySpawnRecord>();
            return data;
        }
    }
}
