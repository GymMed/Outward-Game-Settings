using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Seasons
{
    public sealed class SeasonAreaRule
    {
        public AreaManager.AreaEnum Area { get; }
        public IReadOnlyList<SeasonRuleEntry> Entries { get; }

        public SeasonAreaRule(AreaManager.AreaEnum area, IReadOnlyList<SeasonRuleEntry> entries)
        {
            Area = area;
            Entries = entries;
        }
    }
}
