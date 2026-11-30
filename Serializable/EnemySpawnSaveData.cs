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
        public const int CurrentSaveVersion = 1;

        public int SaveVersion = CurrentSaveVersion;
        public List<EnemySpawnRecord> Records = new List<EnemySpawnRecord>();
    }
}
