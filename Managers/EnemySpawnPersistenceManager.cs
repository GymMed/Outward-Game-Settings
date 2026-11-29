using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Skills;
using OutwardGameSettings.Utility.Enemies.Waves;
using OutwardGameSettings.Utility.Enums;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutwardGameSettings.Managers
{
    public class EnemySpawnPersistenceManager
    {
        private readonly Dictionary<string, EnemySpawnRecord> _recordsByUid = new Dictionary<string, EnemySpawnRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UnityEngine.Events.UnityAction> _deathHandlers = new Dictionary<string, UnityEngine.Events.UnityAction>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loadedSceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _dirtySceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _legacyMigrationDoneForCharacters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _captureCoroutinesRunning = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _restoreCoroutinesRunning = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _restorePending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _combatFinalizeNeeded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private string _loadedCharacterUid;
        private Coroutine _respawnCoroutine;
        private Coroutine _periodicSaveCoroutine;
        private bool _sceneHooksInitialized;
        private string _lastRespawnSceneName;
        private string _lastRespawnCharacterUid;

        public EnemySpawnRecord GetRecord(string spawnedCharacterUid)
        {
            if (string.IsNullOrEmpty(spawnedCharacterUid))
                return null;

            _recordsByUid.TryGetValue(spawnedCharacterUid, out EnemySpawnRecord record);
            return record;
        }

        public void Init()
        {
            if (_sceneHooksInitialized)
                return;

            SceneManager.sceneUnloaded += OnUnitySceneUnloaded;
            _sceneHooksInitialized = true;
        }

        public void RegisterSpawn(EnemiesWave wave, EnemyTemplate enemy, Vector3 position, int equipmentPrice, bool scaleByPartyWealth)
        {
            try
            {
                if (wave == null || enemy?.Character == null)
                    return;

                Character character = enemy.Character;
                string characterUid = character.UID;
                if (string.IsNullOrEmpty(characterUid))
                    return;

                if (!TryResolveOwnerUid(out string ownerUid))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RegisterSpawn skipped: no owner UID for spawned '{characterUid}'");
#endif
                    return;
                }

                LoadForCharacter(ownerUid);
                string sceneName = SceneManagerHelper.ActiveSceneName;
                EnsureSceneLoaded(ownerUid, sceneName);

                if (!_recordsByUid.TryGetValue(characterUid, out EnemySpawnRecord record))
                {
                    record = new EnemySpawnRecord();
                    _recordsByUid[characterUid] = record;
                }

                record.SpawnedCharacterUID = characterUid;
                record.SceneName = sceneName;
                record.WaveType = wave.WaveType.ToString();
                record.SpawnName = enemy.Name ?? wave.EnemyNamePrefix ?? character.Name;
                record.PosX = position.x;
                record.PosY = position.y;
                record.PosZ = position.z;

                Quaternion rot = Quaternion.identity;
                try { rot = character.transform.rotation; } catch { /* ignore */ }
                record.RotX = rot.x;
                record.RotY = rot.y;
                record.RotZ = rot.z;
                record.RotW = rot.w;

                record.EquipmentPrice = Mathf.Max(0, equipmentPrice);
                record.ScaleByPartyWealth = scaleByPartyWealth;
                record.IsDead = IsCharacterDead(character);
                try { record.AIType = enemy.AIType.ToString(); } catch { /* ignore */ }
                try
                {
                    Vector3 s = character.transform.localScale;
                    record.ScaleX = s.x; record.ScaleY = s.y; record.ScaleZ = s.z;
                }
                catch { /* ignore */ }

                BindDeathHandler(character);
                MarkSceneDirty(sceneName);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RegisterSpawn uid='{characterUid}' owner='{ownerUid}' scene='{record.SceneName}' wave='{record.WaveType}' pos={position} dead={record.IsDead}");
#endif

                // Defer heavy capture/save to coroutine to avoid spawn-burst stalls/crashes during war/wave spawns.
                BeginCaptureStateWhenReady(ownerUid, record, character, initialDelay: 1.5f);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RegisterSpawn failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void MarkDead(string spawnedCharacterUid)
        {
            try
            {
                if (string.IsNullOrEmpty(spawnedCharacterUid))
                    return;

                if (!TryResolveOwnerUid(out string ownerUid))
                    return;

                LoadForCharacter(ownerUid);
                _deathHandlers.Remove(spawnedCharacterUid);
                _captureCoroutinesRunning.Remove(spawnedCharacterUid);
                _restoreCoroutinesRunning.Remove(spawnedCharacterUid);
                _restorePending.Remove(spawnedCharacterUid);
                _combatFinalizeNeeded.Remove(spawnedCharacterUid);
                EnemySpawnRestoreReadiness.ClearRestoreGrace(spawnedCharacterUid);

                if (!_recordsByUid.TryGetValue(spawnedCharacterUid, out EnemySpawnRecord record))
                    return;

                string sceneName = record.SceneName;
                _recordsByUid.Remove(spawnedCharacterUid);
                MarkSceneDirty(sceneName);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MarkDead uid='{spawnedCharacterUid}' owner='{ownerUid}' scene='{sceneName}'");
#endif
                SaveSceneForCharacter(ownerUid, sceneName);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MarkDead failed uid='{spawnedCharacterUid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void SaveCurrentCharacter()
        {
            try
            {
                if (!TryResolveOwnerUid(out string characterUid))
                    return;

                SaveForCharacter(characterUid);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@SaveCurrentCharacter failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void SaveForCharacter(string characterUid)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUid))
                    return;

                LoadForCharacter(characterUid);
                CaptureLiveCharacterStates();
                PruneInvalidRecords();

                List<string> sceneNames = GetLoadedOrTrackedSceneNames();
                foreach (string sceneName in sceneNames)
                {
                    SaveSceneForCharacter(characterUid, sceneName);
                }

                _loadedCharacterUid = characterUid;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@SaveForCharacter failed uid='{characterUid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void LoadCurrentCharacterIfNeeded()
        {
            try
            {
                if (!TryResolveOwnerUid(out string characterUid))
                    return;

                LoadForCharacter(characterUid);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@LoadCurrentCharacterIfNeeded failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void OnSceneLoaded()
        {
            try
            {
                LoadCurrentCharacterIfNeeded();
                BeginPeriodicSave();
                BeginRespawnForCurrentScene();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@OnSceneLoaded failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void BeginRespawnForCurrentScene()
        {
            try
            {
                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                    return;

                string sceneName = SceneManagerHelper.ActiveSceneName;
                if (string.IsNullOrEmpty(sceneName))
                    return;

                if (!TryResolveOwnerUid(out string ownerUid))
                    return;

                if (_respawnCoroutine != null
                    && string.Equals(_lastRespawnSceneName, sceneName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(_lastRespawnCharacterUid, ownerUid, StringComparison.OrdinalIgnoreCase))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BeginRespawnForCurrentScene skipped duplicate for uid='{ownerUid}' scene='{sceneName}'");
#endif
                    return;
                }

                if (_respawnCoroutine != null)
                    runner.StopCoroutine(_respawnCoroutine);

                _lastRespawnSceneName = sceneName;
                _lastRespawnCharacterUid = ownerUid;
                _respawnCoroutine = runner.StartCoroutine(RespawnCurrentSceneRoutine(sceneName, ownerUid));
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BeginRespawnForCurrentScene failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void LoadForCharacter(string characterUid)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUid))
                    return;

                if (string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase))
                {
                    EnsureLegacyMigration(characterUid);
                    return;
                }

                if (!string.IsNullOrEmpty(_loadedCharacterUid)
                    && !string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase))
                {
                    _recordsByUid.Clear();
                    _deathHandlers.Clear();
                    _loadedSceneNames.Clear();
                    _dirtySceneNames.Clear();
                    _captureCoroutinesRunning.Clear();
                    _restoreCoroutinesRunning.Clear();
                    _restorePending.Clear();
                    _combatFinalizeNeeded.Clear();
                    EnemySpawnRestoreReadiness.ClearAllRestoreGrace();
                    _lastRespawnSceneName = null;
                    _lastRespawnCharacterUid = null;
                }

                _loadedCharacterUid = characterUid;
                EnsureLegacyMigration(characterUid);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@LoadForCharacter uid='{characterUid}' loadedScenes={_loadedSceneNames.Count} records={_recordsByUid.Count}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@LoadForCharacter failed uid='{characterUid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void EnsureSceneLoaded(string characterUid, string sceneName)
        {
            if (string.IsNullOrEmpty(characterUid) || string.IsNullOrEmpty(sceneName))
                return;

            if (_loadedSceneNames.Contains(sceneName))
                return;

            try
            {
                EnsureLegacyMigration(characterUid);
                EnemySpawnSaveData data = DataSerializer.Instance.LoadCharacterEnemySpawnsForScene(characterUid, sceneName);
                MergeSceneRecordsFromDisk(sceneName, data);
                _loadedSceneNames.Add(sceneName);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureSceneLoaded uid='{characterUid}' scene='{sceneName}' recordsInMemory={CountRecordsForScene(sceneName)}");
#endif
            }
            catch (Exception ex)
            {
                _loadedSceneNames.Add(sceneName); // prevent tight retry loops on broken files
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureSceneLoaded failed uid='{characterUid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void EnsureLegacyMigration(string characterUid)
        {
            if (string.IsNullOrEmpty(characterUid) || _legacyMigrationDoneForCharacters.Contains(characterUid))
                return;

            _legacyMigrationDoneForCharacters.Add(characterUid);

            try
            {
                string legacyPath = PathsManager.GetLegacyCharacterEnemySpawnsFilePath(characterUid);
                if (!File.Exists(legacyPath))
                    return;

                EnemySpawnSaveData legacyData = DataSerializer.Instance.LoadCharacterEnemySpawns(characterUid);
                List<EnemySpawnRecord> records = legacyData?.Records;
                if (records == null)
                    return;

                Dictionary<string, List<EnemySpawnRecord>> byScene = new Dictionary<string, List<EnemySpawnRecord>>(StringComparer.OrdinalIgnoreCase);
                foreach (EnemySpawnRecord record in records)
                {
                    if (record == null || record.IsDead || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                        continue;

                    string sceneName = string.IsNullOrEmpty(record.SceneName) ? "_unknown" : record.SceneName;
                    if (!byScene.TryGetValue(sceneName, out List<EnemySpawnRecord> list))
                    {
                        list = new List<EnemySpawnRecord>();
                        byScene[sceneName] = list;
                    }

                    list.Add(CloneRecord(record));
                }

                bool allSaved = true;
                foreach (KeyValuePair<string, List<EnemySpawnRecord>> pair in byScene)
                {
                    EnemySpawnSaveData sceneData = new EnemySpawnSaveData { Records = pair.Value };
                    if (!DataSerializer.Instance.SaveCharacterEnemySpawnsForScene(characterUid, pair.Key, sceneData))
                        allSaved = false;
                }

                if (allSaved)
                {
                    File.Delete(legacyPath);
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureLegacyMigration uid='{characterUid}' migrated legacy file '{legacyPath}' scenes={byScene.Count}");
#endif
                }
                else
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureLegacyMigration uid='{characterUid}' kept legacy file because one or more scene files failed to save: '{legacyPath}'");
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureLegacyMigration failed uid='{characterUid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void MergeSceneRecordsFromDisk(string sceneName, EnemySpawnSaveData data)
        {
            if (string.IsNullOrEmpty(sceneName) || data?.Records == null)
                return;

            List<string> toRemove = _recordsByUid.Values
                .Where(r => r != null && string.Equals(r.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                .Select(r => r.SpawnedCharacterUID)
                .Where(uid => !string.IsNullOrEmpty(uid))
                .ToList();
            foreach (string uid in toRemove)
            {
                _recordsByUid.Remove(uid);
                _deathHandlers.Remove(uid);
                _captureCoroutinesRunning.Remove(uid);
                _restoreCoroutinesRunning.Remove(uid);
                _restorePending.Remove(uid);
                _combatFinalizeNeeded.Remove(uid);
                EnemySpawnRestoreReadiness.ClearRestoreGrace(uid);
            }

            foreach (EnemySpawnRecord diskRecord in data.Records)
            {
                try
                {
                    if (diskRecord == null || string.IsNullOrEmpty(diskRecord.SpawnedCharacterUID) || diskRecord.IsDead)
                        continue;

                    EnemySpawnRecord clone = CloneRecord(diskRecord);
                    if (string.IsNullOrEmpty(clone.SceneName))
                        clone.SceneName = sceneName;

                    _recordsByUid[clone.SpawnedCharacterUID] = clone;
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MergeSceneRecordsFromDisk failed record scene='{sceneName}': {ex.Message}");
#else
                    _ = ex;
#endif
                }
            }
        }

        private void BeginPeriodicSave()
        {
            try
            {
                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                    return;

                if (_periodicSaveCoroutine != null)
                    runner.StopCoroutine(_periodicSaveCoroutine);

                _periodicSaveCoroutine = runner.StartCoroutine(PeriodicSaveRoutine());
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BeginPeriodicSave failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private IEnumerator PeriodicSaveRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(30f);
                try
                {
                    SaveCurrentCharacter();
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@PeriodicSaveRoutine failed: {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }
            }
        }

        private void OnUnitySceneUnloaded(Scene scene)
        {
            try
            {
                if (!TryResolveOwnerUid(out string characterUid))
                    return;

                if (!string.IsNullOrEmpty(_loadedCharacterUid)
                    && !string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                string sceneName = scene.name;
                if (string.IsNullOrEmpty(sceneName))
                    return;

                CaptureLiveCharacterStates();
                PruneInvalidRecords();
                SaveSceneForCharacter(characterUid, sceneName);
                ReleaseSceneFromMemory(sceneName);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@OnUnitySceneUnloaded failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private IEnumerator RespawnCurrentSceneRoutine(string sceneName, string ownerUid)
        {
            try
            {
                RestoreDiagnostics.ResetSession($"scene={sceneName} owner={ownerUid}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine begin scene='{sceneName}' owner='{ownerUid}'");
#endif
                yield return WaitForSceneReady();

                if (string.IsNullOrEmpty(ownerUid) || !string.Equals(_loadedCharacterUid, ownerUid, StringComparison.OrdinalIgnoreCase))
                    LoadForCharacter(ownerUid);

                EnsureSceneLoaded(ownerUid, sceneName);
                CaptureLiveCharacterStates();
                PruneInvalidRecords();

                List<EnemySpawnRecord> sceneRecords = _recordsByUid.Values
                    .Where(r => r != null && !r.IsDead && string.Equals(r.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.SpawnedCharacterUID, StringComparer.OrdinalIgnoreCase)
                    .ToList();

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine scene='{sceneName}' records={sceneRecords.Count} totalLoaded={_recordsByUid.Count}");
#endif

                bool changed = false;
                int restoreAttemptsStarted = 0;
                int restoreBatchSize = EnemySpawnThrottle.GetRestoreBatchSize();
                List<string> restoreBatchUids = new List<string>(restoreBatchSize);
                int batchIndex = 0;

                for (int recordIndex = 0; recordIndex < sceneRecords.Count; recordIndex++)
                {
                    EnemySpawnRecord record = sceneRecords[recordIndex];
                    bool recordChanged = false;
                    bool spawnedForRestore = false;
                    try
                    {
                        if (record == null || string.IsNullOrEmpty(record.SpawnedCharacterUID) || string.IsNullOrEmpty(record.WaveType))
                        {
                            if (record != null && !string.IsNullOrEmpty(record.SpawnedCharacterUID))
                                _recordsByUid.Remove(record.SpawnedCharacterUID);
                            recordChanged = true;
                            goto NextRecord;
                        }

                        Character existing = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                        if (existing != null)
                        {
                            BindDeathHandler(existing);
                            if (IsCharacterDead(existing))
                            {
                                _recordsByUid.Remove(record.SpawnedCharacterUID);
                                recordChanged = true;
                            }
                            else
                            {
                                if (record.LearnedSkillItemIds != null && record.LearnedSkillItemIds.Count > 0
                                    && existing.GetComponent<EnemySkillSetupMarker>() == null)
                                {
                                    // Pass all saved skills for SkillKnowledge preservation; batch splits AI-eligible attach.
                                    List<int> rescanSkills = new List<int>(record.LearnedSkillItemIds);
                                    EnemySkillDeferredAttacher.Schedule(
                                        existing, rescanSkills, "restore-rescan-existing", true);
                                }
#if DEBUG
                                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine existing alive uid='{record.SpawnedCharacterUID}' scene='{sceneName}' - skipping respawn");
#endif
                            }
                            goto NextRecord;
                        }

                        if (GetRemainingSpawnSlotsForScene(sceneName, restoreAttemptsStarted) <= 0)
                        {
#if DEBUG
                            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine skipped restore due to scene limit uid='{record.SpawnedCharacterUID}' scene='{sceneName}' max={GetMaxEnemiesPerScene()} reserved={restoreAttemptsStarted}");
#endif
                            goto NextRecord;
                        }

                        if (!TryResolveWave(record.WaveType, out EnemiesWave wave))
                        {
#if DEBUG
                            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine unknown wave type '{record.WaveType}' for UID '{record.SpawnedCharacterUID}'.");
#endif
                            goto NextRecord;
                        }

                        EnemyTemplate enemy = null;
                        try
                        {
                            enemy = wave.RespawnFromRecord(record);
                        }
                        catch (Exception ex)
                        {
                            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine failed respawning '{record.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                            OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        }

                        if (enemy?.Character == null)
                        {
#if DEBUG
                            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine respawn returned null for '{record.SpawnedCharacterUID}' in '{sceneName}'.");
#endif
                            goto NextRecord;
                        }

                        BindDeathHandler(enemy.Character);
                        _restorePending.Add(record.SpawnedCharacterUID);
                        RestoreDiagnostics.Breadcrumb("restore-enqueue", record.SpawnedCharacterUID, $"scene={sceneName} batch={batchIndex} batchSize={restoreBatchSize}");
                        EnemyWaveManager.Instance.StartCoroutine(ApplyStateWhenReady(record, enemy.Character));
                        restoreBatchUids.Add(record.SpawnedCharacterUID);
                        restoreAttemptsStarted++;
                        recordChanged = true;
                        spawnedForRestore = true;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine record failed uid='{record?.SpawnedCharacterUID}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    }

                NextRecord:
                    if (recordChanged)
                        changed = true;

                    // Spawn enemies in bulk, then wait for batch completion and inter-batch delay.
                    // This keeps per-spawn initialization intact while avoiding slow one-by-one restore serialization.
                    if (restoreBatchUids.Count >= restoreBatchSize)
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine waiting restore batch scene='{sceneName}' batch={batchIndex} count={restoreBatchUids.Count} batchSize={restoreBatchSize}");
#endif
                        IEnumerator batchWait = WaitForRestoreBatchCompletion(restoreBatchUids, sceneName);
                        while (batchWait.MoveNext())
                            yield return batchWait.Current;

                        restoreBatchUids.Clear();
                        batchIndex++;

                        bool hasMoreRecords = recordIndex < sceneRecords.Count - 1;
                        if (hasMoreRecords)
                        {
                            IEnumerator interBatchDelay = EnemySpawnThrottle.WaitForRestoreInterBatchDelay();
                            while (interBatchDelay.MoveNext())
                                yield return interBatchDelay.Current;
                        }
                    }
                    else if (spawnedForRestore)
                    {
                        // Small frame yield between bulk spawns to avoid same-frame burst while preserving fast batch pacing.
                        yield return null;
                    }
                    else
                    {
                        yield return null;
                    }
                }

                if (restoreBatchUids.Count > 0)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine waiting final restore batch scene='{sceneName}' batch={batchIndex} count={restoreBatchUids.Count} batchSize={restoreBatchSize}");
#endif
                    IEnumerator batchWait = WaitForRestoreBatchCompletion(restoreBatchUids, sceneName);
                    while (batchWait.MoveNext())
                        yield return batchWait.Current;
                    restoreBatchUids.Clear();
                }

                if (changed)
                    SaveSceneForCharacter(ownerUid, sceneName);
            }
            finally
            {
                _respawnCoroutine = null;
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine end scene='{sceneName}' owner='{ownerUid}'");
#endif
            }
        }

        private IEnumerator WaitForSceneReady()
        {
            // Reuse Sideloader scene-readiness semantics: wait for level load done, all players done loading,
            // gameplay resumed, and local character initialized. No custom hooks/events invented.
            yield return new WaitForSecondsRealtime(0.1f);

            for (int i = 0; i < 600; i++)
            {
                bool localReady = false;
                bool loadingDone = false;
                bool allPlayersDoneLoading = false;
                bool gameplayPaused = true;
                try
                {
                    Character local = CharacterManager.Instance?.GetFirstLocalCharacter();
                    localReady = local != null && local.Initialized;
                    if (NetworkLevelLoader.Instance != null)
                    {
                        loadingDone = NetworkLevelLoader.Instance.IsOverallLoadingDone;
                        allPlayersDoneLoading = NetworkLevelLoader.Instance.AllPlayerDoneLoading;
                        gameplayPaused = NetworkLevelLoader.Instance.IsGameplayPaused;
                    }
                }
                catch
                {
                    // ignore readiness probe errors
                }

                if (localReady && loadingDone && allPlayersDoneLoading && !gameplayPaused)
                {
                    RestoreDiagnostics.Breadcrumb("restore-scene-gate-ready", null, $"waited={i * 0.1f:F1}s");
                    break;
                }

                yield return new WaitForSecondsRealtime(0.1f);
            }

            // Extra settle time for SideLoader/SEP spawn/fixup after gameplay resume.
            yield return new WaitForSecondsRealtime(0.25f);
        }

        private IEnumerator WaitForRestoreBatchCompletion(List<string> batchUids, string sceneName)
        {
            if (batchUids == null || batchUids.Count == 0)
                yield break;

            float batchWaitStart = Time.realtimeSinceStartup;
            const float batchTimeoutSeconds = 90f;

            while (true)
            {
                bool anyPending = false;
                for (int i = 0; i < batchUids.Count; i++)
                {
                    string uid = batchUids[i];
                    if (string.IsNullOrEmpty(uid))
                        continue;

                    if (_restoreCoroutinesRunning.Contains(uid) || _restorePending.Contains(uid))
                    {
                        anyPending = true;
                        break;
                    }
                }

                if (!anyPending)
                    yield break;

                if (Time.realtimeSinceStartup - batchWaitStart > batchTimeoutSeconds)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@WaitForRestoreBatchCompletion timeout scene='{sceneName}' batchCount={batchUids.Count}");
                    for (int i = 0; i < batchUids.Count; i++)
                    {
                        string uid = batchUids[i];
                        if (string.IsNullOrEmpty(uid))
                            continue;

                        if (_restoreCoroutinesRunning.Contains(uid) || _restorePending.Contains(uid))
                        {
                            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@WaitForRestoreBatchCompletion clearing stuck restore uid='{uid}' scene='{sceneName}'");
                            _restoreCoroutinesRunning.Remove(uid);
                            _restorePending.Remove(uid);
                        }
                    }

                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator ApplyStateWhenReady(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
            {
                _restorePending.Remove(record?.SpawnedCharacterUID);
                yield break;
            }

            string uid = record.SpawnedCharacterUID;
            if (string.IsNullOrEmpty(uid))
            {
                _restorePending.Remove(uid);
                yield break;
            }

            if (_restoreCoroutinesRunning.Contains(uid))
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady skipped duplicate restore uid='{uid}' scene='{record.SceneName}'");
#endif
                _restorePending.Remove(uid);
                yield break;
            }

            _restorePending.Remove(uid);
            _restoreCoroutinesRunning.Add(uid);
            const string restoreActivationOwner = "persistence-post-settle";
            EnemySpawnRestoreReadiness.TryClaimRestoreActivationOwner(uid, restoreActivationOwner);
            RestoreDiagnostics.Breadcrumb("restore-begin", uid, $"scene={record.SceneName}");
#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady begin uid='{uid}' scene='{record.SceneName}' restoreAsSpawn=true");
#endif

            bool ready = false;
            try
            {
                // Restore-as-spawn: the template was built from saved record and spawned through the normal
                // SideLoader/template route (equipment during normal init, skills via normal OnSpawn/AddSkills).
                // Do NOT reapply equipment/skills or suspend AI here - that late churn caused ground loot,
                // spinning IK/models, and skill/AI crashes. Only apply runtime state that must be exact.
                for (int i = 0; i < 120; i++)
                {
                    try
                    {
                        if (character == null || IsCharacterDead(character))
                            yield break;

                        ready = EnemySpawnStateService.IsCharacterReady(character, requireSkills: true);
                        if (ready && NetworkLevelLoader.Instance != null)
                            ready = NetworkLevelLoader.Instance.IsOverallLoadingDone;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady readiness failed uid='{uid}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        yield break;
                    }

                    if (ready)
                        break;

                    yield return new WaitForSecondsRealtime(0.1f);
                }

                if (!ready)
                {
                    RestoreDiagnostics.Breadcrumb("restore-ready-timeout", uid, $"scene={record.SceneName}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady timeout uid='{uid}' scene='{record.SceneName}' - attempting best effort restore");
#endif
                }

                // Small settle to let normal spawn/init settle before applying exact transform/vitals.
                yield return new WaitForSecondsRealtime(0.1f);

                if (character == null || IsCharacterDead(character))
                    yield break;

                RestoreDiagnostics.Breadcrumb("restore-apply-before", uid, $"scene={record.SceneName} mode=restore-as-spawn");
#if DEBUG
                var eqBefore = global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.Capture(character, "restore-before-apply", record?.AIType, record);
#endif
                IEnumerator applyRoutine = null;
                try
                {
                    applyRoutine = EnemySpawnStateService.ApplyRestoreRuntimeStateCoroutine(record, character);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady apply init failed uid='{uid}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    yield break;
                }

                while (applyRoutine != null)
                {
                    bool moved;
                    object current;
                    try
                    {
                        moved = applyRoutine.MoveNext();
                        current = moved ? applyRoutine.Current : null;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady apply step failed uid='{uid}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        yield break;
                    }

                    if (!moved)
                        break;

                    yield return current;
                }

                RestoreDiagnostics.Breadcrumb("restore-apply-after", uid, $"scene={record.SceneName} mode=restore-as-spawn");
#if DEBUG
                var eqAfter = global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.Capture(character, "restore-after-apply", record?.AIType, record);
                global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogDiff(eqBefore, eqAfter, "restore-runtime-apply");
#endif

                float settleSeconds = GetRestoreSettleSeconds();
                bool animFixEnabled = IsRestoreAnimationFixEnabled();
                RestoreDiagnostics.Breadcrumb("restore-settle-begin", uid, $"scene={record.SceneName} seconds={settleSeconds:F2} animFix={animFixEnabled}");

                float elapsed = 0f;
                while (elapsed < settleSeconds)
                {
                    if (character == null || IsCharacterDead(character))
                        break;

                    float step = Mathf.Min(0.2f, settleSeconds - elapsed);
                    yield return new WaitForSecondsRealtime(step);
                    elapsed += step;
                    RestoreDiagnostics.Breadcrumb("restore-settle-tick", uid, $"scene={record.SceneName} elapsed={elapsed:F2}/{settleSeconds:F2}");
                }

                RestoreDiagnostics.Breadcrumb("restore-settle-end", uid, $"scene={record.SceneName} elapsed={elapsed:F2}/{settleSeconds:F2}");

                if (animFixEnabled && character != null && !IsCharacterDead(character))
                {
                    RestoreDiagnostics.Breadcrumb("restore-animfix-before", uid, $"scene={record.SceneName}");
                    EnemySpawnAnimationFixService.Apply(character, uid, record.SceneName);
                    RestoreDiagnostics.Breadcrumb("restore-animfix-after", uid, $"scene={record.SceneName}");
                }
                else
                {
                    RestoreDiagnostics.Breadcrumb("restore-animfix-skip", uid, $"scene={record.SceneName} enabled={animFixEnabled} dead={character == null || IsCharacterDead(character)}");
                }

                // OCD-style safety: disable AI root for proven 0.5s window, repair equipment/CurrentWeapon sync,
                // stamp conditions with buffer, then re-enable before releasing restore grace.
                if (character != null && !IsCharacterDead(character))
                {
                    yield return EnemyAIStabilizationService.RunWithAIRootDisabled(
                        character,
                        "restore-post-settle",
                        () => EnemySpawnStateService.EnsureRestoredEquipmentReadyCoroutine(record, character),
                        EnemyAIStabilizationService.MinDisableWindowSeconds,
                        reenableOnEnd: true,
                        owner: restoreActivationOwner,
                        stampDelaySeconds: EnemyAIStabilizationService.DefaultStampDelaySeconds);
                }

                if (character != null && !IsCharacterDead(character))
                {
                    EnemySpawnStateService.ApplyScale(record, character, "restore-post-settle");
                }

#if DEBUG
                global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogSnapshot(
                    character, "restore-post-settle", record?.AIType, record);
#endif

                EnemySpawnRestoreReadiness.MarkRestoreCompleted(uid);

                // Rescan safety net: if deferred skill setup never completed, schedule it on stable runner.
                try
                {
                    if (character != null && !IsCharacterDead(character)
                        && record?.LearnedSkillItemIds != null && record.LearnedSkillItemIds.Count > 0
                        && character.GetComponent<EnemySkillSetupMarker>() == null)
                    {
                        // Pass all saved skills for SkillKnowledge preservation; batch splits AI-eligible attach.
                        List<int> rescanSkills = new List<int>(record.LearnedSkillItemIds);
                        RestoreDiagnostics.Breadcrumb("restore-skill-rescan", uid, $"scene={record.SceneName} count={rescanSkills.Count}");
                        EnemySkillDeferredAttacher.Schedule(
                            character, rescanSkills, "restore-rescan-post-apply", true);
                    }
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady rescan failed uid='{uid}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                yield return new WaitForSeconds(0.1f);

                try
                {
                    if (character != null && !IsCharacterDead(character))
                    {
                        EnemySpawnStateService.Capture(record, character);
                        MarkSceneDirty(record.SceneName);
                        RestoreDiagnostics.Breadcrumb("restore-complete", uid, $"scene={record.SceneName}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady end uid='{uid}' scene='{record.SceneName}'");
#endif
                    }
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady post-capture failed uid='{uid}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }
            }
            finally
            {
                _combatFinalizeNeeded.Remove(uid);
                _restorePending.Remove(uid);
                EnemySpawnRestoreReadiness.ReleaseRestoreActivationOwner(uid, "persistence-post-settle");
                RestoreDiagnostics.Breadcrumb("restore-end", uid, $"scene={record?.SceneName}");
                _restoreCoroutinesRunning.Remove(uid);
            }
        }

        private void BeginCaptureStateWhenReady(string ownerUid, EnemySpawnRecord record, Character character, float initialDelay)
        {
            try
            {
                if (record == null || character == null || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                    return;

                if (_captureCoroutinesRunning.Contains(record.SpawnedCharacterUID))
                    return;

                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                    return;

                _captureCoroutinesRunning.Add(record.SpawnedCharacterUID);
                runner.StartCoroutine(CaptureStateWhenReady(ownerUid, record, character, initialDelay));
            }
            catch (Exception ex)
            {
                _captureCoroutinesRunning.Remove(record?.SpawnedCharacterUID ?? string.Empty);
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BeginCaptureStateWhenReady failed uid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private IEnumerator CaptureStateWhenReady(string ownerUid, EnemySpawnRecord record, Character character, float initialDelay)
        {
            string uid = record?.SpawnedCharacterUID;
            try
            {
                if (record == null || character == null)
                    yield break;

                if (initialDelay > 0f)
                    yield return new WaitForSeconds(initialDelay);

                bool ready = false;
                for (int i = 0; i < 120; i++)
                {
                    try
                    {
                        if (character == null || IsCharacterDead(character))
                            yield break;

                        ready = character.Initialized && character.Inventory != null && character.Stats != null;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureStateWhenReady readiness failed uid='{uid}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        yield break;
                    }

                    if (ready)
                        break;

                    yield return new WaitForSeconds(0.25f);
                }

                yield return new WaitForSeconds(0.5f);

                try
                {
                    if (character == null || IsCharacterDead(character))
                        yield break;

                    EnemySpawnStateService.Capture(record, character);
                    MarkSceneDirty(record.SceneName);
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureStateWhenReady captured uid='{uid}' scene='{record.SceneName}' ready={ready}");
#endif
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureStateWhenReady failed uid='{uid}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(uid))
                    _captureCoroutinesRunning.Remove(uid);
            }
        }

        public void BindDeathHandler(Character character)
        {
            try
            {
                if (character == null || string.IsNullOrEmpty(character.UID))
                    return;

                string uid = character.UID;
                if (_deathHandlers.TryGetValue(uid, out UnityEngine.Events.UnityAction existing))
                {
                    character.OnDeath = (UnityEngine.Events.UnityAction)Delegate.Remove(character.OnDeath, existing);
                    _deathHandlers.Remove(uid);
                }

                UnityEngine.Events.UnityAction handler = () => MarkDead(uid);
                _deathHandlers[uid] = handler;
                character.OnDeath = (UnityEngine.Events.UnityAction)Delegate.Combine(character.OnDeath, handler);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BindDeathHandler failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void CaptureLiveCharacterStates()
        {
            if (_recordsByUid.Count == 0)
                return;

            foreach (EnemySpawnRecord record in _recordsByUid.Values.ToList())
            {
                try
                {
                    if (record == null || record.IsDead || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                        continue;

                    Character character = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                    if (character == null)
                        continue;

                    if (IsCharacterDead(character))
                    {
                        _recordsByUid.Remove(record.SpawnedCharacterUID);
                        _deathHandlers.Remove(record.SpawnedCharacterUID);
                        _captureCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                        _restoreCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                        _restorePending.Remove(record.SpawnedCharacterUID);
                        MarkSceneDirty(record.SceneName);
                        continue;
                    }

                    // Avoid deep capture when character is not initialized; deferred coroutine/save will handle it.
                    if (!character.Initialized || character.Inventory == null || character.Stats == null)
                        continue;

                    EnemySpawnStateService.Capture(record, character);
                    MarkSceneDirty(record.SceneName);
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureLiveCharacterStates failed uid='{record?.SpawnedCharacterUID}': {ex.Message}");
#else
                    _ = ex;
#endif
                }
            }
        }

        private void PruneInvalidRecords()
        {
            if (_recordsByUid.Count == 0)
                return;

            List<EnemySpawnRecord> toRemove = new List<EnemySpawnRecord>();
            foreach (KeyValuePair<string, EnemySpawnRecord> pair in _recordsByUid)
            {
                EnemySpawnRecord record = pair.Value;
                if (record == null || string.IsNullOrEmpty(record.SpawnedCharacterUID) || record.IsDead)
                {
                    toRemove.Add(record);
                    continue;
                }

                try
                {
                    Character existing = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                    if (existing != null && IsCharacterDead(existing))
                        toRemove.Add(record);
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@PruneInvalidRecords failed uid='{record.SpawnedCharacterUID}': {ex.Message}");
#else
                    _ = ex;
#endif
                }
            }

            foreach (EnemySpawnRecord record in toRemove)
            {
                if (record == null)
                    continue;

                if (!string.IsNullOrEmpty(record.SpawnedCharacterUID))
                {
                    _recordsByUid.Remove(record.SpawnedCharacterUID);
                    _deathHandlers.Remove(record.SpawnedCharacterUID);
                    _captureCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                    _restoreCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                    _restorePending.Remove(record.SpawnedCharacterUID);
                    _combatFinalizeNeeded.Remove(record.SpawnedCharacterUID);
                    EnemySpawnRestoreReadiness.ClearRestoreGrace(record.SpawnedCharacterUID);
                }
                MarkSceneDirty(record.SceneName);
            }
        }

        private void SaveSceneForCharacter(string characterUid, string sceneName)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUid) || string.IsNullOrEmpty(sceneName))
                    return;

                EnsureLegacyMigration(characterUid);
                if (!_loadedSceneNames.Contains(sceneName))
                    return;

                List<EnemySpawnRecord> sceneRecords = _recordsByUid.Values
                    .Where(r => r != null && !r.IsDead && string.Equals(r.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                    .Select(CloneRecord)
                    .Where(r => r != null && !string.IsNullOrEmpty(r.SpawnedCharacterUID))
                    .ToList();

                EnemySpawnSaveData data = new EnemySpawnSaveData { Records = sceneRecords };
                bool saved = DataSerializer.Instance.SaveCharacterEnemySpawnsForScene(characterUid, sceneName, data);
                if (saved)
                    _dirtySceneNames.Remove(sceneName);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@SaveSceneForCharacter uid='{characterUid}' scene='{sceneName}' records={sceneRecords.Count} saved={saved}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@SaveSceneForCharacter failed uid='{characterUid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void ReleaseSceneFromMemory(string sceneName)
        {
            try
            {
                if (string.IsNullOrEmpty(sceneName))
                    return;

                string activeScene = SceneManagerHelper.ActiveSceneName;
                if (string.Equals(activeScene, sceneName, StringComparison.OrdinalIgnoreCase))
                    return;

                List<string> toRemove = _recordsByUid.Values
                    .Where(r => r != null && string.Equals(r.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                    .Select(r => r.SpawnedCharacterUID)
                    .Where(uid => !string.IsNullOrEmpty(uid))
                    .ToList();

                foreach (string uid in toRemove)
                {
                    _recordsByUid.Remove(uid);
                    _deathHandlers.Remove(uid);
                    _captureCoroutinesRunning.Remove(uid);
                    _restoreCoroutinesRunning.Remove(uid);
                    _restorePending.Remove(uid);
                    _combatFinalizeNeeded.Remove(uid);
                }

                _loadedSceneNames.Remove(sceneName);
                _dirtySceneNames.Remove(sceneName);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ReleaseSceneFromMemory scene='{sceneName}' removed={toRemove.Count}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ReleaseSceneFromMemory failed scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private List<string> GetLoadedOrTrackedSceneNames()
        {
            HashSet<string> scenes = new HashSet<string>(_loadedSceneNames, StringComparer.OrdinalIgnoreCase);
            foreach (EnemySpawnRecord record in _recordsByUid.Values)
            {
                if (record != null && !string.IsNullOrEmpty(record.SceneName))
                    scenes.Add(record.SceneName);
            }

            foreach (string dirty in _dirtySceneNames)
            {
                if (!string.IsNullOrEmpty(dirty))
                    scenes.Add(dirty);
            }

            return scenes.ToList();
        }

        private int CountRecordsForScene(string sceneName)
        {
            return _recordsByUid.Values.Count(r => r != null && string.Equals(r?.SceneName, sceneName, StringComparison.OrdinalIgnoreCase));
        }

        private void MarkSceneDirty(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            _dirtySceneNames.Add(sceneName);
            _loadedSceneNames.Add(sceneName);
        }

        public int GetAliveManagedSpawnCountForScene(string sceneName)
        {
            try
            {
                if (string.IsNullOrEmpty(sceneName))
                    return 0;

                int count = 0;
                foreach (EnemySpawnRecord record in _recordsByUid.Values)
                {
                    if (record == null || record.IsDead)
                        continue;

                    if (!string.Equals(record.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (string.IsNullOrEmpty(record.SpawnedCharacterUID))
                        continue;

                    Character existing = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                    if (existing == null || IsCharacterDead(existing))
                        continue;

                    count++;
                }

                return count;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@GetAliveManagedSpawnCountForScene failed scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return 0;
            }
        }

        public int GetMaxEnemiesPerScene()
        {
            try
            {
                int configured = EnemiesConfigs.MaxEnemiesPerScene?.Value ?? 100;
                return Mathf.Clamp(configured, 1, 1000);
            }
            catch
            {
                return 100;
            }
        }

        private static float GetRestoreSettleSeconds()
        {
            try
            {
                float configured = EnemiesConfigs.RestoreSettleSeconds?.Value ?? 3f;
                return Mathf.Clamp(configured, 0f, 10f);
            }
            catch
            {
                return 3f;
            }
        }

        private static bool IsRestoreAnimationFixEnabled()
        {
            try
            {
                return EnemiesConfigs.RestoreAnimationFixEnabled?.Value ?? true;
            }
            catch
            {
                return true;
            }
        }

        private static bool TrySuspendCharacterAI(Character character, string uid, string sceneName, out bool previousEnabled)
        {
            previousEnabled = false;
            try
            {
                CharacterAI ai = character?.GetComponentInChildren<CharacterAI>();
                if (ai == null)
                {
                    RestoreDiagnostics.Breadcrumb("restore-ai-suspend-skip", uid, $"scene={sceneName} reason=no-ai");
                    return false;
                }

                previousEnabled = ai.enabled;
                if (ai.enabled)
                {
                    ai.enabled = false;
                    RestoreDiagnostics.Breadcrumb("restore-ai-suspend", uid, $"scene={sceneName} prev={previousEnabled}");
                }
                else
                {
                    RestoreDiagnostics.Breadcrumb("restore-ai-suspend-skip", uid, $"scene={sceneName} reason=already-disabled");
                }

                return true;
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-ai-suspend-error", uid, $"scene={sceneName} err={ex.GetType().Name}");
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@TrySuspendCharacterAI failed uid='{uid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static void RestoreCharacterAI(Character character, string uid, string sceneName, bool hadAi, bool previousEnabled)
        {
            if (!hadAi)
                return;

            try
            {
                CharacterAI ai = character?.GetComponentInChildren<CharacterAI>();
                if (ai == null)
                {
                    RestoreDiagnostics.Breadcrumb("restore-ai-restore-skip", uid, $"scene={sceneName} reason=no-ai");
                    return;
                }

                if (ai.enabled != previousEnabled)
                {
                    ai.enabled = previousEnabled;
                    RestoreDiagnostics.Breadcrumb("restore-ai-restore", uid, $"scene={sceneName} enabled={previousEnabled}");
                }
                else
                {
                    RestoreDiagnostics.Breadcrumb("restore-ai-restore-skip", uid, $"scene={sceneName} reason=unchanged enabled={previousEnabled}");
                }
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-ai-restore-error", uid, $"scene={sceneName} err={ex.GetType().Name}");
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RestoreCharacterAI failed uid='{uid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public bool IsRestoreInProgress(string spawnedCharacterUid)
        {
            return !string.IsNullOrEmpty(spawnedCharacterUid)
                && (_restoreCoroutinesRunning.Contains(spawnedCharacterUid) || _restorePending.Contains(spawnedCharacterUid));
        }

        public void MarkCombatFinalizeNeeded(string spawnedCharacterUid)
        {
            if (string.IsNullOrEmpty(spawnedCharacterUid))
                return;

            _combatFinalizeNeeded.Add(spawnedCharacterUid);
            RestoreDiagnostics.Breadcrumb("combat-ai-finalize-marked", spawnedCharacterUid, "source=external");
        }

        public bool ConsumeCombatFinalizeNeeded(string spawnedCharacterUid)
        {
            if (string.IsNullOrEmpty(spawnedCharacterUid))
                return false;

            return _combatFinalizeNeeded.Remove(spawnedCharacterUid);
        }

        public int GetRemainingSpawnSlotsForScene(string sceneName, int reserved = 0)
        {
            int max = GetMaxEnemiesPerScene();
            int alive = GetAliveManagedSpawnCountForScene(sceneName);
            int remaining = max - alive - Mathf.Max(0, reserved);
            return Mathf.Max(0, remaining);
        }

        public bool CanSpawnNewManagedEnemy(string sceneName, int incoming = 1)
        {
            if (incoming <= 0)
                return true;

            int remaining = GetRemainingSpawnSlotsForScene(sceneName);
            bool canSpawn = remaining >= incoming;
#if DEBUG
            if (!canSpawn)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CanSpawnNewManagedEnemy blocked scene='{sceneName}' incoming={incoming} remaining={remaining} max={GetMaxEnemiesPerScene()}");
            }
#endif
            return canSpawn;
        }

        private static bool TryResolveWave(string waveTypeName, out EnemiesWave wave)
        {
            wave = null;
            if (string.IsNullOrEmpty(waveTypeName))
                return false;

            try
            {
                if (!Enum.TryParse(waveTypeName, true, out EnemiesWaveTypes waveType))
                    return false;

                return EnemiesWaveTypesHelper.EnemiesWaves.TryGetValue(waveType, out wave) && wave != null;
            }
            catch
            {
                wave = null;
                return false;
            }
        }

        private static bool IsCharacterDead(Character character)
        {
            try
            {
                return character == null || character.IsDead || !character.Alive;
            }
            catch
            {
                return true;
            }
        }

        private static bool NeedsStateRestore(Character character)
        {
            try
            {
                return character != null && !IsCharacterDead(character) && character.Initialized;
            }
            catch
            {
                return false;
            }
        }

        private static EnemySpawnRecord CloneRecord(EnemySpawnRecord source)
        {
            if (source == null)
                return null;

            return new EnemySpawnRecord
            {
                SpawnedCharacterUID = source.SpawnedCharacterUID,
                SceneName = source.SceneName,
                WaveType = source.WaveType,
                SpawnName = source.SpawnName,
                PosX = source.PosX,
                PosY = source.PosY,
                PosZ = source.PosZ,
                RotX = source.RotX,
                RotY = source.RotY,
                RotZ = source.RotZ,
                RotW = source.RotW,
                EquipmentPrice = source.EquipmentPrice,
                ScaleByPartyWealth = source.ScaleByPartyWealth,
                IsDead = source.IsDead,
                CurrentHealth = source.CurrentHealth,
                MaxHealth = source.MaxHealth,
                BurntHealth = source.BurntHealth,
                EquippedItems = source.EquippedItems?.Select(CloneEquipment).Where(e => e != null).ToList() ?? new List<EnemySpawnEquipmentEntry>(),
                LearnedSkillItemIds = source.LearnedSkillItemIds?.ToList() ?? new List<int>(),
                AIType = source.AIType,
                ScaleX = source.ScaleX == 0f && source.ScaleY == 0f && source.ScaleZ == 0f ? 1f : source.ScaleX,
                ScaleY = source.ScaleX == 0f && source.ScaleY == 0f && source.ScaleZ == 0f ? 1f : source.ScaleY,
                ScaleZ = source.ScaleX == 0f && source.ScaleY == 0f && source.ScaleZ == 0f ? 1f : source.ScaleZ
            };
        }

        private static EnemySpawnEquipmentEntry CloneEquipment(EnemySpawnEquipmentEntry source)
        {
            if (source == null)
                return null;

            return new EnemySpawnEquipmentEntry
            {
                SlotId = source.SlotId,
                ItemId = source.ItemId
            };
        }

        private bool TryResolveOwnerUid(out string characterUid)
        {
            try
            {
                if (PathsManager.TryGetLocalCharacterUID(out characterUid))
                    return true;
            }
            catch
            {
                // ignore and fall back
            }

            characterUid = _loadedCharacterUid;
            return !string.IsNullOrEmpty(characterUid);
        }
    }
}
