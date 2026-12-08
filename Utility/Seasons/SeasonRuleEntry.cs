using BepInEx.Configuration;
using OutwardGameSettings.Utility.Seasons.Custom;
using System;

namespace OutwardGameSettings.Utility.Seasons
{
    public sealed class SeasonRuleEntry
    {
        public CustomSeasonDefinition Season { get; }
        public Func<ConfigEntry<bool>> Config { get; }
        public bool IsSafe { get; }
        /// <summary>
        /// Optional target index in EnvironmentConditions.Seasons. Null means append to end.
        /// </summary>
        public int? InsertIndex { get; }

        public SeasonRuleEntry(CustomSeasonDefinition season, Func<ConfigEntry<bool>> config, bool isSafe = false, int? insertIndex = null)
        {
            Season = season;
            Config = config;
            IsSafe = isSafe;
            InsertIndex = insertIndex;
        }

        public bool IsEnabled => Config?.Invoke()?.Value == true;
    }
}
