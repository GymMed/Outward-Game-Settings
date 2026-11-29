using System;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class SeasonAreaSaveEntry
    {
        public int SeasonAreaID = -1;
        public string CustomSeasonName;
        public int SeasonIndex = -1;
        public float NextSeasonTimeX;
        public float NextSeasonTimeY;
        public float SnowQuantity;
        public bool HasCapturedState;
    }
}
