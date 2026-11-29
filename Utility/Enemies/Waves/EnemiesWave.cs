using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Events;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Helpers.Generic;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Waves
{
    public class EnemiesWave
    {
        private List<EnemyTemplate> enemies = new();

        private int minEnemies = 1;
        private int maxEnemies = 5;

        private int minRadiusSpawn = 20;
        private int maxRadiusSpawn = 40;

        private string notificationMessage = "Enemies are ambushing!";
        private string enemyNamePrefix = "Ambush Enemy";

        List<GlobalAudioManager.Sounds> ambushSounds = new List<GlobalAudioManager.Sounds>();

        private List<Vector3> cachedPositions = new();

        public EnemiesWave()
        {
        }

        public EnemiesWave(
            List<GlobalAudioManager.Sounds> ambushPossibleSounds,
            string notificationMessage = "Enemies are ambushing!",
            string enemyNamePrefix = "Ambush Enemy",
            int minEnemies = 1,
            int maxEnemies = 5,
            int minRadius = 20,
            int maxRadius = 40
        )
        {
            AmbushSounds = ambushPossibleSounds;
            EnemyNamePrefix = enemyNamePrefix;
            NotificationMessage = notificationMessage;
            MinEnemies = minEnemies;
            MaxEnemies = maxEnemies;
            MinRadiusSpawn = minRadius;
            MaxRadiusSpawn = maxRadius;
        }

        public int MinEnemies { get => minEnemies; set => minEnemies = value; }
        public int MaxEnemies { get => maxEnemies; set => maxEnemies = value; }
        public int MinRadiusSpawn { get => minRadiusSpawn; set => minRadiusSpawn = value; }
        public int MaxRadiusSpawn { get => maxRadiusSpawn; set => maxRadiusSpawn = value; }
        public string NotificationMessage { get => notificationMessage; set => notificationMessage = value; }
        public string EnemyNamePrefix { get => enemyNamePrefix; set => enemyNamePrefix = value; }
        public List<EnemyTemplate> Enemies { get => enemies; set => enemies = value; }
        public List<GlobalAudioManager.Sounds> AmbushSounds { get => ambushSounds; set => ambushSounds = value; }
        public EnemiesWaveTypes WaveType { get; set; }

        public virtual IEnumerator StartWave(bool shouldNotify = true, bool isWar = false)
        {
            Character masterCharacter = CharacterManager.Instance.GetFirstLocalCharacter();

            if (masterCharacter == null)
                yield break;

            int totalEnemies = UnityEngine.Random.Range(MinEnemies, MaxEnemies);
            int allowedEnemies = CapSpawnCountToSceneLimit(totalEnemies);
            if (allowedEnemies <= 0)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemiesWave@StartWave skipped: scene spawn limit reached for wave='{WaveType}' scene='{SceneManagerHelper.ActiveSceneName}'.");
#endif
                yield break;
            }

            yield return EnemyWaveManager.Instance.StartCoroutine(PrepareSpawnPositions(allowedEnemies));

            bool scaleByPartyWealth = EnemiesConfigs.ScaleScenarioEnemiesPower.Value;
            int partyWealth = scaleByPartyWealth ? CharacterHelpers.GetLobbiesSilverWorth() : 0;
            yield return EnemyWaveManager.Instance.StartCoroutine(SpawnEnemies(EnemyNamePrefix, partyWealth, scaleByPartyWealth));

            if (shouldNotify)
                NotificationsManager.Instance.BroadcastGlobalTopNotification(NotificationMessage);

            int randomAudio = UnityEngine.Random.Range(0, AmbushSounds.Count);

            Global.AudioManager.PlaySoundAtPosition(AmbushSounds[randomAudio], masterCharacter.transform.position);

            if (!isWar)
                EventBusPublisher.SendEnemyWaveStarted();
        }

        IEnumerator PrepareSpawnPositions(int totalPositions)
        {
            cachedPositions.Clear();

            Character masterCharacter = CharacterManager.Instance.GetFirstLocalCharacter();

            if (masterCharacter == null)
                yield break;

            Vector3 position;

            for (int i = 0; i < totalPositions; i++)
            {
                position = LocationHelpers.GetRandomNavMeshPosition(
                    masterCharacter.transform.position,
                    MinRadiusSpawn,
                    MaxRadiusSpawn,
                    60
                );

                if (position != Vector3.zero)
                {
                    cachedPositions.Add(position);
                }

                // yield every few iterations to avoid frame freeze
                if (i % 3 == 0)
                    yield return null;
            }
        }

        IEnumerator SpawnEnemies(string enemyName)
        {
            foreach (var position in cachedPositions)
            {
                if (!CanSpawnAnotherEnemy())
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemiesWave@SpawnEnemies stopped: spawn limit reached wave='{WaveType}' scene='{SceneManagerHelper.ActiveSceneName}'.");
#endif
                    yield break;
                }

                EnemyTemplate enemy = AddEnemy(enemyName, position);
                RegisterSpawn(enemy, position, 0, false);
                yield return new WaitForSeconds(0.1f); // delay between spawns
            }
        }

        IEnumerator SpawnEnemies(string enemyName, int equipmentPrice = 0, bool scaleByPartyWealth = true)
        {
            int totalMoney = equipmentPrice;

            foreach (var position in cachedPositions.ToList())
            {
                if (!CanSpawnAnotherEnemy())
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemiesWave@SpawnEnemies(scaled) stopped: spawn limit reached wave='{WaveType}' scene='{SceneManagerHelper.ActiveSceneName}'.");
#endif
                    yield break;
                }

                EnemyTemplate enemy;
                int usedBudget = 0;

                if (scaleByPartyWealth)
                {
                    enemy = AddEnemy(enemyName, position, out int unusedMoney, totalMoney);
                    usedBudget = Mathf.Clamp(totalMoney - Mathf.Clamp(unusedMoney, 0, totalMoney), 0, totalMoney);
                    totalMoney -= Mathf.Clamp(unusedMoney, 0, totalMoney);
                }
                else
                {
                    enemy = AddEnemy(enemyName, position);
                }

                RegisterSpawn(enemy, position, usedBudget, scaleByPartyWealth);
                yield return new WaitForSeconds(0.1f); // delay between spawns
            }
        }

        protected int CapSpawnCountToSceneLimit(int requestedCount)
        {
            try
            {
                if (requestedCount <= 0)
                    return 0;

                string sceneName = SceneManagerHelper.ActiveSceneName;
                int remaining = EnemyWaveManager.Instance?.SpawnPersistence?.GetRemainingSpawnSlotsForScene(sceneName) ?? requestedCount;
                int allowed = Mathf.Clamp(Mathf.Min(requestedCount, remaining), 0, requestedCount);

#if DEBUG
                if (allowed < requestedCount)
                {
                    OutwardGameSettings.LogMessage($"EnemiesWave@CapSpawnCountToSceneLimit wave='{WaveType}' scene='{sceneName}' requested={requestedCount} allowed={allowed} max={EnemyWaveManager.Instance?.SpawnPersistence?.GetMaxEnemiesPerScene()}");
                }
#endif
                return allowed;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemiesWave@CapSpawnCountToSceneLimit failed wave='{WaveType}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return Mathf.Max(0, requestedCount);
            }
        }

        protected bool CanSpawnAnotherEnemy()
        {
            try
            {
                string sceneName = SceneManagerHelper.ActiveSceneName;
                return EnemyWaveManager.Instance?.SpawnPersistence?.CanSpawnNewManagedEnemy(sceneName, 1) ?? true;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemiesWave@CanSpawnAnotherEnemy failed wave='{WaveType}': {ex.Message}");
#else
                _ = ex;
#endif
                return true;
            }
        }

        public EnemyTemplate AddEnemyAroundMaster(string name)
        {
            if (!CanSpawnAnotherEnemy())
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemiesWave@AddEnemyAroundMaster skipped: spawn limit reached wave='{WaveType}' scene='{SceneManagerHelper.ActiveSceneName}'.");
#endif
                return new EnemyTemplate();
            }

            Character masterCharacter = CharacterManager.Instance.GetFirstLocalCharacter();

            if (masterCharacter == null)
                return new EnemyTemplate();

            Vector3 randomLocation = LocationHelpers.GetRandomNavMeshPosition(masterCharacter.transform.position, MinRadiusSpawn, MaxRadiusSpawn);

            if (randomLocation == Vector3.zero)
                randomLocation = masterCharacter.transform.position;

            EnemyTemplate enemyTemplate = AddEnemy(name, randomLocation);
            RegisterSpawn(enemyTemplate, randomLocation, 0, false);
            return enemyTemplate;
        }

        public virtual EnemyTemplate AddEnemy(string name, Vector3 position, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            unusedMoney = 0;
            return new EnemyTemplate();
        }

        public virtual EnemyTemplate AddEnemy(string name, Vector3 position, string characterUid = null)
        {
            return new EnemyTemplate();
        }

        public virtual EnemyTemplate RespawnFromRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return null;

            Vector3 position = new Vector3(record.PosX, record.PosY, record.PosZ);
            EnemyTemplate template = CreateTemplateForRestore(record, position);
            if (template == null)
            {
                OutwardGameSettings.LogMessage($"EnemiesWave@RespawnFromRecord failed to create restore template wave='{WaveType}' uid='{record.SpawnedCharacterUID}'");
                return null;
            }

            try
            {
                template.SpawnRestored(record);
                return template;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemiesWave@RespawnFromRecord failed wave='{WaveType}' uid='{record.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return null;
            }
        }

        /// <summary>
        /// Creates a wave/template instance for restore. Subclasses should return their concrete template type
        /// with default AI/faction/config, without randomizing equipment/stats/skills.
        /// </summary>
        protected virtual EnemyTemplate CreateTemplateForRestore(EnemySpawnRecord record, Vector3 position)
        {
            return new EnemyTemplate
            {
                Name = record?.SpawnName ?? EnemyNamePrefix,
                AddCombatAI = true,
                SpawnPosition = position,
                Template = new SL_Character()
                {
                    Name = record?.SpawnName ?? EnemyNamePrefix,
                    UID = record?.SpawnedCharacterUID ?? UID.Generate().Value,
                }
            };
        }

        protected void RegisterSpawn(EnemyTemplate enemy, Vector3 position, int equipmentPrice, bool scaleByPartyWealth)
        {
            if (enemy?.Character == null || string.IsNullOrEmpty(enemy.Character.UID))
                return;

            EnemyWaveManager.Instance.SpawnPersistence?.RegisterSpawn(this, enemy, position, equipmentPrice, scaleByPartyWealth);
        }

        public void CleanDeadBodies()
        {
            int totalAliveEnemies = 0;
            int totalDeadEnemies = 0;

            foreach (EnemyTemplate enemy in enemies.ToList())
            {
                if (enemy == null)
                {
                    Enemies.Remove(enemy);
                    continue;
                }

                if (enemy.Character != null && enemy.Character.Alive)
                {
                    totalAliveEnemies++;
                    continue;
                }

                if (enemy.Character != null && !string.IsNullOrEmpty(enemy.Character.UID))
                    EnemyWaveManager.Instance.SpawnPersistence?.MarkDead(enemy.Character.UID);

                DestroyEnemy(enemy);
                totalDeadEnemies++;
            }

            OutwardGameSettings.LogMessage($"EnemiesWave@CleanDeadBodies Total Alive Enemies: {totalAliveEnemies} Total Dead Enemies: {totalDeadEnemies}");
        }

        public void DestroyEnemy(EnemyTemplate dummy)
        {
            if (Enemies.Contains(dummy))
                Enemies.Remove(dummy);

            if (dummy != null && dummy.CharacterExists)
                dummy.DestroyCharacter();
        }
    }
}
