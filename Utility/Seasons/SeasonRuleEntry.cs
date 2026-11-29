using BepInEx.Configuration;
using OutwardGameSettings.Utility.Enums;
using System;

namespace OutwardGameSettings.Utility.Seasons
{
    public sealed class SeasonRuleEntry
    {
        public CustomSeasons Season { get; }
        public Func<ConfigEntry<bool>> Config { get; }
        public bool IsSafe { get; }

        public SeasonRuleEntry(CustomSeasons season, Func<ConfigEntry<bool>> config, bool isSafe = false)
        {
            Season = season;
            Config = config;
            IsSafe = isSafe;
        }

        public bool IsEnabled => Config?.Invoke()?.Value == true;
    }
}
