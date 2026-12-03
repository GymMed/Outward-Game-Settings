#if DEBUG
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Seasons;
using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Helpers.Testing
{
    public static class SeasonsDebugTests
    {
        public static void Run()
        {
            int passed = 0;
            int failed = 0;

            RunTest("SeasonAreaRules has rules for known areas", () =>
            {
                RequiredRule(AreaManager.AreaEnum.CierzoVillage);
                RequiredRule(AreaManager.AreaEnum.CierzoOutside);
                RequiredRule(AreaManager.AreaEnum.Monsoon);
                RequiredRule(AreaManager.AreaEnum.HallowedMarsh);
                RequiredRule(AreaManager.AreaEnum.Berg);
                RequiredRule(AreaManager.AreaEnum.Emercar);
                RequiredRule(AreaManager.AreaEnum.Levant);
                RequiredRule(AreaManager.AreaEnum.Abrassar);
                RequiredRule(AreaManager.AreaEnum.Harmattan);
                RequiredRule(AreaManager.AreaEnum.AntiqueField);
                RequiredRule(AreaManager.AreaEnum.NewSirocco);
                RequiredRule(AreaManager.AreaEnum.Caldera);
            }, ref passed, ref failed);

            RunTest("Emercar Great War uses Great War config", () =>
            {
                SeasonAreaRule rule = GetRule(AreaManager.AreaEnum.Emercar);
                SeasonRuleEntry entry = FindEntry(rule, CustomSeasons.GreatWar, false);
                Assert(entry != null, "Emercar Great War entry missing");
                Assert(entry.Config() == SeasonsConfigs.AddGreatWarToEnmerkarForest,
                    "Emercar Great War should use AddGreatWarToEnmerkarForest");
            }, ref passed, ref failed);

            RunTest("NewSirocco/Caldera Great War use Great War config", () =>
            {
                SeasonRuleEntry sirocco = FindEntry(GetRule(AreaManager.AreaEnum.NewSirocco), CustomSeasons.GreatWar, true);
                SeasonRuleEntry caldera = FindEntry(GetRule(AreaManager.AreaEnum.Caldera), CustomSeasons.GreatWar, false);
                Assert(sirocco.Config() == SeasonsConfigs.AddGreatWarToCaldera,
                    "NewSirocco Great War should use AddGreatWarToCaldera");
                Assert(caldera.Config() == SeasonsConfigs.AddGreatWarToCaldera,
                    "Caldera Great War should use AddGreatWarToCaldera");
            }, ref passed, ref failed);

            RunTest("SeasonAreaState clear resets captured state", () =>
            {
                SeasonAreaState state = new SeasonAreaState
                {
                    SeasonAreaID = 1,
                    CustomSeasonName = "test",
                    SeasonIndex = 3,
                    NextSeasonTime = new UnityEngine.Vector2(10, 20),
                    SnowQuantity = 1.5f,
                    HasCapturedState = true
                };

                state.Clear();

                Assert(state.CustomSeasonName == null, "CustomSeasonName should be cleared");
                Assert(state.SeasonIndex == -1, "SeasonIndex should be reset");
                Assert(state.NextSeasonTime == default, "NextSeasonTime should be reset");
                Assert(state.SnowQuantity == 0f, "SnowQuantity should be reset");
                Assert(!state.HasCapturedState, "HasCapturedState should be false");
            }, ref passed, ref failed);

            RunTest("Custom season names map to expected enums", () =>
            {
                Assert(CustomSeasonsHelper.SeasonsNames[CustomSeasons.Winter] == "GameSettings_Winter_Season", "Winter name mismatch");
                Assert(CustomSeasonsHelper.SeasonsNames[CustomSeasons.FoggySpirits] == "GameSettings_Foggy_Spirits_Season", "FoggySpirits name mismatch");
                Assert(CustomSeasonsHelper.SeasonsNames[CustomSeasons.GreatWar] == "GameSettings_Great_War_Season", "GreatWar name mismatch");
            }, ref passed, ref failed);

            RunTest("Town and city areas include Great War safe rule", () =>
            {
                foreach (AreaManager.AreaEnum area in AreasHelper.Towns)
                {
                    SeasonAreaRule rule = GetRule(area);
                    SeasonRuleEntry entry = FindEntry(rule, CustomSeasons.GreatWar, true);
                    Assert(entry != null, $"Missing Great War safe rule for town/city {area}");
                }
            }, ref passed, ref failed);

            RunTest("Great War defaults do not imply unrestricted town spawns", () =>
            {
                Assert(EnemiesConfigs.AllowEnemyScenariosInTowns != null, "AllowEnemyScenariosInTowns config missing");
                Assert(EnemyAmbushesConfigs.EnableEnemyAmbushes != null, "EnableEnemyAmbushes config missing");
                Assert(EnemyWarsConfigs.EnableEnemyWars != null, "EnableEnemyWars config missing");
            }, ref passed, ref failed);

            RunTest("Season name lookups are null-safe", () =>
            {
                Assert(SeasonsManager.GetCustomSeasonName(null) == null, "Null season should return null custom name");
                Assert(SeasonsManager.GetSeasonIndexByName(null) == -1, "Null season name should return -1");
                Assert(SeasonsManager.GetSeasonIndexByName(string.Empty) == -1, "Empty season name should return -1");
            }, ref passed, ref failed);

            RunTest("Synthetic season area keys for Caldera/NewSirocco are stable and distinct", () =>
            {
                int calderaKey = SeasonsManager.Debug_GetSeasonAreaKeyForArea(AreaManager.AreaEnum.Caldera);
                int siroccoKey = SeasonsManager.Debug_GetSeasonAreaKeyForArea(AreaManager.AreaEnum.NewSirocco);
                Assert(calderaKey < -1, "Caldera synthetic key should be negative");
                Assert(siroccoKey < -1, "NewSirocco synthetic key should be negative");
                Assert(calderaKey != siroccoKey, "Caldera and NewSirocco synthetic keys must differ");
                Assert(calderaKey == SeasonsManager.Debug_GetSeasonAreaKeyForArea(AreaManager.AreaEnum.Caldera), "Caldera key should be stable");
            }, ref passed, ref failed);

            OutwardGameSettings.LogMessage($"[SeasonsDebugTests] Passed: {passed}, Failed: {failed}");
            if (failed > 0)
                throw new Exception($"SeasonsDebugTests failed: {failed}");
        }

        private static void RequiredRule(AreaManager.AreaEnum area)
        {
            Assert(SeasonAreaRules.TryGetRule(area, out SeasonAreaRule rule), $"Missing rule for {area}");
            Assert(rule.Entries.Count > 0, $"No entries for {area}");
        }

        private static SeasonAreaRule GetRule(AreaManager.AreaEnum area)
        {
            RequiredRule(area);
            SeasonAreaRules.TryGetRule(area, out SeasonAreaRule rule);
            return rule;
        }

        private static SeasonRuleEntry FindEntry(SeasonAreaRule rule, CustomSeasons season, bool isSafe)
        {
            foreach (SeasonRuleEntry entry in rule.Entries)
            {
                if (entry.Season == season && entry.IsSafe == isSafe)
                    return entry;
            }
            return null;
        }

        private static void RunTest(string name, Action test, ref int passed, ref int failed)
        {
            try
            {
                test();
                passed++;
                OutwardGameSettings.LogMessage($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                failed++;
                OutwardGameSettings.LogMessage($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }
    }
}
#endif