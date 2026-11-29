using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Timer.Controllers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace OutwardGameSettings.Managers
{
    public class DataSerializer
    {
        private static DataSerializer _instance;

        private DataSerializer()
        {
            PathsManager.Initialize();
            this.configPath = PathsManager.ConfigPath;
            this.savesPath = PathsManager.SavesPath;
        }

        public static DataSerializer Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new DataSerializer();

                return _instance;
            }
        }

        public string configPath = "";
        public string savesPath = "";

        public bool GetCharacterEventsSavePath(out string savePath)
        {
            return TryGetCharacterSavePath(PathsManager.EventsFileName, out savePath);
        }

        public bool GetCharacterSeasonsSavePath(out string savePath)
        {
            return TryGetCharacterSavePath(PathsManager.SeasonsFileName, out savePath);
        }

        public bool GetCharacterEnemySpawnsSavePath(out string savePath)
        {
            return TryGetCharacterSavePath(PathsManager.EnemySpawnsFileName, out savePath);
        }

        private bool TryGetCharacterSavePath(string fileName, out string savePath)
        {
            if (PathsManager.TryGetLocalCharacterFilePath(fileName, out savePath))
                return true;

            savePath = Path.Combine(PathsManager.SavesPath, "Error", fileName);
            return false;
        }

        public static void SaveToFile(string path, EventSaveData data)
        {
            XmlFileStore.Save(path, data);
        }

        public static EventSaveData LoadFromFile(string path)
        {
            return XmlFileStore.Load<EventSaveData>(path);
        }

        public void SaveEventsToXml(string filePath, EventSaveData events)
        {
            XmlFileStore.Save(filePath, events);
        }

        public void SaveEventsToXml(string filePath, int lastDay, int lastHour, List<InGameEventController> events)
        {
            XmlFileStore.Save(filePath, BuildEventsFile(lastDay, lastHour, events));
        }

        public bool SaveCurrentCharacterEvents()
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid) && SaveCharacterEvents(uid);
        }

        public bool SaveCharacterEvents(string characterUid)
        {
            if (string.IsNullOrEmpty(characterUid))
                return false;

            EventSaveData saveData = EnemyHourlyEventsHelper.CreateCurrentCharacterSaveData();
            if (saveData == null)
                return false;

            string savePath = PathsManager.GetCharacterFilePath(characterUid, PathsManager.EventsFileName);
            bool saved = XmlFileStore.Save(savePath, saveData);
#if DEBUG
            OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterEvents uid='{characterUid}' path='{savePath}' saved={saved}");
#endif
            return saved;
        }

        public EventSaveData LoadCurrentCharacterEvents()
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid)
                ? LoadCharacterEvents(uid)
                : new EventSaveData();
        }

        public EventSaveData LoadCharacterEvents(string characterUid)
        {
            if (string.IsNullOrEmpty(characterUid))
                return new EventSaveData();

            string loadPath = PathsManager.GetCharacterFilePath(characterUid, PathsManager.EventsFileName);
            return XmlFileStore.Load<EventSaveData>(loadPath) ?? new EventSaveData();
        }

        public EventSaveData Load(string path)
        {
            return XmlFileStore.Load<EventSaveData>(path);
        }

        public EventSaveData BuildEventsFile(int lastDay, int lastHour, List<InGameEventController> controllers)
        {
            var file = new EventSaveData
            {
                LastDay = lastDay,
                LastHour = lastHour,
                Accumulators = new List<float>()
            };

            foreach (var controller in controllers)
            {
                file.Accumulators.Add(controller.Accumulator);
            }

            return file;
        }

        public bool SaveCurrentCharacterSeasons(SeasonSaveData data)
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid) && SaveCharacterSeasons(uid, data);
        }

        public bool SaveCharacterSeasons(string characterUid, SeasonSaveData data)
        {
            if (data == null || string.IsNullOrEmpty(characterUid))
                return false;

            string savePath = PathsManager.GetCharacterFilePath(characterUid, PathsManager.SeasonsFileName);
            bool saved = XmlFileStore.Save(savePath, data);
#if DEBUG
            OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterSeasons uid='{characterUid}' areas={data.Areas?.Count ?? 0} path='{savePath}' saved={saved}");
#endif
            return saved;
        }

        public SeasonSaveData LoadCurrentCharacterSeasons()
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid)
                ? LoadCharacterSeasons(uid)
                : new SeasonSaveData();
        }

        public SeasonSaveData LoadCharacterSeasons(string characterUid)
        {
            if (string.IsNullOrEmpty(characterUid))
                return new SeasonSaveData();

            string loadPath = PathsManager.GetCharacterFilePath(characterUid, PathsManager.SeasonsFileName);
            SeasonSaveData data = XmlFileStore.Load<SeasonSaveData>(loadPath) ?? new SeasonSaveData();
#if DEBUG
            OutwardGameSettings.LogMessage($"DataSerializer@LoadCharacterSeasons uid='{characterUid}' areas={data.Areas?.Count ?? 0} path='{loadPath}' exists={File.Exists(loadPath)}");
#endif
            return data;
        }

        public bool SaveCurrentCharacterEnemySpawns(EnemySpawnSaveData data)
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid) && SaveCharacterEnemySpawns(uid, data);
        }

        public bool SaveCharacterEnemySpawns(string characterUid, EnemySpawnSaveData data)
        {
            // Legacy single-file API kept for compatibility/migration. New persistence uses per-scene files.
            if (data == null || string.IsNullOrEmpty(characterUid))
                return false;

            string savePath = PathsManager.GetLegacyCharacterEnemySpawnsFilePath(characterUid);
            bool saved = XmlFileStore.Save(savePath, data);
#if DEBUG
            OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterEnemySpawns legacy uid='{characterUid}' records={data.Records?.Count ?? 0} path='{savePath}' saved={saved}");
#endif
            return saved;
        }

        public EnemySpawnSaveData LoadCurrentCharacterEnemySpawns()
        {
            return PathsManager.TryGetLocalCharacterUID(out string uid)
                ? LoadCharacterEnemySpawns(uid)
                : new EnemySpawnSaveData();
        }

        public EnemySpawnSaveData LoadCharacterEnemySpawns(string characterUid)
        {
            // Legacy single-file API kept for compatibility/migration.
            if (string.IsNullOrEmpty(characterUid))
                return new EnemySpawnSaveData();

            string loadPath = PathsManager.GetLegacyCharacterEnemySpawnsFilePath(characterUid);
            EnemySpawnSaveData data = XmlFileStore.Load<EnemySpawnSaveData>(loadPath) ?? new EnemySpawnSaveData();
#if DEBUG
            OutwardGameSettings.LogMessage($"DataSerializer@LoadCharacterEnemySpawns legacy uid='{characterUid}' records={data.Records?.Count ?? 0} path='{loadPath}' exists={File.Exists(loadPath)}");
#endif
            return data;
        }

        public string GetCharacterEnemySpawnsDirectory(string characterUid)
        {
            return PathsManager.GetCharacterEnemySpawnsDirectory(characterUid);
        }

        public string GetCharacterEnemySpawnSceneFilePath(string characterUid, string sceneName)
        {
            return PathsManager.GetCharacterEnemySpawnsSceneFilePath(characterUid, sceneName);
        }

        public EnemySpawnSaveData LoadCharacterEnemySpawnsForScene(string characterUid, string sceneName)
        {
            if (string.IsNullOrEmpty(characterUid) || string.IsNullOrEmpty(sceneName))
                return new EnemySpawnSaveData();

            try
            {
                string path = PathsManager.GetCharacterEnemySpawnsSceneFilePath(characterUid, sceneName);
                EnemySpawnSaveData data = XmlFileStore.Load<EnemySpawnSaveData>(path) ?? new EnemySpawnSaveData();
#if DEBUG
                OutwardGameSettings.LogMessage($"DataSerializer@LoadCharacterEnemySpawnsForScene uid='{characterUid}' scene='{sceneName}' records={data.Records?.Count ?? 0} path='{path}' exists={File.Exists(path)}");
#endif
                return data;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"DataSerializer@LoadCharacterEnemySpawnsForScene failed uid='{characterUid}' scene='{sceneName}': {ex.Message}");
                return new EnemySpawnSaveData();
            }
        }

        public bool SaveCharacterEnemySpawnsForScene(string characterUid, string sceneName, EnemySpawnSaveData data)
        {
            if (string.IsNullOrEmpty(characterUid) || string.IsNullOrEmpty(sceneName))
                return false;

            try
            {
                string path = PathsManager.GetCharacterEnemySpawnsSceneFilePath(characterUid, sceneName);
                int recordCount = data?.Records?.Count ?? 0;
                if (data == null || recordCount == 0)
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
#if DEBUG
                        OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterEnemySpawnsForScene deleted empty scene file uid='{characterUid}' scene='{sceneName}' path='{path}'");
#endif
                    }
                    return true;
                }

                bool saved = XmlFileStore.Save(path, data);
