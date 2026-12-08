using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Seasons.Custom;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    public class BasicSeason
    {
        private Season _season;
        private CustomSeasonDefinition _definition;
        private bool _isSafe;

        public Action OnHour { get; set; }

        public BasicSeason(Season season, CustomSeasonDefinition definition)
        {
            _season = season;
            _definition = definition;
        }

        public Season Season { get => _season; set => _season = value; }
        public CustomSeasonDefinition Definition { get => _definition; set => _definition = value; }
        public string CustomSeasonName => _definition?.Name;
        public bool IsSafe { get => _isSafe; set => _isSafe = value; }

        public void init()
        {
            EnvironmentConditions.Instance.Seasons.Add(Season);

            if (EnvironmentConditions.Instance.Seasons.Count > 0)
                Season.transform.SetParent(EnvironmentConditions.Instance.Seasons[0].transform.parent);
            else
            {
                GameObject go = new GameObject("Seasons");
                go.transform.SetParent(EnvironmentConditions.Instance.transform);
                Season.transform.SetParent(go.transform);
            }

            SeasonsManager.FillWeatherEffects(ref WeatherManagerNew.Instance.RainEffects);
            SeasonsManager.FillWeatherEffects(ref WeatherManagerNew.Instance.SnowEffects);
            SeasonsManager.FillWeatherEffects(ref WeatherManagerNew.Instance.SeasonEffects);
        }
    }
}
