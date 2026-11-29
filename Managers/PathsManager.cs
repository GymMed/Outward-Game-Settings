using System;
using System.IO;
using System.Text;

namespace OutwardGameSettings.Managers
{
    public static class PathsManager
    {
        public const string ConfigDirectoryName = "Game_Settings";
        public const string EventsFileName = "Events.xml";
        public const string SeasonsFileName = "Seasons.xml";
        public const string EnemySpawnsFileName = "EnemySpawns.xml";
        public const string EnemySpawnsDirectoryName = "EnemySpawns";
        public static readonly string ConfigPath = Path.Combine(OutwardModsCommunicator.Managers.PathsManager.ConfigPath, ConfigDirectoryName);
        public static readonly string SavesPath = Path.Combine(ConfigPath, "Saves");

        public static void Initialize()
        {
            EnsureDirectory(ConfigPath);
            EnsureDirectory(SavesPath);
        }

        public static string GetCharacterSavePath(string characterUID)
        {
            if (string.IsNullOrEmpty(characterUID))
                return SavesPath;

            string path = Path.Combine(SavesPath, characterUID);
            EnsureDirectory(path);
            return path;
        }

        public static string GetCharacterFilePath(string characterUID, string fileName)
        {
            return Path.Combine(GetCharacterSavePath(characterUID), fileName);
        }

        public static string GetCharacterEnemySpawnsDirectory(string characterUID)
        {
            string path = Path.Combine(GetCharacterSavePath(characterUID), EnemySpawnsDirectoryName);
            EnsureDirectory(path);
            return path;
        }

        public static string GetCharacterEnemySpawnsSceneFilePath(string characterUID, string sceneName)
        {
            string safeSceneName = SanitizeFileName(sceneName);
            if (string.IsNullOrEmpty(safeSceneName))
                safeSceneName = "_unknown";

            return Path.Combine(GetCharacterEnemySpawnsDirectory(characterUID), safeSceneName + ".xml");
        }

        public static string GetLegacyCharacterEnemySpawnsFilePath(string characterUID)
        {
            return GetCharacterFilePath(characterUID, EnemySpawnsFileName);
        }

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            char[] invalidChars = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool invalid = false;
                for (int j = 0; j < invalidChars.Length; j++)
                {
                    if (c == invalidChars[j])
                    {
                        invalid = true;
                        break;
                    }
                }

                builder.Append(invalid ? '_' : c);
            }

            string sanitized = builder.ToString().Trim().TrimEnd('.');
            return string.IsNullOrEmpty(sanitized) ? string.Empty : sanitized;
        }

        public static bool TryGetLocalCharacterUID(out string characterUID)
        {
            characterUID = null;
            try
            {
                CharacterManager characterManager = CharacterManager.Instance;
                if (characterManager == null)
                    return false;

                string[] localPlayersUID = Global.Lobby?.LocalPlayersUID;
                if (localPlayersUID == null || localPlayersUID.Length == 0 || string.IsNullOrEmpty(localPlayersUID[0]))
                    return false;

                Character localCharacter = characterManager.GetCharacterFromPlayer(localPlayersUID[0]);
                if (localCharacter == null)
                    localCharacter = characterManager.GetFirstLocalCharacter();

                characterUID = localCharacter?.UID;
                return !string.IsNullOrEmpty(characterUID);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"PathsManager@TryGetLocalCharacterUID failed: {ex.Message}");
#endif
                characterUID = null;
                return false;
            }
        }

        public static bool TryGetLocalCharacterFilePath(string fileName, out string path)
        {
            if (!TryGetLocalCharacterUID(out string characterUID))
            {
                path = null;
                return false;
            }

            path = GetCharacterFilePath(characterUID, fileName);
            return true;
        }

        private static void EnsureDirectory(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }

        static PathsManager()
        {
            Initialize();
        }
    }
}
