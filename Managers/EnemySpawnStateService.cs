using HarmonyLib;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    public static class EnemySpawnStateService
    {

        public static bool IsCharacterReady(Character character, bool requireSkills = true)
        {
            try
            {
                if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                    return false;

                if (character.Inventory == null || character.Stats == null)
                    return false;

                if (requireSkills && character.Inventory.SkillKnowledge == null)
                    return false;

                // Initialized/IsStartInitDone are available on Outward Character; guard by reflection-like direct access is not needed in this codebase.
                if (!character.Initialized)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void Capture(EnemySpawnRecord record, Character character)
        {
            try
            {
                if (record == null || character == null)
                    return;

                CaptureTransform(record, character);
                CaptureVitals(record, character);
                CaptureEquipment(record, character);
                CaptureSkills(record, character);
                CaptureAIType(record, character);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@Capture uid='{character.UID}' scene='{record.SceneName}' hp={record.CurrentHealth:F1}/{record.MaxHealth:F1} eq={record.EquippedItems?.Count ?? 0} skills={record.LearnedSkillItemIds?.Count ?? 0} aiType='{record.AIType}' scale={FormatScale(GetRecordScale(record))}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@Capture failed uid='{character?.UID}' scene='{record?.SceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void CaptureAIType(EnemySpawnRecord record, Character character)
        {
            if (record == null)
                return;

            try
            {
                if (!string.IsNullOrEmpty(record.AIType))
                    return;

                // Runtime character does not expose mod AIClassTypes directly; infer from wave/equipment as fallback.
                string inferred = InferAITypeFromRecord(record);
                if (!string.IsNullOrEmpty(inferred))
                    record.AIType = inferred;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureAIType failed uid='{character?.UID}' recordUid='{record.SpawnedCharacterUID}': {ex.Message}");
#else
                _ = ex;
                _ = character;
#endif
            }
        }

        public static string InferAITypeFromRecord(EnemySpawnRecord record)
        {
            try
            {
                string waveType = record?.WaveType ?? string.Empty;
                if (waveType.IndexOf("Gunner", StringComparison.OrdinalIgnoreCase) >= 0)
                    return global::OutwardGameSettings.Utility.Enums.AIClassTypes.Gunner.ToString();
                if (waveType.IndexOf("Archer", StringComparison.OrdinalIgnoreCase) >= 0)
                    return global::OutwardGameSettings.Utility.Enums.AIClassTypes.Archer.ToString();
            }
            catch
            {
                // ignore
            }

            try
            {
                if (record?.EquippedItems != null)
                {
                    for (int i = 0; i < record.EquippedItems.Count; i++)
                    {
                        EnemySpawnEquipmentEntry entry = record.EquippedItems[i];
                        if (entry == null || entry.ItemId <= 0)
                            continue;

                        Item prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(entry.ItemId.ToString());
                        Weapon weapon = prefab as Weapon;
                        if (weapon == null)
                            continue;

                        if (weapon.Type == Weapon.WeaponType.Pistol_OH)
                            return global::OutwardGameSettings.Utility.Enums.AIClassTypes.Gunner.ToString();
                        if (weapon.Type == Weapon.WeaponType.Bow || weapon.Type == Weapon.WeaponType.Arrow)
                            return global::OutwardGameSettings.Utility.Enums.AIClassTypes.Archer.ToString();
                    }
                }
            }
            catch
            {
                // ignore
            }

            return null;
        }

        public static void Apply(EnemySpawnRecord record, Character character)
        {
            IEnumerator routine = ApplyCoroutine(record, character);
            while (MoveNextSafe(routine, "apply-sync", record, character))
            {
                // sync fallback: no frame yield
            }
        }

        public static IEnumerator ApplyCoroutine(EnemySpawnRecord record, Character character)
        {
            return ApplyCoroutine(record, character, deferCombatFinalize: false, needsCombatFinalize: null);
        }

        public static IEnumerator ApplyCoroutine(EnemySpawnRecord record, Character character, bool deferCombatFinalize, bool[] needsCombatFinalize)
        {
            if (record == null || character == null)
                yield break;

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyCoroutine begin uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' scene='{record.SceneName}' deferFinalize={deferCombatFinalize}");
#endif

            SafeStep(() => ApplyTransform(record, character), "transform", record, character);
            yield return null;

            if (!IsAlive(character))
                yield break;

            IEnumerator equipmentRoutine = ApplyEquipmentCoroutine(record, character);
            while (MoveNextSafe(equipmentRoutine, "equipment", record, character))
                yield return equipmentRoutine.Current;

            if (!IsAlive(character))
                yield break;

            yield return null;
            SafeStep(() => VerifyRestoredEquipment(record, character), "equipment-verify", record, character);

            IEnumerator skillsRoutine = ApplySkillsCoroutine(record, character, deferCombatFinalize, needsCombatFinalize);
            while (MoveNextSafe(skillsRoutine, "skills", record, character))
                yield return skillsRoutine.Current;

            if (!IsAlive(character))
                yield break;

            yield return null;
            SafeStep(() => ApplyVitals(record, character), "vitals", record, character);

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyCoroutine end uid='{character?.UID}' recordUid='{record.SpawnedCharacterUID}'");
#endif
        }

        /// <summary>
        /// Restore-as-spawn runtime apply: only transform and vitals. Equipment and skills are handled
        /// by the normal template/SideLoader spawn path to preserve original spawn order.
        /// </summary>
        public static IEnumerator ApplyRestoreRuntimeStateCoroutine(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                yield break;

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyRestoreRuntimeStateCoroutine begin uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' scene='{record.SceneName}'");
#endif
            RestoreDiagnostics.Breadcrumb("restore-runtime-before", character.UID, $"scene={record.SceneName}");

            SafeStep(() => ApplyTransform(record, character), "transform", record, character);
            yield return null;

            if (!IsAlive(character))
                yield break;

            SafeStep(() => ApplyVitals(record, character), "vitals", record, character);
            yield return null;

            if (!IsAlive(character))
                yield break;

            // Verification only - no mutation. Helps detect unmapped-slot/equipment drift in logs.
            SafeStep(() => VerifyRestoredEquipment(record, character), "equipment-verify", record, character);
            SafeStep(() => VerifyRestoredSkills(record, character), "skills-verify", record, character);

            RestoreDiagnostics.Breadcrumb("restore-runtime-after", character.UID, $"scene={record.SceneName}");
#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyRestoreRuntimeStateCoroutine end uid='{character?.UID}' recordUid='{record.SpawnedCharacterUID}'");
#endif
        }

        private static bool MoveNextSafe(IEnumerator routine, string step, EnemySpawnRecord record, Character character)
        {
            if (routine == null)
                return false;

            try
            {
                return routine.MoveNext();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyCoroutine {step} step failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static void SafeStep(Action action, string step, EnemySpawnRecord record, Character character)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@{step} failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void CaptureTransform(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                return;

            try
            {
                Vector3 pos = character.transform.position;
                record.PosX = pos.x;
                record.PosY = pos.y;
                record.PosZ = pos.z;

                Quaternion rot = character.transform.rotation;
                record.RotX = rot.x;
                record.RotY = rot.y;
                record.RotZ = rot.z;
                record.RotW = rot.w;

                CaptureScale(record, character);

                string sceneName = SceneManagerHelper.ActiveSceneName;
                if (!string.IsNullOrEmpty(sceneName))
                    record.SceneName = sceneName;

                if (!string.IsNullOrEmpty(character.Name))
                    record.SpawnName = character.Name;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureTransform failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void CaptureScale(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                return;

            try
            {
                Vector3 scale = character.transform.localScale;
                record.ScaleX = SanitizeScaleComponent(scale.x);
                record.ScaleY = SanitizeScaleComponent(scale.y);
                record.ScaleZ = SanitizeScaleComponent(scale.z);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureScale failed uid='{character?.UID}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        public static void ApplyScale(EnemySpawnRecord record, Character character, string context)
        {
            if (record == null || character == null)
                return;

            try
            {
                Vector3 desired = GetRecordScale(record);
                Vector3 current = character.transform.localScale;
                if (ApproximatelyScale(current, desired))
                    return;

                character.transform.localScale = desired;
                RestoreDiagnostics.Breadcrumb("restore-scale-applied", character.UID,
                    $"context={context} from={FormatScale(current)} to={FormatScale(desired)}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-scale-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyScale failed uid='{character?.UID}' context='{context}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        public static Vector3 GetRecordScale(EnemySpawnRecord record)
        {
            if (record == null)
                return Vector3.one;

            float x = SanitizeScaleComponent(record.ScaleX);
            float y = SanitizeScaleComponent(record.ScaleY);
            float z = SanitizeScaleComponent(record.ScaleZ);
            return new Vector3(x, y, z);
        }

        private static float SanitizeScaleComponent(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0.001f)
                return 1f;

            return value;
        }

        private static bool ApproximatelyScale(Vector3 a, Vector3 b)
        {
            return Mathf.Abs(a.x - b.x) <= 0.001f
                && Mathf.Abs(a.y - b.y) <= 0.001f
                && Mathf.Abs(a.z - b.z) <= 0.001f;
        }

        private static string FormatScale(Vector3 scale)
        {
            return $"{scale.x:F3},{scale.y:F3},{scale.z:F3}";
        }

        public static void ApplyTransform(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                return;

            try
            {
                Vector3 position = new Vector3(record.PosX, record.PosY, record.PosZ);
                Quaternion rotation = GetSafeRotation(record, character.transform.rotation);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyTransform uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' pos={position} rot={rotation.eulerAngles} scale={FormatScale(GetRecordScale(record))}");
#endif

                try
                {
                    character.Teleport(position, rotation);
                }
                catch (Exception teleportEx)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyTransform teleport failed uid='{character.UID}': {teleportEx.Message}");
#else
                    _ = teleportEx;
#endif
                    character.transform.SetPositionAndRotation(position, rotation);
                }

                ApplyScale(record, character, "apply-transform");
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyTransform failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static Quaternion GetSafeRotation(EnemySpawnRecord record, Quaternion fallback)
        {
            Quaternion rotation = new Quaternion(record.RotX, record.RotY, record.RotZ, record.RotW);
            if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f)
                return Quaternion.identity;

            float sqrMag = rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w;
            if (sqrMag <= 0.0001f)
                return fallback;

            rotation.Normalize();
            return rotation;
        }

        public static void CaptureVitals(EnemySpawnRecord record, Character character)
        {
            if (record == null || character?.Stats == null)
                return;

            try
            {
                float baseMax = character.Stats.BaseMaxHealth;
                if (baseMax <= 0f)
                    baseMax = character.Stats.MaxHealth;

                record.CurrentHealth = character.Stats.CurrentHealth;
                record.MaxHealth = Mathf.Max(1f, baseMax);
                // BurntHealth not used by restore; avoid persisting stale burnt state. Keep field for save compat.
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureVitals failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void CaptureEquipment(EnemySpawnRecord record, Character character)
        {
            if (record == null)
                return;

            try
            {
                record.EquippedItems.Clear();
                CharacterEquipment equipment = character?.Inventory?.Equipment;
                if (equipment == null)
                    return;

                foreach (EquipmentSlot.EquipmentSlotIDs slotId in Enum.GetValues(typeof(EquipmentSlot.EquipmentSlotIDs)))
                {
                    try
                    {
                        if (slotId == EquipmentSlot.EquipmentSlotIDs.Count)
                            continue;

                        EquipmentSlot slot = equipment.GetMatchingSlot(slotId);
                        if (slot == null || !slot.HasItemEquipped)
                            continue;

                        int itemId = slot.EquippedItemID;
                        if (itemId <= 0)
                            continue;

                        record.EquippedItems.Add(new EnemySpawnEquipmentEntry
                        {
                            SlotId = (int)slotId,
                            ItemId = itemId
                        });
                    }
                    catch (Exception ex)
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureEquipment slot failed uid='{character?.UID}' slot='{slotId}': {ex.Message}");
#else
                        _ = ex;
#endif
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureEquipment failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void CaptureSkills(EnemySpawnRecord record, Character character)
        {
            if (record == null)
                return;

            try
            {
                record.LearnedSkillItemIds.Clear();
                CharacterSkillKnowledge skillKnowledge = character?.Inventory?.SkillKnowledge;
                if (skillKnowledge == null)
                    return;

                IList<Item> learnedItems = skillKnowledge.GetLearnedItems();
                if (learnedItems == null)
                    return;

                HashSet<int> seen = new HashSet<int>();
                for (int i = 0; i < learnedItems.Count; i++)
                {
                    try
                    {
                        Item item = learnedItems[i];
                        if (item == null || item.ItemID <= 0 || !seen.Add(item.ItemID))
                            continue;

                        record.LearnedSkillItemIds.Add(item.ItemID);
                    }
                    catch (Exception ex)
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureSkills item failed uid='{character?.UID}' index={i}: {ex.Message}");
#else
                        _ = ex;
#endif
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CaptureSkills failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void ApplyVitals(EnemySpawnRecord record, Character character)
        {
            if (record == null || character?.Stats == null)
                return;

            try
            {
                float currentBase = character.Stats.BaseMaxHealth;
                float currentMax = character.Stats.MaxHealth;
                float baseToApply = record.MaxHealth;

                if (baseToApply > 0f)
                {
                    // Guard against legacy compounded saves where effective MaxHealth was persisted as BaseMaxHealth.
                    float saneCap = Mathf.Max(1000f, currentBase * 10f, currentMax * 10f);
                    if (currentBase > 0f && baseToApply > saneCap)
                    {
                        RestoreDiagnostics.Breadcrumb("restore-vitals-clamp", character.UID, $"record={baseToApply:F1} currentBase={currentBase:F1} currentMax={currentMax:F1} cap={saneCap:F1}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyVitals clamped inflated max uid='{character.UID}' record={baseToApply:F1} currentBase={currentBase:F1} currentMax={currentMax:F1} cap={saneCap:F1}");
#endif
                        baseToApply = currentBase;
                    }

                    character.Stats.BaseMaxHealth = Mathf.Max(1f, baseToApply);
                }

                // Burnt health intentionally not restored (unused; keep record field for save compatibility).

                float targetHealth = record.CurrentHealth;
                if (targetHealth > 0f)
                {
                    float activeMax = character.Stats.ActiveMaxHealth;
                    if (activeMax <= 0f)
                        activeMax = character.Stats.MaxHealth;
                    targetHealth = Mathf.Clamp(targetHealth, 1f, Mathf.Max(1f, activeMax));
                    character.Stats.SetHealth(targetHealth);
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyVitals failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        public static void ApplyEquipment(EnemySpawnRecord record, Character character)
        {
            IEnumerator routine = ApplyEquipmentCoroutine(record, character);
            while (MoveNextSafe(routine, "equipment-sync", record, character))
            {
                // sync fallback: no frame yield
            }
        }

        public static IEnumerator ApplyEquipmentCoroutine(EnemySpawnRecord record, Character character)
        {
            if (record == null || character?.Inventory?.Equipment == null || record.EquippedItems == null)
                yield break;

            if (record.EquippedItems.Count == 0)
                yield break;

            Dictionary<int, int> desiredBySlot = BuildDesiredEquipmentMap(record);
            int processed = 0;

            foreach (EquipmentSlot.EquipmentSlotIDs slotId in Enum.GetValues(typeof(EquipmentSlot.EquipmentSlotIDs)))
            {
                if (!IsAlive(character))
                    yield break;

                if (slotId == EquipmentSlot.EquipmentSlotIDs.Count)
                    continue;

                string unequippedUid = null;
                bool slotHandled = false;
                try
                {
                    int slotKey = (int)slotId;
                    EquipmentSlot slot = character.Inventory?.Equipment?.GetMatchingSlot(slotId);
                    if (slot == null)
                    {
                        slotHandled = true;
                    }
                    else
                    {
                        desiredBySlot.TryGetValue(slotKey, out int desiredItemId);
                        if (slot.HasItemEquipped && desiredItemId > 0 && slot.EquippedItemID == desiredItemId)
                        {
                            slotHandled = true;
                        }
                        else if (slot.HasItemEquipped)
                        {
#if DEBUG
                            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyEquipmentCoroutine unequip uid='{character.UID}' slot='{slotId}' current={slot.EquippedItemID} desired={desiredItemId}");
#endif
                            unequippedUid = UnequipSlot(slot);
                        }
                    }
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyEquipmentCoroutine unequip failed uid='{character?.UID}' slot='{slotId}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                if (!string.IsNullOrEmpty(unequippedUid))
                {
                    yield return null;
                    SafeDestroyItemUid(unequippedUid);
                }

                if (slotHandled)
                {
                    processed++;
                    if (processed % 2 == 0)
                        yield return null;
                    continue;
                }

                processed++;
                if (processed % 2 == 0)
                    yield return null;
            }

            foreach (KeyValuePair<int, int> pair in desiredBySlot)
            {
                if (!IsAlive(character))
                    yield break;

                try
                {
                    TryEquipItem(character, pair.Key, pair.Value, record.SpawnedCharacterUID);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyEquipmentCoroutine equip failed uid='{character?.UID}' slot={pair.Key} item={pair.Value}: {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                processed++;
                if (processed % 2 == 0)
                    yield return null;
            }
        }

        private static void VerifyRestoredEquipment(EnemySpawnRecord record, Character character)
        {
            try
            {
                if (record == null || character?.Inventory?.Equipment == null)
                    return;

                Dictionary<int, int> desiredBySlot = BuildDesiredEquipmentMap(record);
                int mismatches = 0;
                foreach (KeyValuePair<int, int> pair in desiredBySlot)
                {
                    if (pair.Value <= 0)
                        continue;

                    EquipmentSlot slot = character.Inventory.Equipment.GetMatchingSlot((EquipmentSlot.EquipmentSlotIDs)pair.Key);
                    if (slot == null)
                    {
                        mismatches++;
                        RestoreDiagnostics.Breadcrumb("restore-equip-verify-missing-slot", character.UID, $"slot={pair.Key} desired={pair.Value}");
                        continue;
                    }

                    if (!slot.HasItemEquipped || slot.EquippedItemID != pair.Value)
                    {
                        mismatches++;
                        RestoreDiagnostics.Breadcrumb("restore-equip-verify-mismatch", character.UID, $"slot={pair.Key} desired={pair.Value} actual={slot.EquippedItemID} has={slot.HasItemEquipped}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@VerifyRestoredEquipment mismatch uid='{character.UID}' slot={pair.Key} desired={pair.Value} actual={slot.EquippedItemID} has={slot.HasItemEquipped}");
#endif
                    }
                }

                // Weapon sanity check: if a weapon was expected in main/right hand slot, CurrentWeapon should be present.
                if (desiredBySlot.TryGetValue((int)EquipmentSlot.EquipmentSlotIDs.RightHand, out int rightHandDesired) && rightHandDesired > 0)
                {
                    if (character.CurrentWeapon == null)
                    {
                        mismatches++;
                        RestoreDiagnostics.Breadcrumb("restore-equip-verify-no-currentweapon", character.UID, $"desiredRightHand={rightHandDesired}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@VerifyRestoredEquipment missing CurrentWeapon uid='{character.UID}' desiredRightHand={rightHandDesired}");
#endif
                    }
                }

                if (mismatches == 0)
                    RestoreDiagnostics.Breadcrumb("restore-equip-verify-ok", character.UID, $"slots={desiredBySlot.Count}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-verify-error", character?.UID, $"err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@VerifyRestoredEquipment failed uid='{character?.UID}': {ex.Message}");
#endif
            }
        }

        /// <summary>
        /// Restore-only equipment repair. Runs only when verification detects mismatch or missing eligible
        /// main-hand CurrentWeapon sync. Already-correct slots are not mutated; sync-only cases avoid full re-equip.
        /// Safe to call inside AIRoot-disabled stabilization window.
        /// </summary>
        public static IEnumerator EnsureRestoredEquipmentReadyCoroutine(EnemySpawnRecord record, Character character)
        {
            if (record == null || character?.Inventory?.Equipment == null || record.EquippedItems == null)
                yield break;

            bool needsEquipRepair = false;
            bool needsCurrentWeaponSync = false;
            try
            {
                Dictionary<int, int> desiredBySlot = BuildDesiredEquipmentMap(record);
                foreach (KeyValuePair<int, int> pair in desiredBySlot)
                {
                    if (pair.Value <= 0)
                        continue;

                    EquipmentSlot slot = character.Inventory.Equipment.GetMatchingSlot((EquipmentSlot.EquipmentSlotIDs)pair.Key);
                    if (slot == null || !slot.HasItemEquipped || slot.EquippedItemID != pair.Value)
                    {
                        needsEquipRepair = true;
                        break;
                    }
                }

                if (desiredBySlot.TryGetValue((int)EquipmentSlot.EquipmentSlotIDs.RightHand, out int desiredRightHand) && desiredRightHand > 0)
                {
                    EquipmentSlot rightSlot = character.Inventory.Equipment.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                    bool rightMatches = rightSlot != null && rightSlot.HasItemEquipped && rightSlot.EquippedItemID == desiredRightHand;
                    if (rightMatches && character.CurrentWeapon == null && rightSlot.EquippedItem is Weapon rightWeapon && IsEligibleMainHandCurrentWeapon(rightWeapon))
                    {
                        needsCurrentWeaponSync = true;
                    }
                    else if (!rightMatches)
                    {
                        needsEquipRepair = true;
                    }
                }
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-repair-check-error", character?.UID, $"err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureRestoredEquipmentReadyCoroutine check failed uid='{character?.UID}': {ex.Message}");
#endif
            }

            if (!needsEquipRepair && !needsCurrentWeaponSync)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-repair-skip", character?.UID, "reason=verified");
                yield break;
            }

            RestoreDiagnostics.Breadcrumb("restore-equip-repair-before", character?.UID, $"equipRepair={needsEquipRepair} currentWeaponSync={needsCurrentWeaponSync}");

            // Only mutate equipment when slots/items mismatch. Correct eligible main-hand with missing CurrentWeapon
            // uses low-churn sync path below.
            if (needsEquipRepair)
            {
                IEnumerator equipRoutine = null;
                try
                {
                    equipRoutine = ApplyEquipmentCoroutine(record, character);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureRestoredEquipmentReadyCoroutine equip init failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                while (equipRoutine != null)
                {
                    bool moved;
                    object current;
                    try
                    {
                        moved = equipRoutine.MoveNext();
                        current = moved ? equipRoutine.Current : null;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureRestoredEquipmentReadyCoroutine equip step failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        break;
                    }

                    if (!moved)
                        break;

                    yield return current;
                }

                yield return null;
            }

            // Sync CurrentWeapon for correct eligible main-hand slots. No-op for Pistol_OH/offhand-only configs.
            IEnumerator syncRoutine = null;
            try
            {
                if (IsAlive(character))
                    syncRoutine = EnsureCurrentWeaponSyncedCoroutine(record, character);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureRestoredEquipmentReadyCoroutine sync init failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }

            while (MoveNextSafe(syncRoutine, "equip-currentweapon-sync", record, character))
                yield return syncRoutine.Current;

            SafeStep(() => VerifyRestoredEquipment(record, character), "equipment-verify-post-repair", record, character);
            RestoreDiagnostics.Breadcrumb("restore-equip-repair-after", character?.UID, $"currentWeapon={character?.CurrentWeapon?.ItemID ?? 0}");

            // Authoritative restore reconciliation: remove ineligible known-pool skills that bypassed earlier filters.
            // Runs in the same AIRoot-disabled controlled window as equipment repair.
            yield return null;
            if (!IsAlive(character))
                yield break;

            SafeStep(() => EnemySkillsManager.Instance.ReconcileRestoredSkills(character, record, "restore-post-settle-reconcile"), "skill-reconcile", record, character);
            yield return null;

            if (!IsAlive(character))
                yield break;

            // Finalize/reenable combat AI conditions after reconcile while AIRoot is still disabled.
            // This completes restore activation gate before RunWithAIRootDisabled re-enables AI root.
            // Only persistence post-settle owner may finalize/reenable restore activation.
            bool finalizedOk = false;
            try
            {
                finalizedOk = EnemySkillsManager.Instance != null
                    && EnemySkillsManager.Instance.FinalizeCombatAI(character, "restore-post-settle-reconcile", reenableConditions: true, activationOwner: "persistence-post-settle");
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@combat-ai-finalize failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }

            float postFinalizeStamp = finalizedOk
                ? global::OutwardGameSettings.Utility.Enemies.AI.EnemyAIStabilizationService.DefaultStampDelaySeconds
                : 30f;
            global::OutwardGameSettings.Utility.Enemies.AI.EnemyAIStabilizationService.StampConditions(character, "restore-post-settle-reconcile:post-finalize", postFinalizeStamp);
            yield return null;

            if (finalizedOk)
            {
                try
                {
                    if (IsAlive(character) && character.GetComponent<global::OutwardGameSettings.Utility.Enemies.Skills.EnemySkillSetupMarker>() == null)
                    {
                        character.gameObject.AddComponent<global::OutwardGameSettings.Utility.Enemies.Skills.EnemySkillSetupMarker>();
                        RestoreDiagnostics.Breadcrumb("restore-skill-setup-marker", character.UID, $"scene={record?.SceneName} src=post-settle-owner");
                    }
                }
                catch (Exception ex)
                {
                    RestoreDiagnostics.Breadcrumb("restore-skill-setup-marker-error", character?.UID, $"err={ex.GetType().Name}");
                }
                RestoreDiagnostics.Breadcrumb("restore-activation-gate-ready", character?.UID, $"scene={record?.SceneName} owner=persistence-post-settle finalized=true");
            }
            else
            {
                RestoreDiagnostics.Breadcrumb("restore-activation-gate-incomplete", character?.UID, $"scene={record?.SceneName} owner=persistence-post-settle finalized=false");
            }
        }

        private static IEnumerator EnsureCurrentWeaponSyncedCoroutine(EnemySpawnRecord record, Character character)
        {
            if (record == null || !IsAlive(character) || character.Inventory?.Equipment == null)
                yield break;

            Dictionary<int, int> desiredBySlot = BuildDesiredEquipmentMap(record);
            if (!desiredBySlot.TryGetValue((int)EquipmentSlot.EquipmentSlotIDs.RightHand, out int desiredRightHand) || desiredRightHand <= 0)
                yield break;

            EquipmentSlot rightSlot = character.Inventory.Equipment.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
            if (rightSlot == null || !rightSlot.HasItemEquipped)
                yield break;

            if (rightSlot.EquippedItemID != desiredRightHand)
                yield break;

            Weapon rightWeapon = rightSlot.EquippedItem as Weapon;
            if (rightWeapon == null || !IsEligibleMainHandCurrentWeapon(rightWeapon))
                yield break;

            if (character.CurrentWeapon != null)
                yield break;

            RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-before", character.UID, $"desired={desiredRightHand} itemUid={rightWeapon.UID}");

            // Low-churn first: property setter triggers WeaponChanged().
            try
            {
                character.CurrentWeapon = rightWeapon;
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-error", character.UID, $"err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureCurrentWeaponSyncedCoroutine set failed uid='{character.UID}': {ex.Message}");
#endif
            }

            yield return null;

            if (!IsAlive(character))
                yield break;

            if (character.CurrentWeapon != null)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-ok", character.UID, $"weapon={character.CurrentWeapon.ItemID}");
                yield break;
            }

            // Fallback: force re-equip right hand through normal equip primitives.
            RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-force-reequip", character.UID, $"desired={desiredRightHand}");
            string unequippedUid = null;
            try
            {
                if (rightSlot.HasItemEquipped)
                    unequippedUid = UnequipSlot(rightSlot);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureCurrentWeaponSyncedCoroutine unequip failed uid='{character.UID}': {ex.Message}");
#endif
            }

            yield return null;
            if (!string.IsNullOrEmpty(unequippedUid))
                SafeDestroyItemUid(unequippedUid);
            if (!IsAlive(character))
                yield break;

            try
            {
                TryEquipItem(character, (int)EquipmentSlot.EquipmentSlotIDs.RightHand, desiredRightHand, record.SpawnedCharacterUID);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@EnsureCurrentWeaponSyncedCoroutine re-equip failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }

            yield return null;

            if (IsAlive(character) && character.CurrentWeapon == null)
            {
                EquipmentSlot afterSlot = character.Inventory?.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                Weapon afterWeapon = afterSlot?.EquippedItem as Weapon;
                if (afterWeapon != null && IsEligibleMainHandCurrentWeapon(afterWeapon))
                {
                    try { character.CurrentWeapon = afterWeapon; } catch { /* ignore */ }
                }
            }

            RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-after", character?.UID, $"currentWeapon={character?.CurrentWeapon?.ItemID ?? 0}");
        }

        public static bool IsEligibleMainHandCurrentWeapon(Weapon weapon)
        {
            if (weapon == null)
                return false;

            // Mirrors Weapon.OnEquip: these types do not become Character.CurrentWeapon.
            Weapon.WeaponType type = weapon.Type;
            return type != Weapon.WeaponType.Shield
                && type != Weapon.WeaponType.Arrow
                && type != Weapon.WeaponType.Dagger_OH
                && type != Weapon.WeaponType.Chakram_OH
                && type != Weapon.WeaponType.Pistol_OH;
        }

        /// <summary>
        /// Ensures Character.CurrentWeapon is synced with the equipped right-hand weapon when applicable.
        /// Low-churn: only sets the CurrentWeapon property; does not unequip/destroy items.
        /// Returns true if no eligible main-hand weapon sync is required, or sync is OK.
        /// Returns false if an eligible right-hand weapon exists but CurrentWeapon could not be synced.
        /// </summary>
        public static bool TrySyncMainHandCurrentWeaponFromSlot(Character character, string context)
        {
            try
            {
                if (character == null || character.IsDead || character.Inventory?.Equipment == null)
                    return true;

                EquipmentSlot rightSlot = character.Inventory.Equipment.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                Item equippedRight = rightSlot?.EquippedItem;
                Weapon rightWeapon = equippedRight as Weapon;

                if (rightWeapon == null || !IsEligibleMainHandCurrentWeapon(rightWeapon))
                    return true; // no main-hand weapon requiring CurrentWeapon

                Weapon current = character.CurrentWeapon;
                if (current != null && current == rightWeapon)
                    return true;

                // Also accept same item ID+UID match (defensive for wrapper differences)
                if (current != null && rightWeapon != null && current.ItemID == rightWeapon.ItemID && current.UID == rightWeapon.UID)
                    return true;

                RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-attempt", character.UID,
                    $"context={context} rightId={rightWeapon.ItemID} rightUid={rightWeapon.UID} curId={current?.ItemID ?? 0} curUid={current?.UID ?? "null"}");

                try
                {
                    character.CurrentWeapon = rightWeapon;
                }
                catch (Exception ex)
                {
                    RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-failed", character.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TrySyncMainHandCurrentWeaponFromSlot set failed uid='{character.UID}' context='{context}': {ex.Message}");
#endif
                    return character.CurrentWeapon != null;
                }

                bool ok = character.CurrentWeapon != null;
                RestoreDiagnostics.Breadcrumb(ok ? "restore-equip-currentweapon-sync-ok" : "restore-equip-currentweapon-sync-still-null", character.UID,
                    $"context={context} rightId={rightWeapon.ItemID} curId={character.CurrentWeapon?.ItemID ?? 0}");
                return ok;
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-equip-currentweapon-sync-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TrySyncMainHandCurrentWeaponFromSlot failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                return true; // do not block on unexpected diagnostic/sync error
            }
        }

        /// <summary>
        /// Returns true if character has an eligible main-hand weapon in right hand but CurrentWeapon is not properly synced.
        /// </summary>
        public static bool NeedsMainHandCurrentWeaponSync(Character character)
        {
            try
            {
                if (character == null || character.IsDead || character.Inventory?.Equipment == null)
                    return false;

                EquipmentSlot rightSlot = character.Inventory.Equipment.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                Weapon rightWeapon = rightSlot?.EquippedItem as Weapon;
                if (rightWeapon == null || !IsEligibleMainHandCurrentWeapon(rightWeapon))
                    return false;

                Weapon current = character.CurrentWeapon;
                if (current == null)
                    return true;

                return current != rightWeapon && !(current.ItemID == rightWeapon.ItemID && current.UID == rightWeapon.UID);
            }
            catch
            {
                return false;
            }
        }

        private static void VerifyRestoredSkills(EnemySpawnRecord record, Character character)
        {
            try
            {
                if (record?.LearnedSkillItemIds == null || character?.Inventory?.SkillKnowledge == null)
                    return;

                bool restoreSkillsEnabled = true;
                try { restoreSkillsEnabled = EnemiesConfigs.RestoreSkillsEnabled?.Value ?? true; } catch { restoreSkillsEnabled = true; }

                HashSet<int> savedSkillIds = new HashSet<int>();
                foreach (int skillId in record.LearnedSkillItemIds)
                {
                    if (skillId > 0)
                        savedSkillIds.Add(skillId);
                }

                int missing = 0;
                foreach (int skillId in savedSkillIds)
                {
                    if (!character.Inventory.SkillKnowledge.IsItemLearned(skillId))
                        missing++;
                }

                if (missing > 0)
                {
                    RestoreDiagnostics.Breadcrumb("restore-skills-verify-missing", character.UID, $"missing={missing} total={savedSkillIds.Count} restoreSkillsEnabled={restoreSkillsEnabled}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@VerifyRestoredSkills missing uid='{character.UID}' missing={missing} total={savedSkillIds.Count} restoreSkillsEnabled={restoreSkillsEnabled}");
#endif
                }
                else
                {
                    RestoreDiagnostics.Breadcrumb("restore-skills-verify-ok", character.UID, $"total={savedSkillIds.Count} restoreSkillsEnabled={restoreSkillsEnabled}");
                }
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-skills-verify-error", character?.UID, $"err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@VerifyRestoredSkills failed uid='{character?.UID}': {ex.Message}");
#endif
            }
        }

        private static Dictionary<int, int> BuildDesiredEquipmentMap(EnemySpawnRecord record)
        {
            Dictionary<int, int> desiredBySlot = new Dictionary<int, int>();
            if (record?.EquippedItems == null)
                return desiredBySlot;

            foreach (EnemySpawnEquipmentEntry entry in record.EquippedItems)
            {
                try
                {
                    if (entry == null || entry.ItemId <= 0)
                        continue;

                    desiredBySlot[entry.SlotId] = entry.ItemId;
                }
                catch
                {
                    // ignore malformed entry
                }
            }

            return desiredBySlot;
        }

        public static void ApplySkills(EnemySpawnRecord record, Character character)
        {
            IEnumerator routine = ApplySkillsCoroutine(record, character);
            while (MoveNextSafe(routine, "skills-sync", record, character))
            {
                // sync fallback: no frame yield
            }
        }

        public static IEnumerator ApplySkillsCoroutine(EnemySpawnRecord record, Character character)
        {
            return ApplySkillsCoroutine(record, character, deferCombatFinalize: false, needsCombatFinalize: null);
        }

        public static IEnumerator ApplySkillsCoroutine(EnemySpawnRecord record, Character character, bool deferCombatFinalize, bool[] needsCombatFinalize)
        {
            if (record == null || character?.Inventory?.SkillKnowledge == null || record.LearnedSkillItemIds == null)
                yield break;

            bool restoreSkillsEnabled = true;
            try { restoreSkillsEnabled = EnemiesConfigs.RestoreSkillsEnabled?.Value ?? true; } catch { restoreSkillsEnabled = true; }
            if (!restoreSkillsEnabled)
            {
                if (needsCombatFinalize != null && needsCombatFinalize.Length > 0)
                    needsCombatFinalize[0] = false;
                RestoreDiagnostics.Breadcrumb("restore-skills-skip-disabled", character.UID, $"count={record.LearnedSkillItemIds.Count} scene={record.SceneName}");
                yield break;
            }

            HashSet<int> aiEligibleSkillIds = EnemySkillsManager.Instance.GetRestoreEligibleSkillIds(record, record.LearnedSkillItemIds);
#if DEBUG
            try
            {
                int aiIneligible = 0;
                for (int i = 0; i < record.LearnedSkillItemIds.Count; i++)
                {
                    int id = record.LearnedSkillItemIds[i];
                    if (id > 0 && !aiEligibleSkillIds.Contains(id))
                        aiIneligible++;
                }

                if (aiIneligible > 0)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine AI-ineligible skills uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' wave='{record.WaveType}' aiIneligible={aiIneligible} aiEligible={aiEligibleSkillIds.Count} saved={record.LearnedSkillItemIds.Count} (preserved in SkillKnowledge, not AI-attached)");
                    RestoreDiagnostics.Breadcrumb("restore-skill-filter-apply", character.UID, $"wave={record.WaveType} aiIneligible={aiIneligible} aiEligible={aiEligibleSkillIds.Count}");
                }
            }
            catch { /* debug only */ }
#endif

            int managedAliveEnemiesInScene = EnemySpawnThrottle.GetManagedAliveEnemiesInActiveScene();
            float throttleDelay = EnemySpawnThrottle.GetDelaySeconds(managedAliveEnemiesInScene);
            // Pass all saved skills: batch preserves all in SkillKnowledge and attaches only AI-eligible conditions.
            RestoreDiagnostics.Breadcrumb("restore-skills-before", character.UID, $"saved={record.LearnedSkillItemIds.Count} aiEligible={aiEligibleSkillIds.Count} scene={record.SceneName} defer={deferCombatFinalize} delay={throttleDelay:F3}s sceneEnemies={managedAliveEnemiesInScene}");

            if (!IsAlive(character))
                yield break;

            if (throttleDelay > 0f)
                yield return new WaitForSeconds(throttleDelay);

            if (!IsAlive(character))
                yield break;

            int[] batchResult = new int[2];
            IEnumerator batchRoutine = null;
            try
            {
                // Batch apply: preserve all saved skills in SkillKnowledge; attach only AI-eligible conditions.
                batchRoutine = EnemySkillsManager.Instance.RestoreSkillsBatchCoroutine(
                    character,
                    record.LearnedSkillItemIds,
                    "restore-skill",
                    deferCombatFinalize,
                    batchResult,
                    managedAliveEnemiesInScene);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                yield break;
            }

            while (MoveNextSafe(batchRoutine, "skills-batch", record, character))
                yield return batchRoutine.Current;

            try
            {
                if (needsCombatFinalize != null && needsCombatFinalize.Length > 0)
                    needsCombatFinalize[0] = batchResult.Length > 1 && batchResult[1] == 1;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine finalize-flag failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }

            RestoreDiagnostics.Breadcrumb("restore-skills-after", character.UID, $"scene={record.SceneName}");
            yield return null;
        }

        private static string UnequipSlot(EquipmentSlot slot)
        {
            try
            {
                if (slot == null || !slot.HasItemEquipped)
                    return null;

                Equipment equipped = slot.EquippedItem;
                string uid = equipped?.UID;
                int itemId = equipped?.ItemID ?? 0;
#if DEBUG
                RestoreDiagnostics.Breadcrumb("restore-equip-unequip-before", equipped?.OwnerCharacter?.UID, $"slot={slot.SlotType} itemId={itemId} itemUid={uid ?? "null"}");
#endif
                try
                {
                    slot.Unequip();
                }
                catch (Exception ex)
                {
                    _ = ex;
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@UnequipSlot failed unequip slot {slot.SlotType} itemId={itemId} uid='{uid}': {ex.Message}");
#endif
                }

#if DEBUG
                RestoreDiagnostics.Breadcrumb("restore-equip-unequip-after", equipped?.OwnerCharacter?.UID, $"slot={slot.SlotType} itemId={itemId} itemUid={uid ?? "null"} stillEquipped={slot.HasItemEquipped}");
#endif
                return uid;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@UnequipSlot failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return null;
            }
        }

        private static void UnequipAndDestroy(EquipmentSlot slot)
        {
            string uid = UnequipSlot(slot);
            if (!string.IsNullOrEmpty(uid))
                SafeDestroyItemUid(uid);
        }

        private static void TryEquipItem(Character character, int slotId, int itemId, string recordUid)
        {
            Item generatedItem = null;
            try
            {
                if (!IsAlive(character) || character.Inventory?.Equipment == null)
                    return;

                EquipmentSlot targetSlot = character.Inventory.Equipment.GetMatchingSlot((EquipmentSlot.EquipmentSlotIDs)slotId);
                if (targetSlot == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem no slot uid='{character.UID}' recordUid='{recordUid}' slot={slotId} item={itemId}");
#endif
                    return;
                }

                if (targetSlot.HasItemEquipped && targetSlot.EquippedItemID == itemId)
                    return;

                if (!TryGenerateRestoreItem(itemId, character, $"equip-slot-{slotId}", out generatedItem))
                    return;

                Equipment equipmentItem = generatedItem as Equipment;
                if (equipmentItem == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem generated non-equipment uid='{character.UID}' slot={slotId} item={itemId} type={generatedItem?.GetType().Name}");
#endif
                    SafeDestroyItem(generatedItem);
                    return;
                }

                if (targetSlot.HasItemEquipped && targetSlot.EquippedItemID != itemId)
                    UnequipAndDestroy(targetSlot);

                if (!targetSlot.HasItemEquipped)
                {
                    try
                    {
                        targetSlot.Equip(equipmentItem);
                    }
                    catch (Exception slotEquipEx)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem slot.Equip failed uid='{character?.UID}' slot={slotId} item={itemId}: {slotEquipEx.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(slotEquipEx.ToString());
#endif
                    }
                }

                if (!equipmentItem.IsEquipped)
                {
                    try
                    {
                        character.Inventory.EquipItem(equipmentItem, false);
                    }
                    catch (Exception equipEx)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem Inventory.EquipItem failed uid='{character?.UID}' slot={slotId} item={itemId}: {equipEx.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(equipEx.ToString());
#endif
                    }
                }

                if (!equipmentItem.IsEquipped)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem could not equip uid='{character?.UID}' recordUid='{recordUid}' slot={slotId} item={itemId}; destroying generated item");
                    SafeDestroyItem(equipmentItem);
                    return;
                }

                if (IsItemInPouch(character, equipmentItem) || !IsItemEquippedInSlot(targetSlot, equipmentItem))
                {
                    RestoreDiagnostics.Breadcrumb("restore-equip-verify-failed", character?.UID, $"slot={slotId} item={itemId} itemUid={equipmentItem.UID} inPouch={IsItemInPouch(character, equipmentItem)} slotHas={targetSlot?.EquippedItemID ?? -1} isEquipped={equipmentItem.IsEquipped}");
                    bool recovered = TryRecoverAndEquip(targetSlot, character, equipmentItem, slotId, recordUid);
                    if (!recovered)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem could not properly equip uid='{character?.UID}' recordUid='{recordUid}' slot={slotId} item={itemId} itemUid='{equipmentItem.UID}'; destroying generated item");
                        RestoreDiagnostics.Breadcrumb("restore-equip-failed", character?.UID, $"slot={slotId} item={itemId} itemUid={equipmentItem.UID}");
                        SafeDestroyItem(equipmentItem);
                        return;
                    }

                    RestoreDiagnostics.Breadcrumb("restore-equip-recovered", character?.UID, $"slot={slotId} item={itemId} itemUid={equipmentItem.UID}");
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem equipped uid='{character.UID}' recordUid='{recordUid}' slot={slotId} item={itemId} itemUid='{equipmentItem.UID}'");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem failed uid='{character?.UID}' recordUid='{recordUid}' slot={slotId} item={itemId}: {ex.Message}");
                SafeDestroyItem(generatedItem);
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static bool IsItemEquippedInSlot(EquipmentSlot slot, Equipment item)
        {
            try
            {
                if (slot == null || item == null)
                    return false;

                if (!slot.HasItemEquipped)
                    return false;

                if (slot.EquippedItem == item)
                    return true;

                return !string.IsNullOrEmpty(slot.EquippedItemUID) && slot.EquippedItemUID == item.UID;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryRecoverAndEquip(EquipmentSlot targetSlot, Character character, Equipment equipmentItem, int slotId, string recordUid)
        {
            try
            {
                if (targetSlot == null || character == null || equipmentItem == null)
                    return false;

                // Move out of pouch first - pouch hierarchy can make equip behave badly and risks loot contamination.
                if (IsItemInPouch(character, equipmentItem))
                {
                    Transform safeParent = character.Inventory?.transform ?? character.transform;
                    if (safeParent != null)
                    {
                        equipmentItem.ChangeParent(safeParent);
                        equipmentItem.transform.localPosition = Vector3.zero;
                    }
                }

                // If another item occupies the slot, unequip it.
                if (targetSlot.HasItemEquipped && !IsItemEquippedInSlot(targetSlot, equipmentItem))
                    UnequipAndDestroy(targetSlot);

                // Try slot equip first.
                if (!IsItemEquippedInSlot(targetSlot, equipmentItem))
                {
                    try { targetSlot.Equip(equipmentItem); }
                    catch (Exception ex)
                    {
                        RestoreDiagnostics.Breadcrumb("restore-equip-slot-equip-error", character.UID, $"slot={slotId} item={equipmentItem.ItemID} err={ex.GetType().Name}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryRecoverAndEquip slot.Equip failed uid='{character.UID}' slot={slotId} item={equipmentItem.ItemID}: {ex.Message}");
#endif
                    }
                }

                // Fallback to inventory equip.
                if (!IsItemEquippedInSlot(targetSlot, equipmentItem))
                {
                    try { character.Inventory.EquipItem(equipmentItem, false); }
                    catch (Exception ex)
                    {
                        RestoreDiagnostics.Breadcrumb("restore-equip-inventory-equip-error", character.UID, $"slot={slotId} item={equipmentItem.ItemID} err={ex.GetType().Name}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryRecoverAndEquip Inventory.EquipItem failed uid='{character.UID}' slot={slotId} item={equipmentItem.ItemID}: {ex.Message}");
#endif
                    }
                }

                bool ok = IsItemEquippedInSlot(targetSlot, equipmentItem) && !IsItemInPouch(character, equipmentItem);
                if (!ok)
                {
                    RestoreDiagnostics.Breadcrumb("restore-equip-recover-failed", character.UID, $"slot={slotId} item={equipmentItem.ItemID} inPouch={IsItemInPouch(character, equipmentItem)} slotHas={targetSlot.EquippedItemID} isEquipped={equipmentItem.IsEquipped}");
                }

                return ok;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryRecoverAndEquip failed uid='{character?.UID}' recordUid='{recordUid}' slot={slotId}: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static bool TryGenerateRestoreItem(int itemId, Character character, string context, out Item item)
        {
            item = null;
            try
            {
                if (itemId <= 0 || !IsAlive(character))
                    return false;

                ItemManager itemManager = ItemManager.Instance;
                if (itemManager == null)
                    return false;

                item = itemManager.GenerateItemNetwork(itemId);
                if (item == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateRestoreItem null uid='{character.UID}' context='{context}' itemId={itemId}");
#endif
                    return false;
                }

                SafeStageGeneratedItem(item, character, context);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateRestoreItem uid='{character.UID}' context='{context}' itemId={itemId} itemUid='{item.UID}' owner='{item.OwnerCharacter?.UID}'");
#endif
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateRestoreItem failed uid='{character?.UID}' context='{context}' itemId={itemId}: {ex.Message}");
                SafeDestroyItem(item);
                item = null;
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static void SafeStageGeneratedItem(Item item, Character character, string context)
        {
            try
            {
                if (item == null || character == null)
                    return;

                Transform parent = GetSafeStagingParent(character, context);
                if (parent == null)
                    return;

                item.ChangeParent(parent);
                item.transform.localPosition = Vector3.zero;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@SafeStageGeneratedItem failed uid='{character?.UID}' itemId={item?.ItemID} context='{context}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static Transform GetSafeStagingParent(Character character, string context)
        {
            try
            {
                if (character == null)
                    return null;

                bool isSkill = !string.IsNullOrEmpty(context) && context.IndexOf("skill", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isSkill)
                    return character.Inventory?.SkillKnowledge?.transform ?? character.Inventory?.transform ?? character.transform;

                // Never stage restore equipment in pouch: pouch contents can become lootable/dropped.
                return character.Inventory?.transform ?? character.transform;
            }
            catch
            {
                return character?.transform;
            }
        }

        private static bool IsItemInPouch(Character character, Item item)
        {
            try
            {
                if (character?.Inventory?.Pouch == null || item == null)
                    return false;

                Transform pouchTransform = character.Inventory.Pouch.transform;
                Transform current = item.transform;
                while (current != null)
                {
                    if (current == pouchTransform)
                        return true;
                    current = current.parent;
                }
            }
            catch
            {
                // ignore
            }

            return false;
        }

        private static void SafeDestroyItem(Item item)
        {
            try
            {
                if (item == null)
                    return;

                SafeDestroyItemUid(item.UID);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@SafeDestroyItem failed itemId={item?.ItemID}: {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void SafeDestroyItemUid(string uid)
        {
            try
            {
                if (string.IsNullOrEmpty(uid))
                    return;

#if DEBUG
                RestoreDiagnostics.Breadcrumb("restore-item-destroy-before", null, $"itemUid={uid}");
#endif
                ItemManager.Instance?.DestroyItem(uid);
#if DEBUG
                RestoreDiagnostics.Breadcrumb("restore-item-destroy-after", null, $"itemUid={uid}");
#endif
            }
            catch (Exception ex)
            {
#if DEBUG
                RestoreDiagnostics.Breadcrumb("restore-item-destroy-error", null, $"itemUid={uid} err={ex.GetType().Name}");
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@SafeDestroyItemUid failed uid='{uid}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static bool IsAlive(Character character)
        {
            try
            {
                return character != null && !character.IsDead;
            }
            catch
            {
                return false;
            }
        }
    }
}
