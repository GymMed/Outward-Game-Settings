using OutwardGameSettings.Events.Publishers;

namespace OutwardGameSettings.Events
{
    /// <summary>
    /// Facade for backward-compatible event publishing. Domain events live in Events/Publishers.
    /// </summary>
    public static class EventBusPublisher
    {
        public const string EnchantmentMenuTryEnchant = EnchantmentEventsPublisher.EnchantmentMenuTryEnchant;
        public const string EnchantmentTableDoneEnchantingFail = EnchantmentEventsPublisher.EnchantmentTableDoneEnchantingFail;
        public const string EnchantmentTableDoneEnchantingSuccess = EnchantmentEventsPublisher.EnchantmentTableDoneEnchantingSuccess;
        public const string CharacterOnReceiveHitLearnedSkill = EnchantmentEventsPublisher.CharacterOnReceiveHitLearnedSkill;

        public const string EnemyWaveStarted = EnemyWaveEventsPublisher.EnemyWaveStartEnd;
        public const string EnemyWaveStartBegin = EnemyWaveEventsPublisher.EnemyWaveStartBegin;
        public const string EnemyWaveStartEnd = EnemyWaveEventsPublisher.EnemyWaveStartEnd;

        public const string EnemyWarStarted = EnemyWaveEventsPublisher.EnemyWarStartEnd;
        public const string EnemyWarStartBegin = EnemyWaveEventsPublisher.EnemyWarStartBegin;
        public const string EnemyWarStartEnd = EnemyWaveEventsPublisher.EnemyWarStartEnd;

        public const string EnemyWandererSpawned = EnemyWaveEventsPublisher.EnemyWandererSpawnEnd;
        public const string EnemyWandererSpawnBegin = EnemyWaveEventsPublisher.EnemyWandererSpawnBegin;
        public const string EnemyWandererSpawnEnd = EnemyWaveEventsPublisher.EnemyWandererSpawnEnd;

        public const string CustomSeasonStartBegin = SeasonEventsPublisher.CustomSeasonStartBegin;
        public const string CustomSeasonStartEnd = SeasonEventsPublisher.CustomSeasonStartEnd;
        public const string FoggySpiritsFogTransitionBegin = SeasonEventsPublisher.FoggySpiritsFogTransitionBegin;
        public const string FoggySpiritsFogTransitionEnd = SeasonEventsPublisher.FoggySpiritsFogTransitionEnd;

        public static void SendTryEnchant(EnchantmentMenu enchantmentMenu) => EnchantmentEventsPublisher.SendTryEnchant(enchantmentMenu);
        public static void SendFailEnchanting(EnchantmentTable enchantmentTable) => EnchantmentEventsPublisher.SendFailEnchanting(enchantmentTable);
        public static void SendSuccessEnchanting(EnchantmentTable enchantmentTable) => EnchantmentEventsPublisher.SendSuccessEnchanting(enchantmentTable);
        public static void SendLearnedSkillOnKill(int skillId) => EnchantmentEventsPublisher.SendLearnedSkillOnKill(skillId);

        public static void SendEnemyWaveStarted() => EnemyWaveEventsPublisher.SendEnemyWaveStartEnd(string.Empty, string.Empty, 0, false, false);
        public static void SendEnemyWaveStartBegin(string waveId, string enemyNamePrefix, int plannedEnemies, bool shouldNotify, bool isWar) =>
            EnemyWaveEventsPublisher.SendEnemyWaveStartBegin(waveId, enemyNamePrefix, plannedEnemies, shouldNotify, isWar);
        public static void SendEnemyWaveStartEnd(string waveId, string enemyNamePrefix, int plannedEnemies, bool shouldNotify, bool isWar) =>
            EnemyWaveEventsPublisher.SendEnemyWaveStartEnd(waveId, enemyNamePrefix, plannedEnemies, shouldNotify, isWar);

        public static void SendEnemyWarStarted() => EnemyWaveEventsPublisher.SendEnemyWarStartEnd(0);
        public static void SendEnemyWarStartBegin(int wavesAmount) => EnemyWaveEventsPublisher.SendEnemyWarStartBegin(wavesAmount);
        public static void SendEnemyWarStartEnd(int wavesAmount) => EnemyWaveEventsPublisher.SendEnemyWarStartEnd(wavesAmount);

        public static void SendEnemyWandererSpawned() => EnemyWaveEventsPublisher.SendEnemyWandererSpawnEnd(-1, string.Empty);
        public static void SendEnemyWandererSpawnBegin(int waveIndex, string waveId) => EnemyWaveEventsPublisher.SendEnemyWandererSpawnBegin(waveIndex, waveId);
        public static void SendEnemyWandererSpawnEnd(int waveIndex, string waveId) => EnemyWaveEventsPublisher.SendEnemyWandererSpawnEnd(waveIndex, waveId);

        public static void SendCustomSeasonStartBegin(int seasonAreaId, int previousSeasonIndex, string previousSeasonName, string previousCustomSeasonName, int newSeasonIndex, string newSeasonName, string newCustomSeasonName, string reason) =>
            SeasonEventsPublisher.SendCustomSeasonStartBegin(seasonAreaId, previousSeasonIndex, previousSeasonName, previousCustomSeasonName, newSeasonIndex, newSeasonName, newCustomSeasonName, reason);
        public static void SendCustomSeasonStartEnd(int seasonAreaId, int previousSeasonIndex, string previousSeasonName, string previousCustomSeasonName, int newSeasonIndex, string newSeasonName, string newCustomSeasonName, string reason) =>
            SeasonEventsPublisher.SendCustomSeasonStartEnd(seasonAreaId, previousSeasonIndex, previousSeasonName, previousCustomSeasonName, newSeasonIndex, newSeasonName, newCustomSeasonName, reason);

        public static void SendFoggySpiritsFogTransitionBegin(float fromFog, float toFog, float durationSeconds, string reason, int direction, int steps) =>
            SeasonEventsPublisher.SendFoggySpiritsFogTransitionBegin(fromFog, toFog, durationSeconds, reason, direction, steps);
        public static void SendFoggySpiritsFogTransitionEnd(float fromFog, float toFog, float durationSeconds, string reason, int direction, bool interrupted) =>
            SeasonEventsPublisher.SendFoggySpiritsFogTransitionEnd(fromFog, toFog, durationSeconds, reason, direction, interrupted);
    }
}
