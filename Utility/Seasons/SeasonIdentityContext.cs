using OutwardGameSettings.Managers;
using System;


namespace OutwardGameSettings.Utility.Seasons
{
    public sealed class SeasonIdentityContext
    {
        public Season ReportedSeason { get; set; }
        public Season EffectiveSeason { get; set; }
        public string EffectiveCustomSeasonName { get; set; }
        public int EffectiveSeasonIndex { get; set; }
        public bool IsCustomSeason { get; set; }
        public bool IsPendingRestoreFallback { get; set; }

        public bool IsCustomSeasonNamed(string name)
        {
            return IsCustomSeason && !string.IsNullOrEmpty(EffectiveCustomSeasonName)
                && EffectiveCustomSeasonName.Equals(name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
