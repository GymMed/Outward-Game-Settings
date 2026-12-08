using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Custom
{
    public abstract class CustomSeasonDefinition
    {
        public abstract string Id { get; }
        public abstract string Name { get; }
        public virtual bool IsSafeByDefault => false;

        public abstract Vector2 GetNextSeasonDuration();
        protected abstract void ConfigureSeason(Season season);

        public virtual void OnHour(Season season)
        {
        }

        public BasicSeason CreateBasicSeason()
        {
            Season season = CustomSeasonFactory.CreateSeasonShell(Name);
            ConfigureSeason(season);
            season.NextSeason = SanitizeDuration(GetNextSeasonDuration());

            BasicSeason basicSeason = new BasicSeason(season, this);
            basicSeason.IsSafe = IsSafeByDefault;
            basicSeason.OnHour = () => OnHour(season);
            return basicSeason;
        }

        protected static Vector2 SanitizeDuration(Vector2 duration)
        {
            float min = duration.x;
            float max = duration.y;
            if (float.IsNaN(min) || float.IsInfinity(min) || min < 1f) min = 1f;
            if (float.IsNaN(max) || float.IsInfinity(max) || max < min) max = min;
            return new Vector2(min, max);
        }
    }
}
