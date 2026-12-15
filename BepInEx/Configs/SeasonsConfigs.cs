using BepInEx;
using BepInEx.Configuration;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Helpers.Config;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class SeasonsConfigs
    {
        public static ConfigEntry<float> WinterMinDurationHours;
        public static ConfigEntry<float> WinterMaxDurationHours;
        public static ConfigEntry<float> FoggySpiritsMinDurationHours;
        public static ConfigEntry<float> FoggySpiritsMaxDurationHours;
        public static ConfigEntry<float> FoggySpiritsFogMinDensity;
        public static ConfigEntry<float> FoggySpiritsFogMaxDensity;
        public static ConfigEntry<float> FoggySpiritsFogChangeMin;
        public static ConfigEntry<float> FoggySpiritsFogChangeMax;
        public static ConfigEntry<float> FoggySpiritsFogTransitionMinSeconds;
        public static ConfigEntry<float> FoggySpiritsFogTransitionMaxSeconds;
        public static ConfigEntry<float> FoggySpiritsFogPulseChance;
        public static ConfigEntry<int> FoggySpiritsFogUpdateIntervalGameMinutes;
        public static ConfigEntry<int> FoggySpiritsFogSwingMinHours;
        public static ConfigEntry<int> FoggySpiritsFogSwingMaxHours;
        public static ConfigEntry<float> FoggySpiritsFogCatchUpMaxSeconds;

        // Foggy Spirits climate swing (snowy <-> summer-like)
        public static ConfigEntry<bool> FoggySpiritsClimateSwingEnabled;
        public static ConfigEntry<int> FoggySpiritsClimateSwingMinHours;
        public static ConfigEntry<int> FoggySpiritsClimateSwingMaxHours;
        public static ConfigEntry<float> FoggySpiritsSnowySnowQuantity;
        public static ConfigEntry<float> FoggySpiritsSummerSnowQuantity;
        public static ConfigEntry<float> GreatWarMinDurationHours;
        public static ConfigEntry<float> GreatWarMaxDurationHours;
        public static ConfigEntry<bool> AddWinterToEnmerkarForest;
        public static ConfigEntry<bool> AddWinterToCaldera;
        public static ConfigEntry<bool> AddWinterToHallowedMarsh;
        public static ConfigEntry<bool> AddWinterToAbrassar;

        public static ConfigEntry<bool> AddFoggySpiritsToEnmerkarForest;
        public static ConfigEntry<bool> AddFoggySpiritsToCaldera;
        public static ConfigEntry<bool> AddFoggySpiritsToHallowedMarsh;
        public static ConfigEntry<bool> AddFoggySpiritsToAbrassar;
        public static ConfigEntry<bool> AddFoggySpiritsToAntiquePlateau;
        public static ConfigEntry<bool> AddFoggySpiritsToChersonese;

        public static ConfigEntry<bool> AddGreatWarToEnmerkarForest;
        public static ConfigEntry<bool> AddGreatWarToCaldera;
        public static ConfigEntry<bool> AddGreatWarToHallowedMarsh;
        public static ConfigEntry<bool> AddGreatWarToAbrassar;
        public static ConfigEntry<bool> AddGreatWarToAntiquePlateau;
        public static ConfigEntry<bool> AddGreatWarToChersonese;

        public static void Init(BaseUnityPlugin plugin)
        {
            SeasonDurationConfigsInit(plugin);
            WinterConfigsInit(plugin);
            FoggySpiritsConfigsInit(plugin);
            GreatWarConfigsInit(plugin);

            plugin.Config.SettingChanged += (_, args) =>
            {
                string section = args?.ChangedSetting?.Definition?.Section;
                string key = args?.ChangedSetting?.Definition?.Key;
                if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
                    return;

                if (section == "Seasons.Foggy Spirits" && key.StartsWith("FoggySpiritsFog", StringComparison.Ordinal))
                    RequestFoggySpiritsFogApply();
            };
        }

        private static ConfigApplyDebouncer _fogApplyDebouncer;

        public static void RequestFoggySpiritsFogApply()
        {
            EnsureFogApplyDebouncer();
            _fogApplyDebouncer?.Request();
        }

        private static void EnsureFogApplyDebouncer()
        {
            if (_fogApplyDebouncer != null)
                return;

            var runner = EnemyWaveManager.Instance;
            if (runner == null)
                return;

            _fogApplyDebouncer = new ConfigApplyDebouncer(runner, ApplyFoggySpiritsFogNow, 0.25f);
        }

        private static void ApplyFoggySpiritsFogNow()
        {
            try
            {
                SeasonsManager.Instance?.RequestFoggySpiritsFogReapply();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsConfigs@ApplyFoggySpiritsFogNow failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void SeasonDurationConfigsInit(BaseUnityPlugin plugin)
        {
            WinterMinDurationHours = plugin.Config.Bind(
                "Season Durations",
                "WinterMinDurationHours",
                360f,
                "Minimum duration (in game hours) for the Winter custom season. Default: 360."
            );
            WinterMaxDurationHours = plugin.Config.Bind(
                "Season Durations",
                "WinterMaxDurationHours",
                480f,
                "Maximum duration (in game hours) for the Winter custom season. Default: 480."
            );

            FoggySpiritsMinDurationHours = plugin.Config.Bind(
                "Season Durations",
                "FoggySpiritsMinDurationHours",
                240f,
                "Minimum duration (in game hours) for the Foggy Spirits custom season. Default: 240."
            );
            FoggySpiritsMaxDurationHours = plugin.Config.Bind(
                "Season Durations",
                "FoggySpiritsMaxDurationHours",
                360f,
                "Maximum duration (in game hours) for the Foggy Spirits custom season. Default: 360."
            );

            GreatWarMinDurationHours = plugin.Config.Bind(
                "Season Durations",
                "GreatWarMinDurationHours",
                72f,
                "Minimum duration (in game hours) for the Great War custom season. Default: 72."
            );
            GreatWarMaxDurationHours = plugin.Config.Bind(
                "Season Durations",
                "GreatWarMaxDurationHours",
                120f,
                "Maximum duration (in game hours) for the Great War custom season. Default: 120."
            );
        }

        public static void GreatWarConfigsInit(BaseUnityPlugin plugin)
        {
            AddGreatWarToAbrassar = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToAbrassar",
                true,
                "Will add great war season to Abrassar desert?"
            );

            AddGreatWarToEnmerkarForest = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToEnmerkarForest",
                true,
                "Will add great war season to Enmerkar Forest?"
            );

            AddGreatWarToHallowedMarsh = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToHallowedMarsh",
                true,
                "Will add great war season to Hallowed Marsh?"
            );

            AddGreatWarToCaldera = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToCaldera",
                true,
                "Will add great war season to Caldera?"
            );

            AddGreatWarToAntiquePlateau = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToAntiquePlateau",
                true,
                "Will add great war season to Antique Plateau?"
            );

            AddGreatWarToChersonese = plugin.Config.Bind(
                "Additional Seasons",
                "AddGreatWarToChersonese",
                true,
                "Will add great war season to Chersonese?"
            );
        }

        public static void FoggySpiritsConfigsInit(BaseUnityPlugin plugin)
        {
            FoggySpiritsFogMinDensity = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogMinDensity",
                0.005f,
                "Minimum fog density used by Foggy Spirits dynamic fog changes (Season.FogDensity). Lower = clearer moments (0.003 is Great-War-like, 0.02 Winter-like). Default: 0.005."
            );
            FoggySpiritsFogMaxDensity = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogMaxDensity",
                0.28f,
                "Maximum fog density used by Foggy Spirits dynamic fog changes (Season.FogDensity). Higher = thicker fog. Default: 0.28."
            );
            FoggySpiritsFogChangeMin = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogChangeMin",
                0.08f,
                "Minimum fog density change per fog update for Foggy Spirits. Used as a floor; hourly cycle is phase-driven for drastic changes. Default: 0.08."
            );
            FoggySpiritsFogChangeMax = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogChangeMax",
                0.20f,
                "Maximum fog density change per fog update for Foggy Spirits. Default: 0.20."
            );
            FoggySpiritsFogTransitionMinSeconds = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogTransitionMinSeconds",
                18f,
                "Minimum real-time seconds for Foggy Spirits fog transitions. Higher = slower/smoother. Default: 18."
            );
            FoggySpiritsFogTransitionMaxSeconds = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogTransitionMaxSeconds",
                40f,
                "Maximum real-time seconds for Foggy Spirits fog transitions. Higher = slower/smoother. Default: 40."
            );
            FoggySpiritsFogPulseChance = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogPulseChance",
                0.35f,
                "Chance (0-1) for Foggy Spirits to occasionally jump faster toward the current target direction. Default: 0.35."
            );
            FoggySpiritsFogUpdateIntervalGameMinutes = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogUpdateIntervalGameMinutes",
                60,
                "How often (in in-game minutes) Foggy Spirits updates fog buildup. 60 = once per in-game hour. Uses game time (sleep/time jumps are caught up smoothly). Default: 60."
            );
            FoggySpiritsFogSwingMinHours = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogSwingMinHours",
                2,
                "Minimum real in-game hours for a full fog swing from clear to dense (or back). Converted to update steps using FoggySpiritsFogUpdateIntervalGameMinutes. Default: 2."
            );
            FoggySpiritsFogSwingMaxHours = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogSwingMaxHours",
                3,
                "Maximum real in-game hours for a full fog swing from clear to dense (or back). Converted to update steps using FoggySpiritsFogUpdateIntervalGameMinutes. Default: 3."
            );

            FoggySpiritsFogCatchUpMaxSeconds = plugin.Config.Bind(
                "Seasons.Foggy Spirits",
                "FoggySpiritsFogCatchUpMaxSeconds",
                90f,
                "Maximum real-time seconds for a fog catch-up transition after sleep/time jumps. Keeps changes smooth without taking too long. Default: 90."
            );

            

            FoggySpiritsClimateSwingEnabled = plugin.Config.Bind(
                "Seasons - Foggy Spirits",
                "FoggySpiritsClimateSwingEnabled",
                true,
                "If true, Foggy Spirits smoothly swings between snowy and summer-like climate (snow quantity and mild temperatures). Default: true."
            );

            FoggySpiritsClimateSwingMinHours = plugin.Config.Bind(
                "Seasons - Foggy Spirits",
                "FoggySpiritsClimateSwingMinHours",
                6,
                "Minimum game hours before Foggy Spirits climate swing can change direction (snowy <-> summer-like). Default: 6."
            );

            FoggySpiritsClimateSwingMaxHours = plugin.Config.Bind(
                "Seasons - Foggy Spirits",
                "FoggySpiritsClimateSwingMaxHours",
                10,
                "Maximum game hours before Foggy Spirits climate swing can change direction (snowy <-> summer-like). Default: 10."
            );

            FoggySpiritsSnowySnowQuantity = plugin.Config.Bind(
                "Seasons - Foggy Spirits",
                "FoggySpiritsSnowySnowQuantity",
                0.8f,
                "Target snow quantity for the snowy phase of Foggy Spirits climate swing (0-1). Default: 0.8."
            );

            FoggySpiritsSummerSnowQuantity = plugin.Config.Bind(
                "Seasons - Foggy Spirits",
                "FoggySpiritsSummerSnowQuantity",
                0.0f,
                "Target snow quantity for the summer-like phase of Foggy Spirits climate swing (0-1). Default: 0.0."
            );AddFoggySpiritsToAbrassar = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToAbrassar",
                true,
                "Will add foggy spirits season to Abrassar desert?"
            );

            AddFoggySpiritsToEnmerkarForest = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToEnmerkarForest",
                true,
                "Will add foggy spirits season to Enmerkar Forest?"
            );

            AddFoggySpiritsToHallowedMarsh = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToHallowedMarsh",
                true,
                "Will add foggy spirits season to Hallowed Marsh?"
            );

            AddFoggySpiritsToCaldera = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToCaldera",
                true,
                "Will add foggy spirits season to Caldera?"
            );

            AddFoggySpiritsToAntiquePlateau = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToAntiquePlateau",
                true,
                "Will add foggy spirits season to Antique Plateau?"
            );

            AddFoggySpiritsToChersonese = plugin.Config.Bind(
                "Additional Seasons",
                "AddFoggySpiritsToChersonese",
                true,
                "Will add foggy spirits season to Chersonese?"
            );
        }

        public static void WinterConfigsInit(BaseUnityPlugin plugin)
        {
            AddWinterToAbrassar = plugin.Config.Bind(
                "Additional Seasons",
                "AddWinterToAbrassar",
                true,
                "Will add winter to Abrassar desert?"
            );

            AddWinterToEnmerkarForest = plugin.Config.Bind(
                "Additional Seasons",
                "AddWinterToEnmerkarForest",
                true,
                "Will add winter to Enmerkar Forest?"
            );

            AddWinterToHallowedMarsh = plugin.Config.Bind(
                "Additional Seasons",
                "AddWinterToHallowedMarsh",
                true,
                "Will add winter to Hallowed Marsh?"
            );

            AddWinterToCaldera = plugin.Config.Bind(
                "Additional Seasons",
                "AddWinterToCaldera",
                true,
                "Will add winter to Caldera?"
            );
        }
    }
}
