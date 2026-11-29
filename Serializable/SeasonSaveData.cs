using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class SeasonSaveData
    {
        public List<SeasonAreaSaveEntry> Areas = new List<SeasonAreaSaveEntry>();
    }
}
