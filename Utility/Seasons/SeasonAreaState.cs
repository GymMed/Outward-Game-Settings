using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    public sealed class SeasonAreaState
    {
        public int SeasonAreaID { get; set; } = -1;
        public string CustomSeasonName { get; set; }
        public int SeasonIndex { get; set; } = -1;
        public Vector2 NextSeasonTime { get; set; }
        public float SnowQuantity { get; set; }
        public bool HasCapturedState { get; set; }

        public void Clear()
        {
            CustomSeasonName = null;
            SeasonIndex = -1;
            NextSeasonTime = default;
            SnowQuantity = 0f;
            HasCapturedState = false;
        }
    }
}