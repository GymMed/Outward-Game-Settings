using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime;
using OutwardGameSettings.Utility.Enemies.Waves;
using OutwardGameSettings.Utility.Logging;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Services
{
    public sealed class CustomWaveCatalog
    {
        public const string WaveIdPrefix = "CustomWave.";

        private readonly object _sync = new object();
        private readonly List<CustomWaveDefinition> _definitions = new List<CustomWaveDefinition>();
        private readonly List<CustomSlCharacterWave> _waves = new List<CustomSlCharacterWave>();
        private readonly Dictionary<string, CustomSlCharacterWave> _wavesById = new Dictionary<string, CustomSlCharacterWave>(StringComparer.OrdinalIgnoreCase);
        private readonly SlCharacterPrototypeResolver _prototypeResolver = new SlCharacterPrototypeResolver();

        public IReadOnlyList<CustomSlCharacterWave> Waves
        {
            get
            {
                lock (_sync)
                    return _waves.ToArray();
            }
        }

        public SlCharacterPrototypeResolver PrototypeResolver => _prototypeResolver;

        public void Reload()
        {
            lock (_sync)
            {
                _definitions.Clear();
                _waves.Clear();
                _wavesById.Clear();

                if (!(CustomWaveCharactersConfigs.EnableCustomSlCharacterWave?.Value ?? true))
                    return;

                CustomWaveManifest manifest = LoadManifest();
                if (manifest?.Waves != null)
                {
                    for (int i = 0; i < manifest.Waves.Count; i++)
                    {
                        CustomWaveDefinition definition = manifest.Waves[i];
                        if (definition == null)
                            continue;

                        NormalizeDefinition(definition);
                        if (!string.IsNullOrWhiteSpace(definition.Id))
                            _definitions.Add(definition);
                    }
                }

                if (CustomWaveCharactersConfigs.AutoImportFromOgsSideLoaderCharacters?.Value ?? true)
                    AutoImportFromOgsSideLoaderCharacters();

                BuildWaves();
                OutwardGameSettings.LogMessage($"CustomWaveCatalog@Reload loaded {_definitions.Count} custom wave definition(s), {_waves.Count} runtime wave(s).");
            }
        }

        public bool TryGetWave(string waveId, out CustomSlCharacterWave wave)
        {
            lock (_sync)
                return _wavesById.TryGetValue(waveId ?? string.Empty, out wave) && wave != null;
        }

        public bool TryGetWaveForDefinitionId(string customWaveDefinitionId, out CustomSlCharacterWave wave)
        {
            string waveId = BuildWaveId(customWaveDefinitionId);
            return TryGetWave(waveId, out wave);
        }

        public static string BuildWaveId(string customWaveDefinitionId)
        {
            if (string.IsNullOrWhiteSpace(customWaveDefinitionId))
                return string.Empty;

            return WaveIdPrefix + customWaveDefinitionId.Trim();
        }

        public static bool TryExtractCustomWaveDefinitionId(string waveId, out string customWaveDefinitionId)
        {
            customWaveDefinitionId = null;
            if (string.IsNullOrWhiteSpace(waveId))
                return false;

            string trimmed = waveId.Trim();
            if (!trimmed.StartsWith(WaveIdPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            customWaveDefinitionId = trimmed.Substring(WaveIdPrefix.Length);
            return !string.IsNullOrWhiteSpace(customWaveDefinitionId);
        }

        private void BuildWaves()
        {
            for (int i = 0; i < _definitions.Count; i++)
            {
                CustomWaveDefinition definition = _definitions[i];
                if (definition == null || !definition.Enabled)
                    continue;

                if (!definition.HasEnabledCharacters())
                    continue;

                string waveId = BuildWaveId(definition.Id);
                if (string.IsNullOrWhiteSpace(waveId) || _wavesById.ContainsKey(waveId))
                {
                    LogService.LogWarning($"CustomWaveCatalog@BuildWaves skipped duplicate/invalid wave id '{definition.Id}'.");
                    continue;
                }

                CustomSlCharacterWave wave = new CustomSlCharacterWave(definition, this);
                _waves.Add(wave);
                _wavesById[waveId] = wave;
            }
        }

        private CustomWaveManifest LoadManifest()
        {
            string manifestPath = GetManifestPath();
            if (!File.Exists(manifestPath))
            {
                CreateManifestTemplate(manifestPath);
                return new CustomWaveManifest();
            }

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(CustomWaveManifest));
                using (FileStream stream = File.OpenRead(manifestPath))
                {
                    return serializer.Deserialize(stream) as CustomWaveManifest ?? new CustomWaveManifest();
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "CustomWaveCatalog@LoadManifest");
                return new CustomWaveManifest();
            }
        }

        private void AutoImportFromOgsSideLoaderCharacters()
        {
            string charactersDirectory = SlCharacterPrototypeResolver.GetOgsSideLoaderCharactersDirectory();
            if (string.IsNullOrEmpty(charactersDirectory) || !Directory.Exists(charactersDirectory))
                return;

            string[] files = Directory.GetFiles(charactersDirectory, "*.xml", SearchOption.AllDirectories);
            if (files == null || files.Length == 0)
                return;

            CustomWaveDefinition autoWave = GetOrCreateAutoImportWave();
            for (int i = 0; i < files.Length; i++)
            {
                TryAutoImportFile(autoWave, files[i], charactersDirectory);
            }

            if (autoWave.Characters.Count == 0)
                _definitions.Remove(autoWave);
        }

        private CustomWaveDefinition GetOrCreateAutoImportWave()
        {
            for (int i = 0; i < _definitions.Count; i++)
            {
                CustomWaveDefinition definition = _definitions[i];
                if (definition != null && string.Equals(definition.Id, "AutoImportedSideLoaderCharacters", StringComparison.OrdinalIgnoreCase))
                    return definition;
            }

            CustomWaveDefinition autoWave = new CustomWaveDefinition
            {
                Id = "AutoImportedSideLoaderCharacters",
                Enabled = true,
                Weight = 12.5f,
                MinEnemies = 1,
                MaxEnemies = 5,
                MinRadiusSpawn = 20,
                MaxRadiusSpawn = 40,
                NotificationMessage = "Custom enemies are ambushing!",
                EnemyNamePrefix = "Custom Enemy",
                Characters = new List<CustomWaveCharacterDefinition>()
            };
            _definitions.Add(autoWave);
            return autoWave;
        }

        private void TryAutoImportFile(CustomWaveDefinition autoWave, string fullPath, string charactersDirectory)
        {
            try
            {
                if (IsFileReferenced(fullPath))
                    return;

                object loaded;
                try
                {
                    loaded = Serializer.LoadFromXml(fullPath);
                }
                catch
                {
                    return; // not an SL_Character XML
                }

                SL_Character character = loaded as SL_Character;
                if (character == null)
                    return;

                string relativePath = GetRelativePathSafe(charactersDirectory, fullPath);
                string characterId = !string.IsNullOrWhiteSpace(character.UID)
                    ? "uid_" + SanitizeId(character.UID)
                    : "file_" + SanitizeId(Path.GetFileNameWithoutExtension(fullPath));

                if (HasCharacterId(autoWave, characterId))
                    characterId = characterId + "_" + Math.Abs(fullPath.GetHashCode());

                autoWave.Characters.Add(new CustomWaveCharacterDefinition
                {
                    Id = characterId,
                    Enabled = true,
                    Weight = 1f,
                    SourceType = CustomWaveCharacterSourceType.File,
                    SourceFile = relativePath,
                    Name = !string.IsNullOrWhiteSpace(character.Name) ? character.Name : Path.GetFileNameWithoutExtension(fullPath)
                });
            }
            catch (Exception ex)
            {
                LogService.LogWarning($"CustomWaveCatalog@TryAutoImportFile skipped '{fullPath}': {ex.Message}");
            }
        }

        private bool IsFileReferenced(string fullPath)
        {
            string normalizedFullPath = Path.GetFullPath(fullPath);
            for (int i = 0; i < _definitions.Count; i++)
            {
                CustomWaveDefinition definition = _definitions[i];
                if (definition?.Characters == null)
                    continue;

                for (int j = 0; j < definition.Characters.Count; j++)
                {
                    CustomWaveCharacterDefinition character = definition.Characters[j];
                    if (character == null || character.SourceType != CustomWaveCharacterSourceType.File)
                        continue;

                    string resolved = SlCharacterPrototypeResolver.ResolveSourceFilePath(character.SourceFile);
                    if (string.IsNullOrEmpty(resolved))
                        continue;

                    if (string.Equals(Path.GetFullPath(resolved), normalizedFullPath, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        private static bool HasCharacterId(CustomWaveDefinition waveDefinition, string characterId)
        {
            if (waveDefinition?.Characters == null)
                return false;

            for (int i = 0; i < waveDefinition.Characters.Count; i++)
            {
                CustomWaveCharacterDefinition character = waveDefinition.Characters[i];
                if (character != null && string.Equals(character.Id, characterId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static void NormalizeDefinition(CustomWaveDefinition definition)
        {
            definition.Id = (definition.Id ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(definition.Id))
                definition.Id = "CustomWave_" + Guid.NewGuid().ToString("N");

            if (definition.Weight < 0f) definition.Weight = 0f;
            if (definition.MinEnemies < 1) definition.MinEnemies = 1;
            if (definition.MaxEnemies < definition.MinEnemies) definition.MaxEnemies = definition.MinEnemies;
            if (definition.MinRadiusSpawn < 0) definition.MinRadiusSpawn = 0;
            if (definition.MaxRadiusSpawn < definition.MinRadiusSpawn) definition.MaxRadiusSpawn = definition.MinRadiusSpawn;
            if (string.IsNullOrWhiteSpace(definition.EnemyNamePrefix)) definition.EnemyNamePrefix = "Custom Enemy";
            if (string.IsNullOrWhiteSpace(definition.NotificationMessage)) definition.NotificationMessage = "Custom enemies are ambushing!";
            if (definition.Characters == null) definition.Characters = new List<CustomWaveCharacterDefinition>();

            for (int i = 0; i < definition.Characters.Count; i++)
            {
                CustomWaveCharacterDefinition character = definition.Characters[i];
                if (character == null)
                    continue;

                character.Id = (character.Id ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(character.Id))
                    character.Id = "character_" + (i + 1);

                if (character.Weight < 0f)
                    character.Weight = 0f;

                character.SourceUid = character.SourceUid?.Trim();
                character.SourceFile = character.SourceFile?.Trim();
            }
        }

        private static string GetManifestPath()
        {
            string fileName = CustomWaveCharactersConfigs.ManifestFileName?.Value;
            if (string.IsNullOrWhiteSpace(fileName))
                fileName = "CustomWaveCharacters.xml";
            return Path.Combine(PathsManager.ConfigPath, fileName);
        }

        private static void CreateManifestTemplate(string manifestPath)
        {
            try
            {
                string directory = Path.GetDirectoryName(manifestPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                if (File.Exists(manifestPath))
                    return;

                CustomWaveManifest template = new CustomWaveManifest
                {
                    Waves = new List<CustomWaveDefinition>
                    {
                        new CustomWaveDefinition
                        {
                            Id = "MyCustomMagesWave",
                            Enabled = false,
                            Weight = 12.5f,
                            MinEnemies = 2,
                            MaxEnemies = 2,
                            MinRadiusSpawn = 20,
                            MaxRadiusSpawn = 40,
                            NotificationMessage = "Custom mages are ambushing!",
                            EnemyNamePrefix = "Custom Mage",
                            Characters = new List<CustomWaveCharacterDefinition>
                            {
                                new CustomWaveCharacterDefinition
                                {
                                    Id = "mage_1",
                                    Enabled = true,
                                    Weight = 1f,
                                    SourceType = CustomWaveCharacterSourceType.RegisteredUid,
                                    SourceUid = "PUT_SL_CHARACTER_UID_HERE",
                                    Name = "Example Mage"
                                }
                            }
                        }
                    }
                };

                XmlSerializer serializer = new XmlSerializer(typeof(CustomWaveManifest));
                using (FileStream stream = File.Create(manifestPath))
                {
                    serializer.Serialize(stream, template);
                }
            }
            catch (Exception ex)
            {
                LogService.LogWarning($"CustomWaveCatalog@CreateManifestTemplate failed: {ex.Message}");
            }
        }

        private static string SanitizeId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "id";

            char[] chars = value.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool ok = (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9')
                    || c == '_'
                    || c == '-';
                if (!ok)
                    chars[i] = '_';
            }

            return new string(chars);
        }

        private static string GetRelativePathSafe(string baseDirectory, string fullPath)
        {
            try
            {
                if (string.IsNullOrEmpty(baseDirectory))
                    return fullPath;

                Uri baseUri = new Uri(AppendDirectorySeparatorChar(Path.GetFullPath(baseDirectory)));
                Uri pathUri = new Uri(Path.GetFullPath(fullPath));
                string relative = Uri.UnescapeDataString(baseUri.MakeRelativeUri(pathUri).ToString());
                return relative.Replace('/', Path.DirectorySeparatorChar);
            }
            catch
            {
                return Path.GetFileName(fullPath);
            }
        }

        private static string AppendDirectorySeparatorChar(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            if (!path.EndsWith(Path.DirectorySeparatorChar.ToString()) && !path.EndsWith(Path.AltDirectorySeparatorChar.ToString()))
                return path + Path.DirectorySeparatorChar;
            return path;
        }

    }
}
