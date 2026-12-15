using OutwardModsCommunicator.EventBus;

namespace OutwardGameSettings.Events.Publishers
{
    public static class EnemyWaveEventsPublisher
    {
        public const string EnemyWaveStartBegin = "EnemiesWave@StartWave_Begin";
        public const string EnemyWaveStartEnd = "EnemiesWave@StartWave_End";

        public const string EnemyWarStartBegin = "EnemyWaveManager@StartWar_Begin";
        public const string EnemyWarStartEnd = "EnemyWaveManager@StartWar_End";

        public const string EnemyWandererSpawnBegin = "EnemyWaveManager@SpawnWanderer_Begin";
        public const string EnemyWandererSpawnEnd = "EnemyWaveManager@SpawnWanderer_End";

        public static void Register()
        {
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWaveStartBegin, "Event is fired before ambush/wave enemies are spawned.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWaveStartEnd, "Event is fired after all ambush enemies has been spawned.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWarStartBegin, "Event is fired before war waves start spawning.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWarStartEnd, "Event is fired after all war enemies has been spawned.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWandererSpawnBegin, "Event is fired before a wanderer is spawned.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnemyWandererSpawnEnd, "Event is fired after wanderer has spawned.");
        }

        public static void SendEnemyWaveStartBegin(string waveId, string enemyNamePrefix, int plannedEnemies, bool shouldNotify, bool isWar)
        {
            EventPublishHelper.Publish(EnemyWaveStartBegin,
                ("waveId", waveId),
                ("enemyNamePrefix", enemyNamePrefix),
                ("plannedEnemies", plannedEnemies),
                ("shouldNotify", shouldNotify),
                ("isWar", isWar));
        }

        public static void SendEnemyWaveStartEnd(string waveId, string enemyNamePrefix, int plannedEnemies, bool shouldNotify, bool isWar)
        {
            EventPublishHelper.Publish(EnemyWaveStartEnd,
                ("waveId", waveId),
                ("enemyNamePrefix", enemyNamePrefix),
                ("plannedEnemies", plannedEnemies),
                ("shouldNotify", shouldNotify),
                ("isWar", isWar));
        }

        public static void SendEnemyWarStartBegin(int wavesAmount)
        {
            EventPublishHelper.Publish(EnemyWarStartBegin, ("wavesAmount", wavesAmount));
        }

        public static void SendEnemyWarStartEnd(int wavesAmount)
        {
            EventPublishHelper.Publish(EnemyWarStartEnd, ("wavesAmount", wavesAmount));
        }

        public static void SendEnemyWandererSpawnBegin(int waveIndex, string waveId)
        {
            EventPublishHelper.Publish(EnemyWandererSpawnBegin,
                ("waveIndex", waveIndex),
                ("waveId", waveId));
        }

        public static void SendEnemyWandererSpawnEnd(int waveIndex, string waveId)
        {
            EventPublishHelper.Publish(EnemyWandererSpawnEnd,
                ("waveIndex", waveIndex),
                ("waveId", waveId));
        }
    }
}
