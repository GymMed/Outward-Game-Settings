using HarmonyLib;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Seasons;
using SideLoader;
using System;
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
        private string _loadedSeasonSaveCharacterUid;
        private bool _gameplayResumedHooked;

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

                bool ready = HasAddedSeasons;
                if (ready)
                {
                    CaptureCurrentSeasonState();
                    SaveCurrentSeasonState();
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@EnsureCustomSeasonsReady area={currentAreaEnum} hasInsertable={hasInsertableSeason} seasonsReady={HasAddedSeasons} effectsReady={HasAddedSeasonEffects} pendingRestore={HasPendingSeasonRestore} ready={ready}");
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

                if (!CustomSeasonsHelper.SeasonsNames.TryGetValue(entry.Season, out string seasonName))
                    return false;

                if (GetSeasonIndexByName(seasonName) < 0)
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

            foreach (KeyValuePair<CustomSeasons, string> season in CustomSeasonsHelper.SeasonsNames)
            {
                if (!currentSeason.name.Equals(season.Value, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!CustomSeasonsHelper.Seasons.TryGetValue(season.Key, out BasicSeason basicSeason))
                    return;

                TOD_Time time = TOD_Sky.Instance?.TODTime;
                if (time == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage("SeasonsManager@AddHourEffectsToSeason TODTime is missing! Cannot set season effects.");
#endif
                    return;
                }

                CustomSeasonsHelper.RemovePreviousSeasonEffects();
                if (basicSeason.OnHour != null)
                    time.OnHour += basicSeason.OnHour;

                HasAddedSeasonEffects = true;
                return;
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
                if (TryAddSeason(out _, entry.IsEnabled, entry.IsSafe, entry.Season))
                    addedSeasons = true;
            }

            Instance.RestoreSeasonStateForCurrentArea();
            return addedSeasons;
        }

        public static bool TryAddSeason(out BasicSeason retrievedSeason, bool configValue = true, bool isSafe = false, CustomSeasons season = CustomSeasons.FoggySpirits)
        {
            retrievedSeason = null;

            if (!configValue || EnvironmentConditions.Instance == null)
                return false;

            if (!CustomSeasonsHelper.SeasonsNames.TryGetValue(season, out string canonicalName))
                return false;

            int existingIndex = GetSeasonIndexByName(canonicalName);
            if (existingIndex >= 0)
            {
                Season existingSeason = EnvironmentConditions.Instance.Seasons[existingIndex];
                if (existingSeason != null)
                    retrievedSeason = ResolveBasicSeasonForExisting(season, existingSeason, isSafe);
                return false;
            }

            Season seasonToAdd;
            if (isSafe)
            {
                Season safeSeason = CustomSeasonsHelper.GetSafeSeason(season);
                if (safeSeason == null)
                    return false;

                seasonToAdd = safeSeason;
                retrievedSeason = new BasicSeason(safeSeason, season) { IsSafe = true };
            }
            else if (CustomSeasonsHelper.Seasons.TryGetValue(season, out retrievedSeason))
            {
                seasonToAdd = retrievedSeason?.Season;
            }
            else
            {
                return false;
            }

            if (seasonToAdd == null)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason Retrieved null season for {season}.");
#endif
                return false;
            }

            // Defensive name-based dedupe before appending to protect saved season indices.
            if (GetSeasonIndexByName(canonicalName) >= 0)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason skipped duplicate by name '{canonicalName}'.");
#endif
                return false;
            }

            int reusableIndex = GetReusableNullSeasonSlotIndex();
            if (reusableIndex >= 0)
            {
                EnvironmentConditions.Instance.Seasons[reusableIndex] = seasonToAdd;
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason reused null slot index={reusableIndex} season='{canonicalName}' isSafe={isSafe}.");
#endif
            }
            else
            {
                EnvironmentConditions.Instance.Seasons.Add(seasonToAdd);
#if DEBUG
                OutwardGameSettings.LogMessage($"SeasonsManager@TryAddSeason added season='{canonicalName}' index={EnvironmentConditions.Instance.Seasons.Count - 1} isSafe={isSafe}.");
#endif
            }

            ParentSeason(seasonToAdd);
            EnsureSnowEffects(seasonToAdd);

            if (WeatherManagerNew.Instance != null)
                WeatherManagerNew.Instance.HasPrecipitation = true;

            return true;
        }

        private static BasicSeason ResolveBasicSeasonForExisting(CustomSeasons season, Season existingSeason, bool isSafe)
        {
            if (CustomSeasonsHelper.Seasons.TryGetValue(season, out BasicSeason cached) && cached != null)
            {
                if (!isSafe)
                    return cached;

                return new BasicSeason(existingSeason, season) { IsSafe = true, OnHour = cached.OnHour };
            }

            return new BasicSeason(existingSeason, season) { IsSafe = isSafe };
        }

        public void CaptureCurrentSeasonState()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null || env.SeasonAreaID < 0)
                return;

            SeasonAreaState state = GetOrCreateState(env.SeasonAreaID);
            state.SeasonAreaID = env.SeasonAreaID;
            state.SeasonIndex = env.CurrentSeasonIndex;
            state.NextSeasonTime = env.NextSeasonTime;
            state.SnowQuantity = env.SnowQuantity;
            state.CustomSeasonName = GetCustomSeasonName(env.CurrentSeason);
            state.HasCapturedState = true;
        }

        public void CaptureVanillaSeasonData(WorldSave worldSave)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null || worldSave?.SeasonAreaData == null || env.SeasonAreaID < 0)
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

            SeasonAreaState state = GetOrCreateState(env.SeasonAreaID);
            state.SeasonAreaID = env.SeasonAreaID;
            state.SeasonIndex = seasonIndex;
            state.NextSeasonTime = env.NextSeasonTime;
            state.SnowQuantity = env.SnowQuantity;
            state.HasCapturedState = true;
            if (!string.IsNullOrEmpty(state.CustomSeasonName))
                return;

            state.CustomSeasonName = null;
        }

        public bool RestoreSeasonStateForCurrentArea()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return false;

            LoadCurrentSeasonStateIfNeeded();

            if (!HasAddedTempSeasonIndex)
            {
                ApplySeasonIndex(TempSeasonIndex);
                if (_areaStates.TryGetValue(env.SeasonAreaID, out SeasonAreaState pendingState) && pendingState.HasCapturedState)
                {
                    if (pendingState.NextSeasonTime.y != 0f)
                        env.NextSeasonTime = pendingState.NextSeasonTime;
                    env.SnowQuantity = pendingState.SnowQuantity;
                }
                HasAddedTempSeasonIndex = true;
                HasPendingSeasonRestore = false;
                CaptureCurrentSeasonState();
                return true;
            }

            if (!_areaStates.TryGetValue(env.SeasonAreaID, out SeasonAreaState state) || !state.HasCapturedState)
                return false;

            bool restored = false;
            if (!string.IsNullOrEmpty(state.CustomSeasonName))
            {
                int idx = GetSeasonIndexByName(state.CustomSeasonName);
                if (idx >= 0)
                {
                    env.CurrentSeasonIndex = idx;
                    restored = true;
                }
            }
            else if (state.SeasonIndex >= 0 && state.SeasonIndex < env.Seasons.Count)
            {
                env.CurrentSeasonIndex = state.SeasonIndex;
                restored = true;
            }

            if (state.NextSeasonTime.y != 0f)
            {
                env.NextSeasonTime = state.NextSeasonTime;
                restored = true;
            }

            env.SnowQuantity = state.SnowQuantity;
            HasPendingSeasonRestore = false;

            if (restored)
                CaptureCurrentSeasonState();

            return restored;
        }

        public bool TryApplyPendingRestore()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null || env.SeasonAreaID < 0)
                return false;

            LoadCurrentSeasonStateIfNeeded();

            if (!_areaStates.TryGetValue(env.SeasonAreaID, out SeasonAreaState state) || !state.HasCapturedState)
                return false;

            bool appliedTiming = false;
            bool resolvedCustomSeason = string.IsNullOrEmpty(state.CustomSeasonName);

            if (!string.IsNullOrEmpty(state.CustomSeasonName))
            {
                int idx = GetSeasonIndexByName(state.CustomSeasonName);
                if (idx >= 0)
                {
                    env.CurrentSeasonIndex = idx;
                    resolvedCustomSeason = true;
                }
            }
            else if (state.SeasonIndex >= 0 && state.SeasonIndex < env.Seasons.Count)
            {
                env.CurrentSeasonIndex = state.SeasonIndex;
            }

            if (state.NextSeasonTime.y != 0f)
            {
                env.NextSeasonTime = state.NextSeasonTime;
                appliedTiming = true;
            }

            env.SnowQuantity = state.SnowQuantity;

            if (appliedTiming || resolvedCustomSeason)
                CaptureCurrentSeasonState();

            if (resolvedCustomSeason)
            {
                HasPendingSeasonRestore = false;
                HasAddedTempSeasonIndex = true;
            }

            return appliedTiming || resolvedCustomSeason;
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
                        if (entry == null || entry.SeasonAreaID < 0)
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

            foreach (KeyValuePair<CustomSeasons, string> pair in CustomSeasonsHelper.SeasonsNames)
            {
                if (season.name.Equals(pair.Value, StringComparison.OrdinalIgnoreCase))
                    return pair.Value;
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

        private void ApplySeasonIndex(int seasonIndex)
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env == null)
                return;

            if (seasonIndex >= 0 && seasonIndex < env.Seasons.Count)
            {
                env.CurrentSeasonIndex = seasonIndex;
                return;
            }

            int fallback = GetNotNullSeasonID();
            if (fallback >= 0)
                env.CurrentSeasonIndex = fallback;
        }

        private static int GetReusableNullSeasonSlotIndex()
        {
            EnvironmentConditions env = EnvironmentConditions.Instance;
            if (env?.Seasons == null)
                return -1;

            for (int i = 0; i < env.Seasons.Count; i++)
            {
                if (env.Seasons[i] == null)
                    return i;
            }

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
