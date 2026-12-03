using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    /// <summary>
    /// Per-scene spawn document persisted at <c>.../EnemySpawns/&lt;SceneName&gt;.xml</c>.
    /// The scene name is NOT repeated inside the document: it is derived from the file name
    /// (the directory holds that information) and passed around at runtime.
    /// </summary>
    [Serializable]
    public class EnemySpawnSaveData
    {
        /// <summary>Schema version for the WHOLE document (not per record).</summary>
        public const int CurrentSaveVersion = 2;

        /// <summary>
        /// 0 means the document predates the version field; migration treats it as version 1.
        /// The save path always stamps <see cref="CurrentSaveVersion"/> before writing.
        /// </summary>
        public int SaveVersion;
        public List<EnemySpawnRecord> Records = new List<EnemySpawnRecord>();
    }
}
