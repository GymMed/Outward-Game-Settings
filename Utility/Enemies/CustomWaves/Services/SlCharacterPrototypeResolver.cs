using System;
using System.Collections.Generic;
using System.IO;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions;
using OutwardGameSettings.Utility.Logging;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Services
{
    public sealed class SlCharacterPrototypeResolver
    {
        private readonly Dictionary<string, CachedPrototype> _fileCache = new Dictionary<string, CachedPrototype>(StringComparer.OrdinalIgnoreCase);
        private readonly object _sync = new object();

        public bool TryResolve(CustomWaveCharacterDefinition definition, out SL_Character prototype, out string error)
        {
            prototype = null;
            error = null;

            if (definition == null || !definition.Enabled)
            {
                error = "character definition is null or disabled";
                return false;
            }

            try
            {
                switch (definition.SourceType)
                {
                    case CustomWaveCharacterSourceType.File:
                        return TryResolveFile(definition, out prototype, out error);
                    case CustomWaveCharacterSourceType.RegisteredUid:
                    default:
                        return TryResolveRegisteredUid(definition, out prototype, out error);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                LogService.LogException(ex, "SlCharacterPrototypeResolver@TryResolve");
                return false;
            }
        }

        private bool TryResolveRegisteredUid(CustomWaveCharacterDefinition definition, out SL_Character prototype, out string error)
        {
            prototype = null;
            error = null;

            string uid = definition.SourceUid?.Trim();
            if (string.IsNullOrEmpty(uid))
            {
                error = "SourceUid is empty";
                return false;
            }

            if (CustomCharacters.Templates == null || !CustomCharacters.Templates.TryGetValue(uid, out SL_Character source) || source == null)
            {
                error = $"registered SL_Character UID '{uid}' was not found (is the SL pack/mod loaded?)";
                return false;
            }

            prototype = SlCharacterCloneService.Clone(source);
            if (prototype == null)
            {
                error = $"failed to clone registered SL_Character UID '{uid}' (type '{source.GetType().FullName}')";
                return false;
            }

            NormalizePrototype(prototype, uid);
            return true;
        }

        private bool TryResolveFile(CustomWaveCharacterDefinition definition, out SL_Character prototype, out string error)
        {
            prototype = null;
            error = null;

            string path = ResolveSourceFilePath(definition.SourceFile);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                error = $"source file not found: '{definition.SourceFile}'";
                return false;
            }

            string fullPath = Path.GetFullPath(path);
            DateTime mtimeUtc = File.GetLastWriteTimeUtc(fullPath);

            lock (_sync)
            {
                if (_fileCache.TryGetValue(fullPath, out CachedPrototype cached)
                    && cached != null
                    && cached.MtimeUtc == mtimeUtc
                    && cached.Prototype != null)
                {
                    prototype = SlCharacterCloneService.Clone(cached.Prototype);
                    if (prototype != null)
                    {
                        NormalizePrototype(prototype, cached.Prototype.UID);
                        return true;
                    }
                }
            }

            object loaded = Serializer.LoadFromXml(fullPath);
            SL_Character source = loaded as SL_Character;
            if (source == null)
            {
                error = $"file '{fullPath}' is not an SL_Character (got '{loaded?.GetType().FullName ?? "null"}')";
                return false;
            }

            SL_Character cachedClone = SlCharacterCloneService.Clone(source);
            if (cachedClone == null)
            {
                error = $"failed to clone SL_Character from '{fullPath}' (type '{source.GetType().FullName}')";
                return false;
            }

            lock (_sync)
            {
                _fileCache[fullPath] = new CachedPrototype
                {
                    MtimeUtc = mtimeUtc,
                    Prototype = cachedClone
                };
            }

            prototype = SlCharacterCloneService.Clone(cachedClone);
            NormalizePrototype(prototype, source.UID);
            return prototype != null;
        }

        public static string ResolveSourceFilePath(string sourceFile)
        {
            if (string.IsNullOrWhiteSpace(sourceFile))
                return null;

            string trimmed = sourceFile.Trim();
            if (Path.IsPathRooted(trimmed))
                return trimmed;

            string fromCharacters = Path.Combine(GetOgsSideLoaderCharactersDirectory() ?? string.Empty, trimmed);
            if (File.Exists(fromCharacters))
                return fromCharacters;

            string fromPlugin = Path.Combine(GetPluginDirectory() ?? string.Empty, trimmed);
            if (File.Exists(fromPlugin))
                return fromPlugin;

            return fromCharacters;
        }

        public static string GetOgsSideLoaderCharactersDirectory()
        {
            string pluginDir = GetPluginDirectory();
            if (string.IsNullOrEmpty(pluginDir))
                return null;

            return Path.Combine(pluginDir, "SideLoader", "Characters");
        }

        public static string GetPluginDirectory()
        {
            try
            {
                string location = typeof(SlCharacterPrototypeResolver).Assembly.Location;
                if (!string.IsNullOrEmpty(location))
                    return Path.GetDirectoryName(location);
            }
            catch (Exception ex)
            {
                LogService.LogWarning($"SlCharacterPrototypeResolver@GetPluginDirectory failed: {ex.Message}");
            }

            return null;
        }

        private static void NormalizePrototype(SL_Character prototype, string fallbackUid)
        {
            if (prototype == null)
                return;

            if (string.IsNullOrWhiteSpace(prototype.UID))
                prototype.UID = fallbackUid ?? string.Empty;

            prototype.SceneToSpawn = string.Empty;
        }

        private sealed class CachedPrototype
        {
            public DateTime MtimeUtc;
            public SL_Character Prototype;
        }
    }
}