#if DEBUG
                OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterEnemySpawnsForScene uid='{characterUid}' scene='{sceneName}' records={recordCount} path='{path}' saved={saved}");
#endif
                return saved;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"DataSerializer@SaveCharacterEnemySpawnsForScene failed uid='{characterUid}' scene='{sceneName}': {ex.Message}");
                return false;
            }
        }

        public Dictionary<string, EnemySpawnSaveData> LoadAllCharacterEnemySpawnSceneFiles(string characterUid)
        {
            Dictionary<string, EnemySpawnSaveData> result = new Dictionary<string, EnemySpawnSaveData>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(characterUid))
                return result;

            try
            {
                string directory = PathsManager.GetCharacterEnemySpawnsDirectory(characterUid);
                if (!Directory.Exists(directory))
                    return result;

                string[] files = Directory.GetFiles(directory, "*.xml", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    EnemySpawnSaveData data = XmlFileStore.Load<EnemySpawnSaveData>(file);
                    if (data?.Records == null)
                        continue;

                    string sceneName = Path.GetFileNameWithoutExtension(file);
                    if (string.IsNullOrEmpty(sceneName))
                        continue;

                    result[sceneName] = data;
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"DataSerializer@LoadAllCharacterEnemySpawnSceneFiles failed uid='{characterUid}': {ex.Message}");
            }

            return result;
        }
    }
}
