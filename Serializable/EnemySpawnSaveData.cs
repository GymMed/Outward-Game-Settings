using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class EnemySpawnSaveData
    {
        public List<EnemySpawnRecord> Records = new List<EnemySpawnRecord>();
    }
}
