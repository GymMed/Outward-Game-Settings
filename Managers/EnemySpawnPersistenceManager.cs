using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.Defense.Application;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Waves;
using OutwardGameSettings.Utility.Enemies.Fixers;
using OutwardGameSettings.Utility.Logging;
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
        // Scene name is NOT stored on the record; it is held here and passed to save/restore.
        // On disk it is the name of the scene directory/file. Kept as a single source.
        private readonly Dictionary<string, string> _sceneByUid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UnityEngine.Events.UnityAction> _deathHandlers = new Dictionary<string, UnityEngine.Events.UnityAction>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loadedSceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _dirtySceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _captureCoroutinesRunning = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private string _loadedCharacterUid;
        private Coroutine _respawnCoroutine;
        private bool _sceneHooksInitialized;
        private string _lastRespawnSceneName;
        private string _lastRespawnCharacterUid;

        public void Init()
        {
            if (_sceneHooksInitialized)
                return;

            SceneManager.sceneUnloaded += OnUnitySceneUnloaded;
            _sceneHooksInitialized = true;
        }

        /// <summary>
        /// Discards in-memory spawn state for a character so the next load reads from disk.
        /// Used when a save is loaded from disk; region transitions keep memory state.
        /// </summary>
        public void InvalidateDiskCache(string characterUid)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUid))
                    return;

                if (!string.IsNullOrEmpty(_loadedCharacterUid)
                    && !string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                ClearRuntimeState();
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@InvalidateDiskCache uid='{characterUid}'");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@InvalidateDiskCache failed uid='{characterUid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void ClearRuntimeState()
        {
            if (_respawnCoroutine != null)
            {
                try
                {
                    MonoBehaviour runner = EnemyWaveManager.Instance;
                    if (runner != null)
                        runner.StopCoroutine(_respawnCoroutine);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ClearRuntimeState stop respawn failed: {ex.Message}");
                }
            }

            _respawnCoroutine = null;
            _lastRespawnSceneName = null;
            _lastRespawnCharacterUid = null;
            _loadedCharacterUid = null;
            _recordsByUid.Clear();
            _sceneByUid.Clear();
            _deathHandlers.Clear();
            _loadedSceneNames.Clear();
            _dirtySceneNames.Clear();
            _captureCoroutinesRunning.Clear();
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

                // Store what was actually assigned at spawn. The public SL_Character fields are the
                // same values SideLoader writes as "SL_Stat" stacks, so this excludes equipment and
                // learned-skill stacks and cannot be double-counted on restore.
                record.DefensiveStats = TemplateDefensiveStatsReader.Read(enemy.Template)
                    ?? enemy.DefensiveStats?.Clone()
                    ?? new EnemyDefensiveStats();
                record.Visuals = EnemySpawnVisualState.From(enemy.Template?.CharacterVisualsData ?? enemy.VisualData)
                    ?? record.Visuals;

                record.SpawnedCharacterUID = characterUid;
                _sceneByUid[characterUid] = sceneName;
                record.WaveType = wave.WaveId;
                record.AIType = enemy.AIType.ToString();
                record.SpawnName = enemy.Name ?? wave.EnemyNamePrefix ?? character.Name;

                if (enemy is global::OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime.SlCharacterEnemyTemplate customEnemy)
                {
                    record.CustomWaveId = customEnemy.SourceWaveDefinition?.Id;
                    record.CustomDefId = customEnemy.SourceCharacterDefinition?.Id;
                    record.SourceTemplateUid = customEnemy.SourceTemplateUid;
                }
                record.PosX = position.x;
                record.PosY = position.y;
                record.PosZ = position.z;

                Quaternion rot = Quaternion.identity;
                try { rot = character.transform.rotation; } catch (Exception ex) { LogService.LogException(ex, "rotation probe"); }
                record.RotX = rot.x;
                record.RotY = rot.y;
                record.RotZ = rot.z;
                record.RotW = rot.w;

                try
                {
                    Vector3 scale = character.transform.localScale;
                    if (scale.x > 0.001f) record.ScaleX = scale.x;
                    if (scale.y > 0.001f) record.ScaleY = scale.y;
                    if (scale.z > 0.001f) record.ScaleZ = scale.z;
                }
                catch (Exception ex) { LogService.LogException(ex, "scale probe"); }

                record.EquipmentPrice = Mathf.Max(0, equipmentPrice);
                record.ScaleByPartyWealth = scaleByPartyWealth;
                record.IsDead = IsCharacterDead(character);
                EnemySpawnRecordNormalizer.Normalize(record);

                BindDeathHandler(character);
                MarkSceneDirty(sceneName);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RegisterSpawn uid='{characterUid}' owner='{ownerUid}' scene='{sceneName}' wave='{record.WaveType}' ai='{record.AIType}' pos={position} dead={record.IsDead}");
#endif

                // Defer heavy capture/save to coroutine to avoid spawn-burst stalls/crashes during war/wave spawns.
                BeginCaptureStateWhenReady(record, character, initialDelay: 1.5f);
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

                if (!_recordsByUid.TryGetValue(spawnedCharacterUid, out EnemySpawnRecord record))
                    return;

                string sceneName = SceneOf(spawnedCharacterUid);
                record.IsDead = true;
                if (record.DeadRecordedAtUnix <= 0)
                    record.DeadRecordedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                Character character = null;
                try { character = CharacterManager.Instance?.GetCharacter(spawnedCharacterUid); } catch { character = null; }

                if (character != null)
                {
                    try { EnemySpawnStateService.CapturePouch(record, character); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@MarkDead.CapturePouch"); }
                    try { EnemySpawnStateService.CaptureTransform(record, character); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@MarkDead.CaptureTransform"); }
                }

                bool persistDead = IsDeadPersistenceEnabled();
                if (!persistDead || !ShouldKeepDeadRecord(record))
                {
                    _recordsByUid.Remove(spawnedCharacterUid);
                    _sceneByUid.Remove(spawnedCharacterUid);
                }
                else
                {
                    MarkSceneDirty(sceneName);
                    EvictOldestDeadRecordsIfNeeded(protectedUid: spawnedCharacterUid);
                    if (character != null)
                        BeginDeadPouchCapture(record, character);
                }

                MarkSceneDirty(sceneName);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MarkDead uid='{spawnedCharacterUid}' owner='{ownerUid}' scene='{sceneName}' persistDead={persistDead} kept={_recordsByUid.ContainsKey(spawnedCharacterUid)} pouch={record.PouchItems?.Count ?? 0}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MarkDead failed uid='{spawnedCharacterUid}': {ex.Message}");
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
                    return;
                }

                if (!string.IsNullOrEmpty(_loadedCharacterUid)
                    && !string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase))
                {
                    _recordsByUid.Clear();
                    _sceneByUid.Clear();
                    _deathHandlers.Clear();
                    _loadedSceneNames.Clear();
                    _dirtySceneNames.Clear();
                    _captureCoroutinesRunning.Clear();
                    _lastRespawnSceneName = null;
                    _lastRespawnCharacterUid = null;
                }

                _loadedCharacterUid = characterUid;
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
                EnemySpawnSaveData data = DataSerializer.Instance.LoadCharacterEnemySpawnsForScene(characterUid, sceneName);
                bool normalized = MergeSceneRecordsFromDisk(sceneName, data);
                _loadedSceneNames.Add(sceneName);
                if (normalized)
                    MarkSceneDirty(sceneName);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EnsureSceneLoaded uid='{characterUid}' scene='{sceneName}' recordsInMemory={CountRecordsForScene(sceneName)} normalized={normalized}");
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

        private bool MergeSceneRecordsFromDisk(string sceneName, EnemySpawnSaveData data)
        {
            if (string.IsNullOrEmpty(sceneName) || data?.Records == null)
                return false;

            bool normalized = false;

            List<string> toRemove = _recordsByUid.Values
                .Where(r => r != null && string.Equals(SceneOf(r.SpawnedCharacterUID), sceneName, StringComparison.OrdinalIgnoreCase))
                .Select(r => r.SpawnedCharacterUID)
                .Where(uid => !string.IsNullOrEmpty(uid))
                .ToList();
            foreach (string uid in toRemove)
            {
                _recordsByUid.Remove(uid); _sceneByUid.Remove(uid);
                _deathHandlers.Remove(uid);
                _captureCoroutinesRunning.Remove(uid);
            }

            foreach (EnemySpawnRecord diskRecord in data.Records)
            {
                try
                {
                    if (diskRecord == null || string.IsNullOrEmpty(diskRecord.SpawnedCharacterUID))
                        continue;

                    if (diskRecord.IsDead && !IsDeadPersistenceEnabled())
                        continue;

                    EnemySpawnRecord clone = CloneRecord(diskRecord);
                    normalized |= EnemySpawnRecordNormalizer.Normalize(clone);
                    _recordsByUid[clone.SpawnedCharacterUID] = clone;
                    _sceneByUid[clone.SpawnedCharacterUID] = sceneName;
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@MergeSceneRecordsFromDisk failed record scene='{sceneName}': {ex.Message}");
#else
                    LogService.LogException(ex, "guarded");
#endif
                }
            }

            return normalized;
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

                // Capture what is still alive into memory so the next explicit save writes current
                // state. Scene unload is not a save point: the file is only written by SaveForCharacter.
                CaptureLiveCharacterStates();
                PruneInvalidRecords();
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
                    .Where(r => r != null && string.Equals(SceneOf(r.SpawnedCharacterUID), sceneName, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.SpawnedCharacterUID, StringComparer.OrdinalIgnoreCase)
                    .ToList();

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine scene='{sceneName}' records={sceneRecords.Count} totalLoaded={_recordsByUid.Count}");
#endif

                foreach (EnemySpawnRecord record in sceneRecords)
                {
                    bool shouldYield = false;
                    try
                    {
                        if (record == null || string.IsNullOrEmpty(record.SpawnedCharacterUID) || string.IsNullOrEmpty(record.WaveType))
                        {
                            if (record != null && !string.IsNullOrEmpty(record.SpawnedCharacterUID))
                                _recordsByUid.Remove(record.SpawnedCharacterUID); _sceneByUid.Remove(record.SpawnedCharacterUID);
                            goto NextRecord;
                        }

                        Character existing = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                        if (existing != null)
                        {
                            if (IsCharacterDead(existing))
                            {
                                record.IsDead = true;
                                try { EnemySpawnStateService.CapturePouch(record, existing); } catch { }
                                MarkSceneDirty(sceneName);
                            }
                            else if (!record.IsDead)
                            {
                                BindDeathHandler(existing);
#if DEBUG
                                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine existing alive uid='{record.SpawnedCharacterUID}' scene='{sceneName}' - skipping respawn");
#endif
                            }
                            goto NextRecord;
                        }

                        if (record.IsDead && !ShouldKeepDeadRecord(record))
                        {
                            _recordsByUid.Remove(record.SpawnedCharacterUID); _sceneByUid.Remove(record.SpawnedCharacterUID);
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

                        if (record.IsDead)
                        {
                            EnemyWaveManager.Instance.StartCoroutine(ApplyDeadStateWhenReady(record, enemy.Character));
                        }
                        else
                        {
                            BindDeathHandler(enemy.Character);
                            EnemyWaveManager.Instance.StartCoroutine(ApplyStateWhenReady(record, enemy.Character));
                        }
                        shouldYield = true;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@RespawnCurrentSceneRoutine record failed uid='{record?.SpawnedCharacterUID}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    }

                NextRecord:
                    if (shouldYield)
                        yield return new WaitForSeconds(0.2f);
                    else
                        yield return null;
                }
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
            yield return new WaitForSeconds(0.5f);

            for (int i = 0; i < 120; i++)
            {
                bool localReady = false;
                bool loadingDone = true;
                try
                {
                    Character local = CharacterManager.Instance?.GetFirstLocalCharacter();
                    localReady = local != null && local.Initialized;
                    if (NetworkLevelLoader.Instance != null)
                        loadingDone = NetworkLevelLoader.Instance.IsOverallLoadingDone;
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "readiness probe failed");
                }

                if (localReady && loadingDone)
                    break;

                yield return new WaitForSeconds(0.25f);
            }

            // Extra settle time for SideLoader/SEP spawn/fixup.
            yield return new WaitForSeconds(1.0f);
        }

        private IEnumerator ApplyStateWhenReady(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                yield break;

            string uid = record.SpawnedCharacterUID;
#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady begin uid='{uid}' scene='{SceneOf(uid)}'");
#endif

            bool ready = false;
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

                yield return new WaitForSeconds(0.25f);
            }

            if (!ready)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady timeout uid='{uid}' scene='{SceneOf(uid)}' - attempting best effort restore");
#endif
            }

            // Let SideLoader/SEP settle after init before we touch transform/equipment.
            yield return new WaitForSeconds(0.5f);

            if (character == null || IsCharacterDead(character))
                yield break;

            // Attach fixer early (OCD-like order): fixers present before equipment restore.
            try { EnemyAnimationFixHelper.Schedule(character, $"restore-early:{uid}"); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyStateWhenReady.ScheduleEarly"); }

            // Let SideLoader/template spawn settle before touching equipment (OCD lifecycle uses delayed apply).
            yield return new WaitForSeconds(0.5f);
            if (character == null || IsCharacterDead(character))
                yield break;

            IEnumerator applyRoutine = null;
            try
            {
                applyRoutine = EnemySpawnStateService.ApplyCoroutine(record, character);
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

            yield return new WaitForSeconds(0.5f);

            try
            {
                if (character != null && !IsCharacterDead(character))
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@SepFixerAudit uid='{uid}' name='{character.name}' sepInstalled={EnemyModCompatibility.IsSepInstalled} fixers='{EnemyModCompatibility.DescribeSepCharacterFixers(character)}'");
#endif
                    EnemyEquipmentVisualRefresher.Refresh(character);
                    try { EnemySpawnStateService.ReapplyWeaponDropPolicy(record, character); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyStateWhenReady.ReapplyWeaponDropPolicy"); }
                    EnemySpawnStateService.Capture(record, character);
                    MarkSceneDirty(SceneOf(uid));
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyStateWhenReady end uid='{uid}' scene='{SceneOf(uid)}'");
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

        private IEnumerator ApplyDeadStateWhenReady(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                yield break;

            string uid = record.SpawnedCharacterUID;
#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyDeadStateWhenReady begin uid='{uid}' scene='{SceneOf(uid)}'");
#endif

            bool ready = false;
            for (int i = 0; i < 120; i++)
            {
                try
                {
                    if (character == null)
                        yield break;

                    ready = character.Initialized && character.Inventory != null;
                    if (ready && NetworkLevelLoader.Instance != null)
                        ready = NetworkLevelLoader.Instance.IsOverallLoadingDone;
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyDeadStateWhenReady readiness probe failed");
                    yield break;
                }

                if (ready)
                    break;

                yield return new WaitForSeconds(0.25f);
            }

            if (character == null)
                yield break;

            yield return new WaitForSeconds(0.5f);

            IEnumerator restoreRoutine = null;
            try
            {
                restoreRoutine = EnemySpawnStateService.RestoreDeadLootableCoroutine(record, character);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyDeadStateWhenReady restore init failed");
                yield break;
            }

            while (restoreRoutine != null)
            {
                bool moved;
                object current;
                try
                {
                    moved = restoreRoutine.MoveNext();
                    current = moved ? restoreRoutine.Current : null;
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyDeadStateWhenReady restore step failed");
                    yield break;
                }

                if (!moved)
                    break;

                yield return current;
            }

            try
            {
                record.IsDead = true;
                EnemySpawnStateService.CapturePouch(record, character);
                MarkSceneDirty(SceneOf(uid));
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@ApplyDeadStateWhenReady end uid='{uid}' scene='{SceneOf(uid)}' pouch={record.PouchItems?.Count ?? 0}");
#endif
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnPersistenceManager@ApplyDeadStateWhenReady post-capture failed");
            }
        }

        private void BeginCaptureStateWhenReady(EnemySpawnRecord record, Character character, float initialDelay)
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
                runner.StartCoroutine(CaptureStateWhenReady(record, character, initialDelay));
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

        private IEnumerator CaptureStateWhenReady(EnemySpawnRecord record, Character character, float initialDelay)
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
                    MarkSceneDirty(SceneOf(uid));

#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureStateWhenReady captured uid='{uid}' scene='{SceneOf(uid)}' ready={ready}");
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

        private void BeginDeadPouchCapture(EnemySpawnRecord record, Character character)
        {
            try
            {
                if (record == null || character == null || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                    return;

                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                    return;

                runner.StartCoroutine(CaptureDeadPouchWhenReady(record, character));
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@BeginDeadPouchCapture failed uid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private IEnumerator CaptureDeadPouchWhenReady(EnemySpawnRecord record, Character character)
        {
            string uid = record?.SpawnedCharacterUID;
            if (record == null || character == null)
                yield break;

            yield return new WaitForSeconds(1.0f);

            if (character == null || !record.IsDead)
                yield break;

            try
            {
                if (!IsDeadPersistenceEnabled() || !ShouldKeepDeadRecord(record))
                    yield break;

                List<EnemySpawnPouchItem> previous = record.PouchItems?.Select(ClonePouchItem).Where(i => i != null).ToList() ?? new List<EnemySpawnPouchItem>();
                EnemySpawnStateService.CapturePouch(record, character);

                bool hasNewItems = record.PouchItems != null && record.PouchItems.Count > 0;
                bool hadItems = previous.Count > 0;
                if (!hasNewItems && hadItems)
                {
                    // Avoid overwriting a previously captured pouch with an empty read during death settle/loot timing.
                    record.PouchItems = previous;
                }

                MarkSceneDirty(SceneOf(uid));
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureDeadPouchWhenReady uid='{uid}' pouch={record.PouchItems?.Count ?? 0} hadItems={hadItems} hasNewItems={hasNewItems}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureDeadPouchWhenReady failed uid='{uid}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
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
                    if (record == null || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                        continue;

                    Character character = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                    if (character == null)
                        continue;

                    if (IsCharacterDead(character))
                    {
                        record.IsDead = true;
                        if (record.DeadRecordedAtUnix <= 0)
                            record.DeadRecordedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                        try { EnemySpawnStateService.CapturePouch(record, character); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@CaptureLiveCharacterStates.CapturePouch"); }
                        try { EnemySpawnStateService.CaptureTransform(record, character); } catch (Exception ex) { LogService.LogException(ex, "EnemySpawnPersistenceManager@CaptureLiveCharacterStates.CaptureTransform"); }

                        if (!ShouldKeepDeadRecord(record))
                        {
                            string sceneName = SceneOf(record.SpawnedCharacterUID);
                            _recordsByUid.Remove(record.SpawnedCharacterUID); _sceneByUid.Remove(record.SpawnedCharacterUID);
                            _deathHandlers.Remove(record.SpawnedCharacterUID);
                            _captureCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                            MarkSceneDirty(sceneName);
                        }
                        else
                        {
                            MarkSceneDirty(SceneOf(record.SpawnedCharacterUID));
                        }
                        continue;
                    }

                    // Avoid deep capture when character is not initialized; deferred coroutine/save will handle it.
                    if (!character.Initialized || character.Inventory == null || character.Stats == null)
                        continue;

                    EnemySpawnStateService.Capture(record, character);
                    MarkSceneDirty(SceneOf(record.SpawnedCharacterUID));
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@CaptureLiveCharacterStates failed uid='{record?.SpawnedCharacterUID}': {ex.Message}");
#else
                    LogService.LogException(ex, "guarded");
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
                if (record == null || string.IsNullOrEmpty(record.SpawnedCharacterUID))
                {
                    toRemove.Add(record);
                    continue;
                }

                if (record.IsDead)
                {
                    if (!ShouldKeepDeadRecord(record))
                        toRemove.Add(record);
                    continue;
                }

                try
                {
                    Character existing = CharacterManager.Instance?.GetCharacter(record.SpawnedCharacterUID);
                    if (existing != null && IsCharacterDead(existing))
                    {
                        record.IsDead = true;
                        if (record.DeadRecordedAtUnix <= 0)
                            record.DeadRecordedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        try { EnemySpawnStateService.CapturePouch(record, existing); } catch { }
                        if (!ShouldKeepDeadRecord(record))
                            toRemove.Add(record);
                    }
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@PruneInvalidRecords failed uid='{record.SpawnedCharacterUID}': {ex.Message}");
#else
                    LogService.LogException(ex, "guarded");
#endif
                }
            }

            foreach (EnemySpawnRecord record in toRemove)
            {
                if (record == null)
                    continue;

                string sceneName = SceneOf(record.SpawnedCharacterUID);
                if (!string.IsNullOrEmpty(record.SpawnedCharacterUID))
                {
                    _recordsByUid.Remove(record.SpawnedCharacterUID); _sceneByUid.Remove(record.SpawnedCharacterUID);
                    _deathHandlers.Remove(record.SpawnedCharacterUID);
                    _captureCoroutinesRunning.Remove(record.SpawnedCharacterUID);
                }
                MarkSceneDirty(sceneName);
            }
        }

        private void SaveSceneForCharacter(string characterUid, string sceneName)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUid) || string.IsNullOrEmpty(sceneName))
                    return;

                if (!_loadedSceneNames.Contains(sceneName))
                    return;

                List<EnemySpawnRecord> sceneRecords = _recordsByUid.Values
                    .Where(r => r != null && string.Equals(SceneOf(r.SpawnedCharacterUID), sceneName, StringComparison.OrdinalIgnoreCase))
                    .Where(r => !r.IsDead || ShouldKeepDeadRecord(r))
                    .Select(CloneRecord)
                    .Where(r => r != null && !string.IsNullOrEmpty(r.SpawnedCharacterUID))
                    .Select(r =>
                    {
                        EnemySpawnRecordNormalizer.Normalize(r);
                        return r;
                    })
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

        private List<string> GetLoadedOrTrackedSceneNames()
        {
            HashSet<string> scenes = new HashSet<string>(_loadedSceneNames, StringComparer.OrdinalIgnoreCase);
            foreach (string scene in _sceneByUid.Values)
            {
                if (!string.IsNullOrEmpty(scene))
                    scenes.Add(scene);
            }

            foreach (string dirty in _dirtySceneNames)
            {
                if (!string.IsNullOrEmpty(dirty))
                    scenes.Add(dirty);
            }

            return scenes.ToList();
        }

        private string SceneOf(string spawnedCharacterUid)
        {
            if (string.IsNullOrEmpty(spawnedCharacterUid))
                return null;
            return _sceneByUid.TryGetValue(spawnedCharacterUid, out string sceneName) ? sceneName : null;
        }

        private int CountRecordsForScene(string sceneName)
        {
            return _recordsByUid.Keys.Count(uid => string.Equals(SceneOf(uid), sceneName, StringComparison.OrdinalIgnoreCase));
        }

        private void MarkSceneDirty(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            _dirtySceneNames.Add(sceneName);
            _loadedSceneNames.Add(sceneName);
        }

        private bool TryResolveWave(string waveTypeName, out EnemiesWave wave)
        {
            wave = null;
            if (string.IsNullOrEmpty(waveTypeName))
                return false;

            try
            {
                // Custom user-defined wave IDs (CustomWave.<Id>).
                if (OutwardGameSettings.Instance?.CustomWaveCatalog != null
                    && OutwardGameSettings.Instance.CustomWaveCatalog.TryGetWave(waveTypeName, out global::OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime.CustomSlCharacterWave customWave)
                    && customWave != null)
                {
                    wave = customWave;
                    return true;
                }

                if (!EnemiesWaveTypesHelper.TryNormalizeWaveTypeName(waveTypeName, out string normalizedWaveType))
                    return false;

                if (!Enum.TryParse(normalizedWaveType, true, out EnemiesWaveTypes waveType))
                    return false;

                return EnemiesWaveTypesHelper.EnemiesWaves.TryGetValue(waveType, out wave) && wave != null;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "TryResolveWave failed");
                wave = null;
                return false;
            }
        }

        private static bool IsDeadPersistenceEnabled()
        {
            try { return EnemySpawnsConfigs.PersistDeadEnemyState?.Value ?? false; }
            catch { return false; }
        }

        private static int GetMaxDeadEnemyRecords()
        {
            try { return Math.Max(0, EnemySpawnsConfigs.MaxDeadEnemyRecords?.Value ?? 50); }
            catch { return 50; }
        }

        private static bool ShouldKeepDeadRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return false;

            return record.IsDead && IsDeadPersistenceEnabled();
        }

        private void EvictOldestDeadRecordsIfNeeded(string protectedUid = null)
        {
            try
            {
                if (!IsDeadPersistenceEnabled())
                    return;

                int maxDead = GetMaxDeadEnemyRecords();
                if (maxDead <= 0)
                    return;

                List<EnemySpawnRecord> deadRecords = _recordsByUid.Values
                    .Where(r => r != null && r.IsDead && !string.IsNullOrEmpty(r.SpawnedCharacterUID))
                    .OrderBy(r => r.DeadRecordedAtUnix <= 0 ? 0L : r.DeadRecordedAtUnix)
                    .ThenBy(r => r.SpawnedCharacterUID, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int overflow = deadRecords.Count - maxDead;
                if (overflow <= 0)
                    return;

                for (int i = 0; i < deadRecords.Count && overflow > 0; i++)
                {
                    EnemySpawnRecord dead = deadRecords[i];
                    if (dead == null || string.IsNullOrEmpty(dead.SpawnedCharacterUID))
                        continue;

                    if (!string.IsNullOrEmpty(protectedUid)
                        && string.Equals(dead.SpawnedCharacterUID, protectedUid, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string uid = dead.SpawnedCharacterUID;
                    string sceneName = SceneOf(uid);
                    _recordsByUid.Remove(uid);
                    _sceneByUid.Remove(uid);
                    _deathHandlers.Remove(uid);
                    _captureCoroutinesRunning.Remove(uid);
                    MarkSceneDirty(sceneName);
                    overflow--;

#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EvictOldestDeadRecordsIfNeeded evicted uid='{uid}' scene='{sceneName}' deadAt={dead.DeadRecordedAtUnix}");
#endif
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnPersistenceManager@EvictOldestDeadRecordsIfNeeded failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static bool IsCharacterDead(Character character)
        {
            try
            {
                return character == null || character.IsDead || !character.Alive;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "IsCharacterDead probe failed");
                return true;
            }
        }

        private static bool NeedsStateRestore(Character character)
        {
            try
            {
                return character != null && !IsCharacterDead(character) && character.Initialized;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "NeedsStateRestore probe failed");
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
                DeadRecordedAtUnix = source.DeadRecordedAtUnix,
                CurrentHealth = source.CurrentHealth,
                MaxHealth = source.MaxHealth,
                EquippedItems = source.EquippedItems?.Select(CloneEquipment).Where(e => e != null).ToList() ?? new List<EnemySpawnEquipmentEntry>(),
                LearnedSkillItemIds = source.LearnedSkillItemIds?.ToList() ?? new List<int>(),
                PouchItems = source.PouchItems?.Select(ClonePouchItem).Where(i => i != null).ToList() ?? new List<EnemySpawnPouchItem>(),
                AIType = source.AIType,
                ScaleX = source.ScaleX,
                ScaleY = source.ScaleY,
                ScaleZ = source.ScaleZ,
                DefensiveStats = source.DefensiveStats?.Clone(),
                Visuals = source.Visuals?.Clone()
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

        private static EnemySpawnPouchItem ClonePouchItem(EnemySpawnPouchItem source)
        {
            if (source == null)
                return null;

            return new EnemySpawnPouchItem
            {
                ItemId = source.ItemId,
                Quantity = source.Quantity
            };
        }

        private bool TryResolveOwnerUid(out string characterUid)
        {
            try
            {
                if (PathsManager.TryGetLocalCharacterUID(out characterUid))
                    return true;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "TryResolveOwnerUid probe failed");
            }

            characterUid = _loadedCharacterUid;
            return !string.IsNullOrEmpty(characterUid);
        }
    }
}
