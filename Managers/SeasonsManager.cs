using HarmonyLib;
using OutwardGameSettings.Events;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Logging;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Custom;
using OutwardGameSettings.Utility.Seasons.Fog;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    public class SeasonsManager
    {
        private static SeasonsManager _instance;
        // Canonical persistence key is vanilla EnvironmentConditions.SeasonAreaID.
        // NextSeasonTime (x/y game time) drives season progression/lerp; SeasonLerp is derived at runtime.
        private readonly Dictionary<int, SeasonAreaState> _areaStates = new Dictionary<int, SeasonAreaState>();
        private static Action _activeSeasonHourHandler;
        private string _loadedSeasonSaveCharacterUid;
        private bool _gameplayResumedHooked;
        private Coroutine _foggySpiritsFogScheduler;
        private object _foggySpiritsFogSchedulerToken;
        private readonly GameClockTickCounter _foggySpiritsFogClock = new GameClockTickCounter();
        private static readonly FieldInfo FirstSeasonUpdateField =
            AccessTools.Field(typeof(EnvironmentConditions), "m_firstSeasonUpdate");

        private SeasonsManager()
        {
        }

        public static SeasonsManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new SeasonsManager();

                return _instance;
            }
        }

        // Legacy flags kept for patch compatibility.
        public bool HasAddedSeasons = false;
        public bool HasAddedSeasonEffects = false;
        public int TempSeasonIndex = 0;
        public bool HasAddedTempSeasonIndex = true;

        public bool HasPendingSeasonRestore { get; private set; }

        public void Init()
        {
            SL.OnSceneLoaded += OnSceneLoaded;
            HookGameplayResumedFallback();
        }

        private void HookGameplayResumedFallback()
        {
            if (_gameplayResumedHooked)
                return;

            _gameplayResumedHooked = true;
            SL.OnGameplayResumedAfterLoading += OnGameplayResumedAfterLoading;
        }

        private void OnSceneLoaded()
        {
            Instance.HasAddedSeasons = false;
            Instance.HasAddedSeasonEffects = false;
            Instance.HasPendingSeasonRestore = false;
            // Interrupt (do not clear) so fog/snow can resume smoothly from the last displayed value.
            SeasonWeatherTransitionService.InterruptFogTransition();
            SeasonWeatherTransitionService.InterruptSnowTransition();
            StopFoggySpiritsFogScheduler();
            Instance.EnsureCustomSeasonsReady();
        }

        private void OnGameplayResumedAfterLoading()
        {
            Instance.EnsureCustomSeasonsReady();
        }

        public bool EnsureCustomSeasonsReady()
        {
            try
            {
                EnvironmentConditions env = EnvironmentConditions.Instance;
                if (env == null || env.Seasons == null || env.Seasons.Count == 0 || env.Seasons[0] == null)
                    return false;

                if (AreaManager.Instance?.CurrentArea == null)
                    return false;

                LoadCurrentSeasonStateIfNeeded();

                TryMarkPendingRestoreFromSavedState(env);

                AreaManager.AreaEnum currentAreaEnum = AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea);
                bool hasInsertableSeason = SeasonAreaRules.HasInsertableSeason(currentAreaEnum);
                if (!hasInsertableSeason)
                {
                    HasAddedSeasons = false;
                    HasAddedSeasonEffects = true;
                    HasPendingSeasonRestore = false;
                    return true;
                }

                if (HasAddedSeasons && HasAddedSeasonEffects && !HasPendingSeasonRestore && HasAddedTempSeasonIndex
                    && AreConfiguredSeasonsPresent(currentAreaEnum, env))
                {
                    return true;
                }

                if (!env.SeasonsEnabled)
                    env.SeasonsEnabled = true;

                TryAddSeasons();
                HasAddedSeasons = AreConfiguredSeasonsPresent(currentAreaEnum, env);

                if (HasPendingSeasonRestore || !HasAddedTempSeasonIndex)
                    RestoreSeasonStateForCurrentArea();

                EnsureSeasonEffectsSynced();

                // Ensure scheduler is running for Foggy Spirits even when effects were already synced.
                SeasonIdentityContext fogIdentity = SeasonIdentityResolver.Resolve(env);
                Season currentSeasonForFog = fogIdentity.EffectiveSeason ?? env.CurrentSeason;
                if (fogIdentity.IsCustomSeasonNamed(CustomSeasonRegistry.FoggySpirits.Name))
                {
                    if (_foggySpiritsFogScheduler == null && currentSeasonForFog != null)
                        StartFoggySpiritsFogScheduler(currentSeasonForFog);
                }

                bool ready = HasAddedSeasons;
                if (ready)
                {
                    CaptureCurrentSeasonState();
                    SaveCurrentSeasonState();
                }

#if DEBUG
                int dbgKey = GetSeasonAreaKey(env);
                OutwardGameSettings.LogMessage($"SeasonsManager@EnsureCustomSeasonsReady area={currentAreaEnum} seasonAreaId={env.SeasonAreaID} key={dbgKey} hasInsertable={hasInsertableSeason} seasonsReady={HasAddedSeasons} effectsReady={HasAddedSeasonEffects} pendingRestore={HasPendingSeasonRestore} tempIndex={TempSeasonIndex} hasTemp={HasAddedTempSeasonIndex} seasonCount={env.Seasons?.Count ?? 0} ready={ready}");
#endif
                return ready;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@EnsureCustomSeasonsReady failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static bool AreConfiguredSeasonsPresent(AreaManager.AreaEnum area, EnvironmentConditions env)
        {
            if (env?.Seasons == null)
                return false;

            if (!SeasonAreaRules.TryGetRule(area, out SeasonAreaRule rule))
                return true;

            foreach (SeasonRuleEntry entry in rule.Entries)
            {
                if (!entry.IsEnabled)
                    continue;

                if (entry.Season == null || string.IsNullOrEmpty(entry.Season.Name))
                    return false;

                if (GetSeasonIndexByName(entry.Season.Name) < 0)
                    return false;
            }

            return true;
        }

        private void EnsureSeasonEffectsSynced()
        {
            Season currentSeason = EnvironmentConditions.Instance?.CurrentSeason;
            if (currentSeason == null)
            {
                HasAddedSeasonEffects = false;
                return;
            }

            string customSeasonName = GetCustomSeasonName(currentSeason);
            if (string.IsNullOrEmpty(customSeasonName))
            {
                StopFoggySpiritsFogScheduler();
                HasAddedSeasonEffects = true;
                return;
            }

            if (!HasAddedSeasonEffects)
                AddHourEffectsToSeason();
        }

        public void AddHourEffectsToSeason()
        {
            Season currentSeason = EnvironmentConditions.Instance?.CurrentSeason;
            if (currentSeason == null)
                return;

            foreach (CustomSeasonDefinition definition in CustomSeasonRegistry.All)
            {
                if (!currentSeason.name.Equals(definition.Name, StringComparison.OrdinalIgnoreCase))
                    continue;

                TOD_Time time = TOD_Sky.Instance?.TODTime;
                if (time == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage("SeasonsManager@AddHourEffectsToSeason TODTime is missing! Cannot set season effects.");
#endif
                    return;
                }

                RemovePreviousSeasonEffects();
                BasicSeason basicSeason = definition.CreateBasicSeason();
                basicSeason.Season = currentSeason;
                if (basicSeason.OnHour != null)
                {
                    _activeSeasonHourHandler = basicSeason.OnHour;
                    time.OnHour += _activeSeasonHourHandler;
                }

                // Smooth weather transitions when entering a custom season.
                if (EnemyWaveManager.Instance != null)
                {
                    SeasonIdentityContext seasonIdentity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
                    Season effectiveSeason = seasonIdentity.EffectiveSeason ?? currentSeason;
                    bool isFoggySpirits = seasonIdentity.IsCustomSeasonNamed(CustomSeasonRegistry.FoggySpirits.Name)
                        || currentSeason.name.Equals(CustomSeasonRegistry.FoggySpirits.Name, StringComparison.OrdinalIgnoreCase);

                    if (isFoggySpirits)
                    {
                        // Resume existing fog target smoothly on scene load; scheduler handles buildup steps.
                        SeasonFogCycleState fogState = FoggySpiritsSeasonDefinition.Instance.GetFogCycleState();
                        if (fogState.LastTarget >= 0f || fogState.DisplayedDensity >= 0f || fogState.HasActiveTransition)
                        {
                            FoggySpiritsSeasonDefinition.Instance.ResumeFogTarget(effectiveSeason, "scene-resume");
                        }
                        else
                        {
                            SeasonWeatherTransitionService.StartFogTransition(
                                EnemyWaveManager.Instance,
                                () => SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance).EffectiveSeason ?? EnvironmentConditions.Instance?.CurrentSeason,
                                effectiveSeason.FogDensity,
                                new FogTransitionSettings
                                {
                                    DurationSeconds = 30f,
                                    UseSmoothStep = true
                                });
                        }

                        StartFoggySpiritsFogScheduler(effectiveSeason);
                    }
                    else
                    {
                        StopFoggySpiritsFogScheduler();
                        SeasonWeatherTransitionService.StartFogTransition(
                            EnemyWaveManager.Instance,
                            () => SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance).EffectiveSeason ?? EnvironmentConditions.Instance?.CurrentSeason,
                            effectiveSeason.FogDensity,
                            new FogTransitionSettings
                            {
                                DurationSeconds = 30f,
                                UseSmoothStep = true
                            });
                    }

                    float targetSnow = effectiveSeason.SnowEnabled
                        ? (EnvironmentConditions.Instance?.MinMaxSnowQuantity.x ?? 2.5f)
                        : 0f;
                    SeasonWeatherTransitionService.StartSnowTransition(
                        EnemyWaveManager.Instance,
                        targetSnow,
                        new SnowTransitionSettings
                        {
                            DurationSeconds = 30f,
                            UseSmoothStep = true
                        });
                }

                HasAddedSeasonEffects = true;
                return;
            }
        }

        public static void RemovePreviousSeasonEffects()
        {
            TOD_Time time = TOD_Sky.Instance?.TODTime;
            if (time == null)
                return;

            if (_activeSeasonHourHandler != null)
            {
                time.OnHour -= _activeSeasonHourHandler;
                _activeSeasonHourHandler = null;
            }
        }

        public static bool HasInsertableSeason()
        {
            if (AreaManager.Instance?.CurrentArea == null)
                return false;

            AreaManager.AreaEnum currentAreaEnum = AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea);
            return SeasonAreaRules.HasInsertableSeason(currentAreaEnum);
        }

        public static bool TryAddSeasons()
        {
            if (AreaManager.Instance?.CurrentArea == null || EnvironmentConditions.Instance == null)
                return false;

            AreaManager.AreaEnum currentAreaEnum = AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea);
            if (!SeasonAreaRules.TryGetRule(currentAreaEnum, out SeasonAreaRule rule))
                return Instance.RestoreSeasonStateForCurrentArea();

            bool addedSeasons = false;
            foreach (SeasonRuleEntry entry in rule.Entries)
            {
                if (TryAddSeason(out _, entry.IsEnabled, entry.IsSafe, entry.Season, entry.InsertIndex))
                    addedSeasons = true;
            }

            if (!Instance.HasPendingSeasonRestore)
                NormalizeManagedSeasonOrder(EnvironmentConditions.Instance, currentAreaEnum);

            Instance.RestoreSeasonStateForCurrentArea();
            return addedSeasons;
        }

        private static void NormalizeManagedSeasonOrder(EnvironmentConditions env, AreaManager.AreaEnum currentAreaEnum)
        {
            try
            {
                if (env?.Seasons == null || env.Seasons.Count < 2)
                    return;
                if (!SeasonAreaRules.TryGetRule(currentAreaEnum, out SeasonAreaRule rule))
                    return;

                var seasons = env.Seasons;
                Season current = null;
                int currentId = env.CurrentSeasonIndex;
                if (currentId >= 0 && currentId < seasons.Count)
                    current = seasons[currentId];

                List<Season> vanillaOrOther = new List<Season>();
                List<Season> custom = new List<Season>();
                for (int i = 0; i < seasons.Count; i++)
                {
                    Season s = seasons[i];
                    if (s == null)
                        continue;
                    string customName = GetCustomSeasonName(s);
                    if (string.IsNullOrEmpty(customName))
                        vanillaOrOther.Add(s);
                    else
                        custom.Add(s);
                }

                if (custom.Count == 0)
                    return;

                // Desired default order: non-custom seasons first (preserve relative order), then custom seasons in rule order.
                List<Season> desired = new List<Season>();
                desired.AddRange(vanillaOrOther);

                HashSet<string> addedCustomNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (SeasonRuleEntry entry in rule.Entries)
                {
                    if (!entry.IsEnabled || entry.Season == null || string.IsNullOrEmpty(entry.Season.Name))
                        continue;
                    string customName = entry.Season.Name;
                    Season customSeason = FindSeasonByName(seasons, customName);
                    if (customSeason != null && addedCustomNames.Add(customName))
                        desired.Add(customSeason);
                }
                // Any remaining custom seasons not in rule list keep relative order at end.
                for (int i = 0; i < custom.Count; i++)
                {
                    string name = GetCustomSeasonName(custom[i]);
                    if (!string.IsNullOrEmpty(name) && addedCustomNames.Add(name))
                        desired.Add(custom[i]);
                }

                if (desired.Count != seasons.Count)
                    return; // ambiguous (null slots/unknowns) - don't risk it

                bool same = true;
                for (int i = 0; i < desired.Count; i++)
                {
                    if (!ReferenceEquals(seasons[i], desired[i]))
                    {
                        same = false;
                        break;
                    }
                }
                if (same)
                    return;

                seasons.Clear();
                seasons.AddRange(desired);

                if (current != null)
                {
                    int newIndex = IndexOfReference(seasons, current);
                    if (newIndex >= 0)
                        env.CurrentSeasonIndex = newIndex;
                }

                int key = GetSeasonAreaKey(env);
                if (key != -1 && Instance._areaStates.TryGetValue(key, out SeasonAreaState state) && state != null && state.HasCapturedState)
                {
                    if (!string.IsNullOrEmpty(state.CustomSeasonName))
                    {
                        int idx = GetSeasonIndexByName(state.CustomSeasonName);
                        if (idx >= 0)
                            state.SeasonIndex = idx;
                    }
                    else if (state.SeasonIndex >= 0 && state.SeasonIndex < desired.Count)
                    {
                        // Old index pointed to a season object that moved; best-effort remap by current object is already done.
                        // Leave name-less vanilla index as current env index after remap.
                        state.SeasonIndex = env.CurrentSeasonIndex;
                    }
                }
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@NormalizeManagedSeasonOrder normalized area={currentAreaEnum} count={seasons.Count} currentIndex={env.CurrentSeasonIndex}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@NormalizeManagedSeasonOrder failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static Season FindSeasonByName(List<Season> seasons, string name)
        {
            if (seasons == null || string.IsNullOrEmpty(name))
                return null;
            for (int i = 0; i < seasons.Count; i++)
            {
                Season s = seasons[i];
                if (s != null && s.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return s;
            }
            return null;
        }

        private static int IndexOfReference(List<Season> seasons, Season season)
        {
            if (seasons == null || season == null)
                return -1;
            for (int i = 0; i < seasons.Count; i++)
            {
                if (ReferenceEquals(seasons[i], season))
                    return i;
            }
            return -1;
        }

        public static bool TryAddSeason(out BasicSeason retrievedSeason, bool configValue = true, bool isSafe = false, CustomSeasonDefinition definition = null, int? insertIndex = null)
        {
            retrievedSeason = null;

            if (!configValue || EnvironmentConditions.Instance == null || definition == null)
                return false;

            string canonicalName = definition.Name;
            int existingIndex = GetSeasonIndexByName(canonicalName);
            if (existingIndex >= 0)
            {
                Season existingSeason = EnvironmentConditions.Instance.Seasons[existingIndex];
                if (existingSeason != null)
                    retrievedSeason = ResolveBasicSeasonForExisting(definition, existingSeason, isSafe);
                return false;
            }

            BasicSeason built = definition.CreateBasicSeason();
            if (built?.Season == null)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason Retrieved null season for {definition.Id}.");
#endif
                return false;
            }

            if (isSafe)
            {
                MakeSeasonSafe(built.Season);
                built.IsSafe = true;
            }

            Season seasonToAdd = built.Season;
            retrievedSeason = built;

            if (GetSeasonIndexByName(canonicalName) >= 0)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason skipped duplicate by name '{canonicalName}'.");
#endif
                return false;
            }

            int targetIndex = ResolveSeasonInsertIndex(insertIndex);
            if (targetIndex >= 0 && targetIndex < EnvironmentConditions.Instance.Seasons.Count)
            {
                EnvironmentConditions.Instance.Seasons[targetIndex] = seasonToAdd;
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason placed season='{canonicalName}' index={targetIndex} isSafe={isSafe} (requested={insertIndex?.ToString() ?? "append"}).");
#endif
            }
            else
            {
                EnvironmentConditions.Instance.Seasons.Add(seasonToAdd);
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason appended season='{canonicalName}' index={EnvironmentConditions.Instance.Seasons.Count - 1} isSafe={isSafe} (requested={insertIndex?.ToString() ?? "append"}).");
#endif
            }

            ParentSeason(seasonToAdd);
            EnsureSnowEffects(seasonToAdd);

            if (WeatherManagerNew.Instance != null)
                WeatherManagerNew.Instance.HasPrecipitation = true;

            return true;
        }

        private static BasicSeason ResolveBasicSeasonForExisting(CustomSeasonDefinition definition, Season existingSeason, bool isSafe)
        {
            BasicSeason basicSeason = definition.CreateBasicSeason();
            basicSeason.Season = existingSeason;
            basicSeason.IsSafe = isSafe;
            if (isSafe)
                MakeSeasonSafe(existingSeason);
            return basicSeason;
        }

        private static void MakeSeasonSafe(Season originalSeason)
        {
            if (originalSeason == null)
                return;

            originalSeason.MaxNightTemperature = TemperatureSteps.Neutral;
            originalSeason.MinNightTemperature = TemperatureSteps.Neutral;
            originalSeason.MaxDayTemperature = TemperatureSteps.Neutral;
            originalSeason.MinDayTemperature = TemperatureSteps.Neutral;
        }

        public void CaptureCurrentSeasonState()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return;

            int key = GetSeasonAreaKey(env);
            if (key == -1)
                return;

            SeasonAreaState state = GetOrCreateState(key);
            string currentCustomName = GetCustomSeasonName(env.CurrentSeason);
            bool customUnresolved = !string.IsNullOrEmpty(state.CustomSeasonName) && GetSeasonIndexByName(state.CustomSeasonName) < 0;
            bool customMismatch = !string.IsNullOrEmpty(state.CustomSeasonName)
                && !string.Equals(state.CustomSeasonName, currentCustomName, StringComparison.OrdinalIgnoreCase);
            bool runtimeLooksReset = customMismatch && string.IsNullOrEmpty(currentCustomName);
            bool preservePendingCustom = HasPendingSeasonRestore || customUnresolved || (runtimeLooksReset && env.SeasonAreaID < 0);

            state.SeasonAreaID = key;
            state.SnowQuantity = env.SnowQuantity;

            if (preservePendingCustom)
            {
                // Preserve saved custom identity/timing when restore is pending, custom season is unresolved,
                // or runtime was reset away from the saved custom season (common in SeasonAreaID<0 areas).
                state.HasCapturedState = state.HasCapturedState || !string.IsNullOrEmpty(state.CustomSeasonName) || state.NextSeasonTime.y != 0f;
                if (runtimeLooksReset)
                    HasPendingSeasonRestore = true;
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@CaptureCurrentSeasonState preserved pending custom key={key} areaId={env.SeasonAreaID} savedCustom='{state.CustomSeasonName}' savedIndex={state.SeasonIndex} runtimeIndex={env.CurrentSeasonIndex} runtimeCustom='{currentCustomName}' runtimeNext=({env.NextSeasonTime.x},{env.NextSeasonTime.y}) pending={HasPendingSeasonRestore} unresolved={customUnresolved} reset={runtimeLooksReset}");
#endif
                return;
            }

            state.SeasonIndex = env.CurrentSeasonIndex;
            state.NextSeasonTime = env.NextSeasonTime;
            state.CustomSeasonName = GetCustomSeasonName(env.CurrentSeason);
            state.HasCapturedState = true;
        }

        public void CaptureVanillaSeasonData(WorldSave worldSave)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return;

            if (env.SeasonAreaID < 0)
            {
                CaptureCurrentSeasonState();
                return;
            }

            if (worldSave?.SeasonAreaData == null)
                return;

            int areaId = env.SeasonAreaID;
            if (worldSave.SeasonAreaData.Length < areaId + 1)
                return;

            SeasonAreaData data = worldSave.SeasonAreaData[areaId];
            if (data == null)
                return;

            SeasonAreaState state = GetOrCreateState(areaId);
            bool hasCustomState = state.HasCapturedState && !string.IsNullOrEmpty(state.CustomSeasonName);
            bool pointsToCustomIndex = data.SeasonID >= 0 && (env.Seasons == null || data.SeasonID >= env.Seasons.Count);

            state.SeasonAreaID = areaId;
            if (!hasCustomState)
            {
                state.SeasonIndex = data.SeasonID;
                state.NextSeasonTime = data.NextSeasonTime;
                state.SnowQuantity = data.SnowQuantity;
                state.HasCapturedState = true;
                if (!pointsToCustomIndex)
                    state.CustomSeasonName = null;
            }
            else
            {
                // Preserve XML/custom timing; vanilla save may not know custom season name.
                state.HasCapturedState = true;
            }

            // If saved index points outside current vanilla list, it is likely a custom season.
            // Keep pending restore so we reapply after custom seasons are injected.
            if (pointsToCustomIndex)
            {
                TempSeasonIndex = data.SeasonID;
                HasAddedTempSeasonIndex = false;
                HasPendingSeasonRestore = true;
                if (!hasCustomState)
                    state.SeasonIndex = data.SeasonID;
            }
        }

        public void MarkPendingRestore(int seasonIndex)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return;

            TempSeasonIndex = seasonIndex;
            HasAddedTempSeasonIndex = false;
            HasPendingSeasonRestore = true;

            int key = GetSeasonAreaKey(env);
            if (key == -1)
                return;

            SeasonAreaState state = GetOrCreateState(key);
            state.SeasonAreaID = key;
            state.SeasonIndex = seasonIndex;
            state.NextSeasonTime = env.NextSeasonTime;
            state.SnowQuantity = env.SnowQuantity;
            state.HasCapturedState = true;
            if (!string.IsNullOrEmpty(state.CustomSeasonName))
                return;

            state.CustomSeasonName = null;
        }

        private void TryMarkPendingRestoreFromSavedState(EnvironmentConditions env)
        {
            try
            {
                if (env == null || HasPendingSeasonRestore)
                    return;

                int key = GetSeasonAreaKey(env);
                if (key == -1 || !_areaStates.TryGetValue(key, out SeasonAreaState state) || state == null || !state.HasCapturedState)
                    return;

                string currentCustomName = GetCustomSeasonName(env.CurrentSeason);
                bool customUnresolved = !string.IsNullOrEmpty(state.CustomSeasonName) && GetSeasonIndexByName(state.CustomSeasonName) < 0;
                bool runtimeLooksReset = !string.IsNullOrEmpty(state.CustomSeasonName)
                    && !string.Equals(state.CustomSeasonName, currentCustomName, StringComparison.OrdinalIgnoreCase)
                    && string.IsNullOrEmpty(currentCustomName)
                    && env.SeasonAreaID < 0;

                if (customUnresolved || runtimeLooksReset)
                {
                    HasPendingSeasonRestore = true;
                    HasAddedTempSeasonIndex = false;
                    if (state.SeasonIndex >= 0)
                        TempSeasonIndex = state.SeasonIndex;
#if DEBUG
                    OutwardGameSettings.LogMessage($"SeasonsManager@TryMarkPendingRestoreFromSavedState key={key} areaId={env.SeasonAreaID} savedCustom='{state.CustomSeasonName}' runtimeIndex={env.CurrentSeasonIndex} runtimeCustom='{currentCustomName}' unresolved={customUnresolved} reset={runtimeLooksReset}");
#endif
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SeasonsManager@TryMarkPendingRestoreFromSavedState");
            }
        }

        public bool RestoreSeasonStateForCurrentArea()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return false;

            LoadCurrentSeasonStateIfNeeded();

            int key = GetSeasonAreaKey(env);
            if (key == -1)
                return false;

            _areaStates.TryGetValue(key, out SeasonAreaState state);

            if (!HasAddedTempSeasonIndex)
            {
                bool appliedRequested = ApplySeasonIndex(TempSeasonIndex);
                if (state != null && state.HasCapturedState)
                {
                    if (SeasonTimingService.HasValidWindow(state.NextSeasonTime))
                        env.NextSeasonTime = state.NextSeasonTime;
                    env.SnowQuantity = state.SnowQuantity;
                }

                if (appliedRequested || TempSeasonIndex < 0)
                {
                    HasAddedTempSeasonIndex = true;
                    HasPendingSeasonRestore = false;
                    EnsureSeasonTimingReady(env, state);
                    CaptureCurrentSeasonState();
                    return true;
                }

                // Requested custom season index is not yet available (e.g. custom seasons not inserted).
                // Keep pending restore so EnsureCustomSeasonsReady can retry after seasons are added.
                HasAddedTempSeasonIndex = false;
                HasPendingSeasonRestore = true;
                SuppressFirstSeasonUpdate(env);
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@RestoreSeasonStateForCurrentArea deferred pending restore key={key} areaId={env.SeasonAreaID} tempIndex={TempSeasonIndex} seasonCount={env.Seasons?.Count ?? 0}");
#endif
                return false;
            }

            if (state == null || !state.HasCapturedState)
            {
                EnsureSeasonTimingReady(env, state);
                return false;
            }

            bool restored = false;
            if (!string.IsNullOrEmpty(state.CustomSeasonName))
            {
                int idx = GetSeasonIndexByName(state.CustomSeasonName);
                if (idx >= 0)
                {
                    SetCurrentSeasonIndexWithEvents(env, idx, "RestoreSeasonStateForCurrentArea.Custom");
                    restored = true;
                }
            }
            else if (state.SeasonIndex >= 0 && state.SeasonIndex < env.Seasons.Count)
            {
                SetCurrentSeasonIndexWithEvents(env, state.SeasonIndex, "RestoreSeasonStateForCurrentArea");
                restored = true;
            }

            if (SeasonTimingService.HasValidWindow(state.NextSeasonTime))
            {
                env.NextSeasonTime = state.NextSeasonTime;
                restored = true;
            }

            env.SnowQuantity = state.SnowQuantity;

            bool customSeasonUnresolved = SeasonTimingService.IsUnresolvedCustomRestore(state);
            HasPendingSeasonRestore = customSeasonUnresolved;
            if (!customSeasonUnresolved)
                HasAddedTempSeasonIndex = true;

#if DEBUG
            if (customSeasonUnresolved)
                OutwardGameSettings.LogMessage($"SeasonsManager@RestoreSeasonStateForCurrentArea custom season unresolved key={key} areaId={env.SeasonAreaID} custom='{state.CustomSeasonName}' runtimeIndex={env.CurrentSeasonIndex} seasonCount={env.Seasons?.Count ?? 0}");
#endif

            EnsureSeasonTimingReady(env, state);

            if (restored)
                CaptureCurrentSeasonState();

            return restored;
        }

        public bool TryApplyPendingRestore()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return false;

            int key = GetSeasonAreaKey(env);
            if (key == -1)
                return false;

            LoadCurrentSeasonStateIfNeeded();

            if (!_areaStates.TryGetValue(key, out SeasonAreaState state) || !state.HasCapturedState)
                return false;

            bool unresolvedCustomRestore = SeasonTimingService.IsUnresolvedCustomRestore(state);
            bool resolvedCustomSeason = !unresolvedCustomRestore;

            if (!string.IsNullOrEmpty(state.CustomSeasonName))
            {
                int idx = GetSeasonIndexByName(state.CustomSeasonName);
                if (idx >= 0)
                {
                    SetCurrentSeasonIndexWithEvents(env, idx, "TryApplyPendingRestore.Custom");
                    resolvedCustomSeason = true;
                }
            }
            else if (state.SeasonIndex >= 0 && state.SeasonIndex < env.Seasons.Count)
            {
                SetCurrentSeasonIndexWithEvents(env, state.SeasonIndex, "TryApplyPendingRestore");
            }

            bool appliedTiming = false;
            if (SeasonTimingService.HasValidWindow(state.NextSeasonTime))
            {
                env.NextSeasonTime = state.NextSeasonTime;
                appliedTiming = true;
            }

            env.SnowQuantity = state.SnowQuantity;

            if (unresolvedCustomRestore)
            {
                HasPendingSeasonRestore = true;
                HasAddedTempSeasonIndex = false;
                SuppressFirstSeasonUpdate(env);
                CaptureCurrentSeasonState();
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryApplyPendingRestore deferred unresolved custom restore key={key} areaId={env.SeasonAreaID} custom='{state.CustomSeasonName}' seasonCount={env.Seasons?.Count ?? 0}");
#endif
                return true;
            }

            bool initializedTiming = false;
            if (!appliedTiming)
                initializedTiming = SeasonTimingService.TryInitializeWindow(env);

            if (appliedTiming || initializedTiming || resolvedCustomSeason)
                CaptureCurrentSeasonState();

            if (resolvedCustomSeason)
            {
                HasPendingSeasonRestore = false;
                HasAddedTempSeasonIndex = true;
            }

            if (SeasonTimingService.HasValidWindow(env) || unresolvedCustomRestore)
                SuppressFirstSeasonUpdate(env);

            return appliedTiming || initializedTiming;
        }

        public void SaveCurrentSeasonState()
        {
            PathsManager.TryGetLocalCharacterUID(out string characterUID);
            SaveSeasonStateForCharacter(characterUID);
        }

        public void SaveSeasonStateForCharacter(string characterUID)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUID))
                    return;

                LoadSeasonStateForCharacter(characterUID);

                SeasonSaveData data = new SeasonSaveData();
                foreach (KeyValuePair<int, SeasonAreaState> pair in _areaStates)
                {
                    SeasonAreaState state = pair.Value;
                    if (state == null || !state.HasCapturedState)
                        continue;

                    data.Areas.Add(new SeasonAreaSaveEntry
                    {
                        SeasonAreaID = state.SeasonAreaID,
                        CustomSeasonName = state.CustomSeasonName,
                        SeasonIndex = state.SeasonIndex,
                        NextSeasonTimeX = state.NextSeasonTime.x,
                        NextSeasonTimeY = state.NextSeasonTime.y,
                        SnowQuantity = state.SnowQuantity,
                        HasCapturedState = state.HasCapturedState
                    });
                }

                DataSerializer.Instance.SaveCharacterSeasons(characterUID, data);
                _loadedSeasonSaveCharacterUid = characterUID;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@SaveSeasonStateForCharacter failed uid='{characterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public void LoadCurrentSeasonStateIfNeeded()
        {
            PathsManager.TryGetLocalCharacterUID(out string characterUID);
            LoadSeasonStateForCharacter(characterUID);
        }

        public void LoadSeasonStateForCharacter(string characterUID)
        {
            try
            {
                if (string.IsNullOrEmpty(characterUID))
                    return;

                if (string.Equals(_loadedSeasonSaveCharacterUid, characterUID, StringComparison.OrdinalIgnoreCase))
                    return;

                _loadedSeasonSaveCharacterUid = characterUID;
                SeasonSaveData data = DataSerializer.Instance.LoadCharacterSeasons(characterUID);
                if (data?.Areas == null)
                    return;

                foreach (SeasonAreaSaveEntry entry in data.Areas)
                {
                    try
                    {
                        if (entry == null || entry.SeasonAreaID == -1)
                            continue;

                        SeasonAreaState state = GetOrCreateState(entry.SeasonAreaID);
                        state.SeasonAreaID = entry.SeasonAreaID;
                        state.CustomSeasonName = entry.CustomSeasonName;
                        state.SeasonIndex = entry.SeasonIndex;
                        state.NextSeasonTime = new Vector2(entry.NextSeasonTimeX, entry.NextSeasonTimeY);
                        state.SnowQuantity = entry.SnowQuantity;
                        state.HasCapturedState = entry.HasCapturedState;
#if DEBUG
                        OutwardGameSettings.LogMessage($"SeasonsManager@LoadSeasonStateForCharacter uid='{characterUID}' area={entry.SeasonAreaID} custom='{entry.CustomSeasonName}' index={entry.SeasonIndex} next=({entry.NextSeasonTimeX},{entry.NextSeasonTimeY}) snow={entry.SnowQuantity}");
#endif
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"SeasonsManager@LoadSeasonStateForCharacter failed entry uid='{characterUID}' area={entry?.SeasonAreaID}: {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@LoadSeasonStateForCharacter failed uid='{characterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static string GetCustomSeasonName(Season season)
        {
            if (season == null)
                return null;

            foreach (CustomSeasonDefinition definition in CustomSeasonRegistry.All)
            {
                if (season.name.Equals(definition.Name, StringComparison.OrdinalIgnoreCase))
                    return definition.Name;
            }

            return null;
        }

        public static int GetSeasonIndexByName(string seasonName)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env?.Seasons == null || string.IsNullOrEmpty(seasonName))
                return -1;

            for (int i = 0; i < env.Seasons.Count; i++)
            {
                Season season = env.Seasons[i];
                if (season != null && season.name.Equals(seasonName, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        private static void SuppressFirstSeasonUpdate(EnvironmentConditions env)
        {
            try
            {
                if (env != null && FirstSeasonUpdateField != null)
                    FirstSeasonUpdateField.SetValue(env, false);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SeasonsManager@SuppressFirstSeasonUpdate");
            }
        }

        /// <summary>
        /// Ensures the current area has a valid season window. Self-heals broken 0,0 states by
        /// initializing timing (vanilla-equivalent) when seasons are ready and no unresolved custom
        /// restore is pending. Keeps suppression only when timing is valid or unresolved custom
        /// restore must be protected.
        /// </summary>
        public bool IsCurrentAreaManaged(EnvironmentConditions env = null, SeasonAreaState state = null)
        {
            try
            {
                env = env ?? EnvironmentConditions.Instance;
                if (env == null)
                    return false;

                if (AreaManager.Instance?.CurrentArea != null)
                {
                    AreaManager.AreaEnum currentAreaEnum = AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea);
                    if (SeasonAreaRules.HasInsertableSeason(currentAreaEnum))
                        return true;
                }

                int key = GetSeasonAreaKey(env);
                if (state == null && key != -1)
                    _areaStates.TryGetValue(key, out state);

                if (SeasonTimingService.IsUnresolvedCustomRestore(state))
                    return true;

                if (state != null && state.HasCapturedState && !string.IsNullOrEmpty(state.CustomSeasonName))
                    return true;

                if (HasPendingSeasonRestore)
                    return true;

                return false;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SeasonsManager@IsCurrentAreaManaged");
                return false;
            }
        }

        public bool EnsureSeasonTimingReady(EnvironmentConditions env = null, SeasonAreaState state = null)
        {
            try
            {
                env = env ?? EnvironmentConditions.Instance;
                if (env == null)
                    return false;

                int key = GetSeasonAreaKey(env);
                if (state == null && key != -1)
                    _areaStates.TryGetValue(key, out state);

                if (!IsCurrentAreaManaged(env, state))
                    return false;

                if (SeasonTimingService.IsUnresolvedCustomRestore(state))
                {
                    SuppressFirstSeasonUpdate(env);
                    return false;
                }

                if (SeasonTimingService.HasValidWindow(env))
                {
                    SuppressFirstSeasonUpdate(env);
                    return false;
                }

                bool initialized = SeasonTimingService.TryInitializeWindow(env);
                if (initialized)
                {
                    SuppressFirstSeasonUpdate(env);
                    CaptureCurrentSeasonState();
                    SaveCurrentSeasonState();
                    return true;
                }

                // No valid window yet (not ready to initialize). Do not force-suppress here:
                // vanilla/other paths may still initialize when safe.
                return false;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@EnsureSeasonTimingReady failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        public bool EnsureSeasonRollover(EnvironmentConditions env = null)
        {
            try
            {
                env = env ?? EnvironmentConditions.Instance;
                if (env == null)
                    return false;

                int key = GetSeasonAreaKey(env);
                SeasonAreaState state = null;
                if (key != -1)
                    _areaStates.TryGetValue(key, out state);

                if (!IsCurrentAreaManaged(env, state))
                    return false;

                if (SeasonTimingService.IsUnresolvedCustomRestore(state))
                {
                    SuppressFirstSeasonUpdate(env);
                    return false;
                }

                if (!SeasonTimingService.TryRollOver(env))
                    return false;

                HasAddedSeasonEffects = false;
                EnsureSeasonEffectsSynced();
                SuppressFirstSeasonUpdate(env);
                env.OnSeasonChange?.Invoke();
                CaptureCurrentSeasonState();
                SaveCurrentSeasonState();
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@EnsureSeasonRollover failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private bool ApplySeasonIndex(int seasonIndex)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return false;

            if (seasonIndex >= 0 && seasonIndex < env.Seasons.Count)
            {
                SetCurrentSeasonIndexWithEvents(env, seasonIndex, "ApplySeasonIndex");
                return true;
            }

            int fallback = GetNotNullSeasonID();
            if (fallback >= 0)
            {
                SetCurrentSeasonIndexWithEvents(env, fallback, "ApplySeasonIndexFallback");
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@ApplySeasonIndex fallback requested={seasonIndex} applied={fallback} count={env.Seasons.Count}");
#endif
            }
            return false;
        }

        private void SetCurrentSeasonIndexWithEvents(EnvironmentConditions env, int newIndex, string reason)
        {
            if (env == null)
                return;

            int previousIndex = env.CurrentSeasonIndex;
            Season previousSeason = (env.Seasons != null && previousIndex >= 0 && previousIndex < env.Seasons.Count) ? env.Seasons[previousIndex] : null;
            Season newSeason = (env.Seasons != null && newIndex >= 0 && newIndex < env.Seasons.Count) ? env.Seasons[newIndex] : null;
            string previousCustom = GetCustomSeasonName(previousSeason);
            string newCustom = GetCustomSeasonName(newSeason);

            bool customStart = !string.IsNullOrEmpty(newCustom) && (previousIndex != newIndex || !string.Equals(previousCustom, newCustom, StringComparison.OrdinalIgnoreCase));
            if (customStart)
            {
                EventBusPublisher.SendCustomSeasonStartBegin(GetSeasonAreaKey(env), previousIndex, previousSeason?.name, previousCustom, newIndex, newSeason?.name, newCustom, reason);
            }

            env.CurrentSeasonIndex = newIndex;

            if (customStart)
            {
                EventBusPublisher.SendCustomSeasonStartEnd(GetSeasonAreaKey(env), previousIndex, previousSeason?.name, previousCustom, newIndex, newSeason?.name, newCustom, reason);
            }
        }

        private static int ResolveSeasonInsertIndex(int? requestedIndex)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env?.Seasons == null)
                return -1;

            // Default: append to end. Never fill leading/middle null slots implicitly,
            // because that can place custom seasons before vanilla seasons.
            if (!requestedIndex.HasValue)
                return -1;

            int index = requestedIndex.Value;
            if (index < 0 || index >= env.Seasons.Count)
                return -1;

            // Safe replacement of an explicit null slot only.
            if (env.Seasons[index] == null)
                return index;

#if DEBUG
            OutwardGameSettings.LogMessage($"SeasonsManager@ResolveSeasonInsertIndex requested index {index} is occupied; falling back to append.");
#endif
            return -1;
        }

        private static int GetNotNullSeasonID()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env?.Seasons == null)
                return -1;

            for (int i = 0; i < env.Seasons.Count; i++)
            {
                if (env.Seasons[i] != null)
                    return i;
            }

            return -1;
        }

        private static int GetSeasonAreaKey(EnvironmentConditions env)
        {
            if (env == null)
                return -1;

            if (env.SeasonAreaID >= 0)
                return env.SeasonAreaID;

            try
            {
                AreaManager areaManager = AreaManager.Instance;
                if (areaManager?.CurrentArea != null)
                {
                    AreaManager.AreaEnum areaEnum = AreasHelper.GetAreaEnumFromArea(areaManager.CurrentArea);
                    if (areaEnum != (AreaManager.AreaEnum)(-1))
                        return -10000 - (int)areaEnum;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SeasonsManager@GetSeasonAreaKey");
            }

            return -1;
        }

#if DEBUG
        internal static int Debug_GetSeasonAreaKeyForArea(AreaManager.AreaEnum areaEnum)
        {
            if (areaEnum == (AreaManager.AreaEnum)(-1))
                return -1;
            return -10000 - (int)areaEnum;
        }
#endif

        private SeasonAreaState GetOrCreateState(int seasonAreaID)
        {
            if (!_areaStates.TryGetValue(seasonAreaID, out SeasonAreaState state))
            {
                state = new SeasonAreaState { SeasonAreaID = seasonAreaID };
                _areaStates[seasonAreaID] = state;
            }

            return state;
        }

        private static void ParentSeason(Season season)
        {
            if (season == null || EnvironmentConditions.Instance == null)
                return;

            if (EnvironmentConditions.Instance.Seasons.Count > 0 && EnvironmentConditions.Instance.Seasons[0] != null)
            {
                season.transform.SetParent(EnvironmentConditions.Instance.Seasons[0].transform.parent);
                return;
            }

            var go = new GameObject("Seasons");
            go.transform.SetParent(EnvironmentConditions.Instance.transform);
            season.transform.SetParent(go.transform);
        }

        private static void EnsureSnowEffects(Season season)
        {
            if (season == null || WeatherManagerNew.Instance == null)
                return;

            WeatherFollowCharacter[] snowEffects = WeatherManagerNew.Instance.SnowEffects;
            if (snowEffects == null || snowEffects.Length == 0 || !season.SnowEnabled)
                return;

            for (int i = 0; i < snowEffects.Length; i++)
            {
                WeatherFollowCharacter snowEffect = snowEffects[i];
                if (snowEffect == null || FI_FollowCharacter.GetValue(snowEffect) != null)
                    continue;

                Character character = i == 0
                    ? CharacterManager.Instance?.GetFirstLocalCharacter()
                    : CharacterManager.Instance?.GetSecondLocalCharacter();

                if (character != null)
                    FI_FollowCharacter.SetValue(snowEffect, character);
            }

            // Caldera fix
            if (season.SnowingEnabled && EnvironmentConditions.Instance != null)
                EnvironmentConditions.Instance.SnowingQuantity = 0.25f;
        }

        public void RequestFoggySpiritsFogReapply()
        {
            try
            {
                SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(EnvironmentConditions.Instance);
                Season season = identity.EffectiveSeason ?? EnvironmentConditions.Instance?.CurrentSeason;
                if (season == null)
                    return;
                if (!identity.IsCustomSeasonNamed(CustomSeasonRegistry.FoggySpirits.Name))
                    return;

                FoggySpiritsSeasonDefinition.Instance.ReapplyFogTarget(season, "config");
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"SeasonsManager@RequestFoggySpiritsFogReapply failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private void StartFoggySpiritsFogScheduler(Season season)
        {
            StopFoggySpiritsFogScheduler();

            if (EnemyWaveManager.Instance == null || season == null)
                return;

            _foggySpiritsFogClock.Reset();
            object token = new object();
            _foggySpiritsFogSchedulerToken = token;
            _foggySpiritsFogScheduler = EnemyWaveManager.Instance.StartCoroutine(FoggySpiritsFogSchedulerRoutine(token));
#if DEBUG
            OutwardGameSettings.LogMessage("SeasonsManager@StartFoggySpiritsFogScheduler started.");
#endif
        }

        private void StopFoggySpiritsFogScheduler()
        {
            try
            {
                if (EnemyWaveManager.Instance != null && _foggySpiritsFogScheduler != null)
                    EnemyWaveManager.Instance.StopCoroutine(_foggySpiritsFogScheduler);
            }
            catch
            {
            }
            finally
            {
                _foggySpiritsFogScheduler = null;
                _foggySpiritsFogSchedulerToken = null;
                _foggySpiritsFogClock.Reset();
            }
        }

        private IEnumerator FoggySpiritsFogSchedulerRoutine(object token)
        {
            while (ReferenceEquals(_foggySpiritsFogSchedulerToken, token))
            {
                yield return new WaitForSeconds(1f);
                ProcessFoggySpiritsFogTick("watchdog");
            }
        }

        /// <summary>
        /// Processes Foggy Spirits fog progression from observed game-clock ticks.
        /// This is event-driven (TOD hour/minute changes) and also polled by watchdog to catch
        /// direct debug/cheat time sets and sleep/time jumps.
        /// </summary>
        internal void ProcessFoggySpiritsFogTick(string reason)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            SeasonIdentityContext identity = SeasonIdentityResolver.Resolve(env);
            Season season = identity.EffectiveSeason ?? env?.CurrentSeason;
            if (env == null || season == null)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"[FoggySpirits][Tick] skip ({reason}) env={(env!=null)} season={(season!=null)}");
#endif
                return;
            }

            if (!identity.IsCustomSeasonNamed(CustomSeasonRegistry.FoggySpirits.Name))
            {
#if DEBUG
                // Useful for region-specific "no fog events" diagnosis.
                string areaName = AreaManager.Instance?.CurrentArea != null ? AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea).ToString() : "null";
                OutwardGameSettings.LogMessage($"[FoggySpirits][Tick] skip ({reason}) not-foggy name='{identity.EffectiveCustomSeasonName ?? "null"}' area='{areaName}' season='{season?.name}'");
#endif
                return;
            }

            int intervalMinutes = 60;
            try
            {
                intervalMinutes = global::OutwardGameSettings.BepInEx.Configs.SeasonsConfigs.FoggySpiritsFogUpdateIntervalGameMinutes?.Value ?? 60;
            }
            catch { }

            intervalMinutes = Mathf.Clamp(intervalMinutes, 1, 240);

            SeasonFogCycleState state = FoggySpiritsSeasonDefinition.Instance.GetFogCycleState();

            // Seed displayed/simulated from the current season value before the first tick.
            if (state.DisplayedDensity < 0f)
                state.DisplayedDensity = Mathf.Clamp(season.FogDensity, 0f, 1f);
            if (state.SimulatedDensity < 0f)
                state.SimulatedDensity = state.DisplayedDensity;

            bool wasAnchored = _foggySpiritsFogClock.HasAnchor;
            int newlyQueued = _foggySpiritsFogClock.Observe(intervalMinutes, 24);
            if (!wasAnchored)
            {
                // First observation: establish a baseline target without consuming a fake tick.
                if (state.LastTarget < 0f)
                    FoggySpiritsSeasonDefinition.Instance.ApplyNextFogTarget(season, "initial");
                FoggySpiritsSeasonDefinition.Instance.EnsureClimateContinuity(season, reason);
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@FoggySpiritsFogScheduler initial ({reason}) interval={intervalMinutes}m hour={TOD_Sky.Instance?.Cycle?.Hour:0.00}");
#endif
                return;
            }

            int steps = _foggySpiritsFogClock.ConsumeAll(24);
            if (steps <= 0)
            {
                FoggySpiritsSeasonDefinition.Instance.EnsureClimateContinuity(season, reason);
                return;
            }

            float sim = state.SimulatedDensity >= 0f ? state.SimulatedDensity : (state.DisplayedDensity >= 0f ? state.DisplayedDensity : season.FogDensity);
            for (int i = 0; i < steps; i++)
                sim = FoggySpiritsSeasonDefinition.Instance.EvaluateNextTarget(sim);

            float duration = SeasonFogDynamicsEvaluator.PickTransitionDurationSeconds(FoggySpiritsSeasonDefinition.CreateFogProfile());
            if (steps > 1)
            {
                float cap = 90f;
                try { cap = Mathf.Clamp(global::OutwardGameSettings.BepInEx.Configs.SeasonsConfigs.FoggySpiritsFogCatchUpMaxSeconds?.Value ?? 90f, 10f, 300f); } catch { }
                duration = Mathf.Clamp(duration * steps, duration, cap);
            }

#if DEBUG
            OutwardGameSettings.LogMessage($"SeasonsManager@FoggySpiritsFogScheduler ({reason}) steps={steps} newlyQueued={newlyQueued} intervalMin={intervalMinutes} target={sim:0.000} duration={duration:0.1f}s dir={state.Direction} step={state.StepsInDirection}/{state.StepsRequired}");
#endif
            FoggySpiritsSeasonDefinition.Instance.ApplyFogTarget(season, sim, steps > 1 ? "catchup" : "interval", duration);
            FoggySpiritsSeasonDefinition.Instance.TickClimateSwing(season, steps, reason);
        }

        public static void FillSnowEffectsFromRain()
        {
            if (WeatherManagerNew.Instance?.RainEffects == null || WeatherManagerNew.Instance.RainEffects.Length < 1)
                return;

            CopyEffects(
                WeatherManagerNew.Instance.RainEffects,
                ref WeatherManagerNew.Instance.SnowEffects,
                WeatherManagerNew.Instance.RainEffects[0].transform.parent
            );
        }

        public static void FillWeatherEffects(ref WeatherFollowCharacter[] targetEffects)
        {
            if (targetEffects == null || targetEffects.Length < 1)
                return;

            PopulateEffects(
                targetEffects,
                ref targetEffects,
                targetEffects[0].transform.parent
            );
        }

        static void CopyEffects(
            WeatherFollowCharacter[] originalArray,
            ref WeatherFollowCharacter[] targetArray,
            Transform parent)
        {
            if (originalArray == null || originalArray.Length == 0)
            {
#if DEBUG
                OutwardGameSettings.LogMessage("[SeasonMod] No original effects to clone — skipping.");
#endif
                return;
            }

            WeatherFollowCharacter[] newArray = new WeatherFollowCharacter[originalArray.Length];
            for (int i = 0; i < originalArray.Length; i++)
                newArray[i] = originalArray[i];

            targetArray = newArray;
        }

        static void PopulateEffects(
            WeatherFollowCharacter[] originalArray,
            ref WeatherFollowCharacter[] targetArray,
            Transform parent)
        {
            if (originalArray == null || originalArray.Length == 0)
            {
#if DEBUG
                OutwardGameSettings.LogMessage("[SeasonMod] No original effects to clone — skipping.");
#endif
                return;
            }

            int count = originalArray.Length;
            WeatherFollowCharacter[] newArray = new WeatherFollowCharacter[count + 1];
            for (int i = 0; i < count; i++)
                newArray[i] = originalArray[i];

            WeatherFollowCharacter newWeather = CloneEffect(originalArray[count - 1], parent);
            if (newWeather == null)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"[SeasonMod] Effect slot {count} is null, skipping.");
#endif
            }

            newArray[count] = newWeather;
            targetArray = newArray;
        }

        static WeatherFollowCharacter CloneEffect(WeatherFollowCharacter src, Transform parent)
        {
            if (src == null) return null;

            GameObject cloneGO = UnityEngine.Object.Instantiate(src.gameObject, parent);
            cloneGO.name = src.gameObject.name + "_Clone";

            WeatherFollowCharacter clone = cloneGO.GetComponent<WeatherFollowCharacter>();
            if (clone == null)
                return null;

            FI_ParticleSystem.SetValue(clone, cloneGO.GetComponent<ParticleSystem>());
            clone.Offset = src.Offset;

            if (src.Sound != null)
                clone.Sound = cloneGO.GetComponentInChildren<SoundPlayer>();

            return clone;
        }

        static readonly FieldInfo FI_FollowCharacter =
            AccessTools.Field(typeof(WeatherFollowCharacter), "m_followCharacter");

        static readonly FieldInfo FI_ParticleSystem =
            AccessTools.Field(typeof(WeatherFollowCharacter), "m_particleSystem");
    }
}
