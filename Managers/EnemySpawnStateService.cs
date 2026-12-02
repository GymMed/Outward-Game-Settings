using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using global::OutwardGameSettings.Utility.Enemies.Fixers;
using global::OutwardGameSettings.Utility.Enemies.Restore;
using global::OutwardGameSettings.Utility.Enemies.Restore.Gates;
using global::OutwardGameSettings.Utility.Enemies.Restore.Models;
using global::OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using global::OutwardGameSettings.Utility.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    public static class EnemySpawnStateService
    {
        private static readonly System.Reflection.FieldInfo LoadedDeadField =
            typeof(Character).GetField("m_loadedDead", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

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
            catch (Exception ex)
            {
                LogService.LogException(ex, "IsCharacterReady probe failed");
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
                CapturePouch(record, character);
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@Capture uid='{character.UID}' scene='<unspecified>' hp={record.CurrentHealth:F1}/{record.MaxHealth:F1} eq={record.EquippedItems?.Count ?? 0} skills={record.LearnedSkillItemIds?.Count ?? 0} scale={record.ScaleX:F2},{record.ScaleY:F2},{record.ScaleZ:F2}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@Capture failed uid='{character?.UID}' scene='<unspecified>': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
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
            if (record == null || character == null)
                yield break;

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyCoroutine begin uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' scene='<unspecified>'");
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

            SafeStep(() => ReapplyWeaponDropPolicy(record, character), "weapon-drop-policy", record, character);

            yield return null;
            SafeStep(() => ApplyPouch(record, character), "pouch", record, character);

            if (!IsAlive(character))
                yield break;

            yield return null;

            IEnumerator skillsRoutine = ApplySkillsCoroutine(record, character);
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

                Vector3 scale = SanitizeScale(character.transform.localScale);
                record.ScaleX = scale.x;
                record.ScaleY = scale.y;
                record.ScaleZ = scale.z;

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

        public static void ApplyTransform(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                return;

            try
            {
                Vector3 position = new Vector3(record.PosX, record.PosY, record.PosZ);
                Quaternion rotation = GetSafeRotation(record, character.transform.rotation);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyTransform uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' pos={position} rot={rotation.eulerAngles} scale={GetRecordScale(record)}");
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
                    LogService.LogException(teleportEx, "teleport failed");
#endif
                    character.transform.SetPositionAndRotation(position, rotation);
                }

                ApplyScale(record, character);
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

        public static Vector3 GetRecordScale(EnemySpawnRecord record)
        {
            if (record == null)
                return Vector3.one;

            return SanitizeScale(new Vector3(record.ScaleX, record.ScaleY, record.ScaleZ));
        }

        private static Vector3 SanitizeScale(Vector3 scale)
        {
            float x = SanitizeScaleAxis(scale.x);
            float y = SanitizeScaleAxis(scale.y);
            float z = SanitizeScaleAxis(scale.z);
            return new Vector3(x, y, z);
        }

        private static float SanitizeScaleAxis(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0.001f)
                return 1f;
            return Mathf.Clamp(value, 0.1f, 10f);
        }

        private static void ApplyScale(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                return;

            try
            {
                character.transform.localScale = GetRecordScale(record);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyScale failed uid='{character?.UID}': {ex.Message}");
#else
                LogService.LogException(ex, "guarded");
#endif
            }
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
                        LogService.LogException(ex, "guarded");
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
                        LogService.LogException(ex, "guarded");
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

        public static void MarkLoadedDead(Character character, bool value)
        {
            try
            {
                if (character == null)
                    return;
                LoadedDeadField?.SetValue(character, value);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@MarkLoadedDead");
            }
        }

        public static IEnumerator RestoreDeadLootableCoroutine(EnemySpawnRecord record, Character character)
        {
            if (record == null || character == null)
                yield break;

            try
            {
                SafeStep(() => ApplyTransform(record, character), "dead-transform", record, character);
                yield return null;

                if (character == null)
                    yield break;

                SafeStep(() => EnsureLootableOnDeath(character), "dead-lootable", record, character);
                SafeStep(() => MarkLoadedDead(character, true), "dead-mark-loaded", record, character);

                try
                {
                    if (!character.IsDead)
                        character.Die(Vector3.zero, true);
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemySpawnStateService@RestoreDeadLootableCoroutine.Die");
                }

                yield return null;

                SafeStep(() => EnsureLootableOnDeath(character), "dead-lootable-post", record, character);
                SafeStep(() => ApplyPouch(record, character, clearExisting: true), "dead-pouch", record, character);
            }
            finally
            {
                // Keep record marked dead.
                if (record != null)
                    record.IsDead = true;
            }
        }

        private static void EnsureLootableOnDeath(Character character)
        {
            try
            {
                if (character == null)
                    return;

                LootableOnDeath lootable = character.GetComponentInChildren<LootableOnDeath>(true);
                if (lootable == null)
                    lootable = character.gameObject.AddComponent<LootableOnDeath>();

                lootable.m_character = character;
                lootable.DropWeapons = false;
                lootable.EnabledPouch = true;
                try
                {
                    var wasAlive = typeof(LootableOnDeath).GetField("m_wasAlive", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    wasAlive?.SetValue(lootable, false);
                }
                catch { }

                try
                {
                    character.Inventory?.MakeLootable(false, true, true, true);
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemySpawnStateService@EnsureLootableOnDeath.MakeLootable");
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@EnsureLootableOnDeath");
            }
        }

        public static void CapturePouch(EnemySpawnRecord record, Character character)
        {
            if (record == null)
                return;

            try
            {
                record.PouchItems.Clear();
                ItemContainer pouch = character?.Inventory?.Pouch;
                if (pouch == null)
                    return;

                List<Item> items = pouch.GetContainedItems();
                if (items == null)
                    return;

                foreach (Item item in items)
                {
                    if (item == null || item.ItemID <= 0)
                        continue;

                    record.PouchItems.Add(new EnemySpawnPouchItem
                    {
                        ItemId = item.ItemID,
                        Quantity = Mathf.Max(1, GetItemStackCount(item))
                    });
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@CapturePouch failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void ClearPouch(ItemContainer pouch)
        {
            try
            {
                if (pouch == null)
                    return;

                List<Item> items = pouch.GetContainedItems();
                if (items == null)
                    return;

                for (int i = 0; i < items.Count; i++)
                {
                    Item item = items[i];
                    if (item == null)
                        continue;

                    try
                    {
                        item.RemoveQuantity(item.RemainingAmount);
                    }
                    catch
                    {
                        try { ItemManager.Instance?.DestroyItem(item.UID); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@ClearPouch");
            }
        }

        public static void ApplyPouch(EnemySpawnRecord record, Character character, bool clearExisting = false)
        {
            if (record == null || character?.Inventory?.Pouch == null || record.PouchItems == null)
                return;

            if (!clearExisting && record.PouchItems.Count == 0)
                return;

            try
            {
                ItemContainer pouch = character.Inventory.Pouch;
                if (clearExisting)
                {
                    ClearPouch(pouch);
                }

                if (record.PouchItems.Count == 0)
                    return;

                HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<Item> currentItems = pouch.GetContainedItems();
                if (currentItems != null)
                {
                    foreach (Item current in currentItems)
                    {
                        if (current != null && current.ItemID > 0)
                            existing.Add(current.ItemID + ":" + Mathf.Max(1, GetItemStackCount(current)));
                    }
                }

                foreach (EnemySpawnPouchItem pouchItem in record.PouchItems)
                {
                    if (pouchItem == null || pouchItem.ItemId <= 0)
                        continue;

                    string key = pouchItem.ItemId + ":" + Mathf.Max(1, pouchItem.Quantity);
                    if (existing.Contains(key))
                        continue;

                    Item generated = null;
                    if (!TryGenerateOwnedItem(pouchItem.ItemId, character, "restore-pouch", out generated) || generated == null)
                        continue;

                    try
                    {
                        generated.ChangeParent(pouch.transform);
                        generated.transform.localPosition = Vector3.zero;
                        TrySetItemStackCount(generated, Mathf.Max(1, pouchItem.Quantity));
                    }
                    catch (Exception ex)
                    {
                        LogService.LogException(ex, $"EnemySpawnStateService@ApplyPouch failed uid='{character?.UID}' item={pouchItem.ItemId}");
                        SafeDestroyItem(generated);
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyPouch failed uid='{character?.UID}' recordUid='{record?.SpawnedCharacterUID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void ReapplyWeaponDropPolicy(EnemySpawnRecord record, Character character)
        {
            try
            {
                if (record == null || character == null)
                    return;

                int weaponId = GetEquippedMainWeaponId(character);
                int? defaultWeaponId = TryGetDefaultWeaponId(record);
                bool isRandomNonDefault = defaultWeaponId.HasValue && weaponId > 0 && weaponId != defaultWeaponId.Value;

                int partyGoldWorth = 0;
                try { partyGoldWorth = global::OutwardGameSettings.Utility.Helpers.CharacterHelpers.GetLobbiesSilverWorth(); } catch { partyGoldWorth = 0; }

                global::OutwardGameSettings.Utility.Enemies.Loot.Models.WeaponDropContext context = new global::OutwardGameSettings.Utility.Enemies.Loot.Models.WeaponDropContext
                {
                    Faction = character.Faction,
                    WeaponItemId = weaponId,
                    DefaultWeaponItemId = defaultWeaponId,
                    IsRandomizedWeapon = isRandomNonDefault,
                    PartyGoldWorth = partyGoldWorth
                };

                bool shouldDrop = global::OutwardGameSettings.Utility.Enemies.Loot.Policies.WeaponDropPolicy.Instance.ShouldDropWeapon(context);

                LootableOnDeath lootable = character.GetComponentInChildren<LootableOnDeath>(true);
                if (lootable != null)
                    lootable.DropWeapons = shouldDrop;

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ReapplyWeaponDropPolicy uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' weapon={weaponId} default={defaultWeaponId?.ToString() ?? "null"} randomNonDefault={isRandomNonDefault} drop={shouldDrop}");
#endif
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@ReapplyWeaponDropPolicy");
            }
        }

        private static int GetEquippedMainWeaponId(Character character)
        {
            try
            {
                CharacterEquipment equipment = character?.Inventory?.Equipment;
                if (equipment == null)
                    return 0;

                int[] slotIds = new int[]
                {
                    (int)EquipmentSlot.EquipmentSlotIDs.RightHand,
                    (int)EquipmentSlot.EquipmentSlotIDs.LeftHand
                };

                for (int i = 0; i < slotIds.Length; i++)
                {
                    EquipmentSlot slot = equipment.GetMatchingSlot((EquipmentSlot.EquipmentSlotIDs)slotIds[i]);
                    if (slot != null && slot.HasItemEquipped && slot.EquippedItemID > 0)
                        return slot.EquippedItemID;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@GetEquippedMainWeaponId");
            }

            return 0;
        }

        private static int? TryGetDefaultWeaponId(EnemySpawnRecord record)
        {
            try
            {
                if (record == null)
                    return null;

                string waveType = record.WaveType ?? string.Empty;
                if (waveType.IndexOf("TROGLODYTE", StringComparison.OrdinalIgnoreCase) < 0)
                    return null;

                if (TryGetTroglodyteTypeFromRecord(record, out global::OutwardGameSettings.Utility.Enums.TroglodyteTypes type)
                    && global::OutwardGameSettings.Utility.Enums.TroglodyteTypesHelper.types.TryGetValue(type, out global::OutwardGameSettings.Utility.Enemies.Data.TroglodyteTypeData data))
                {
                    return data.WeaponId;
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@TryGetDefaultWeaponId");
            }

            return null;
        }

        private static bool TryGetTroglodyteTypeFromRecord(EnemySpawnRecord record, out global::OutwardGameSettings.Utility.Enums.TroglodyteTypes type)
        {
            type = global::OutwardGameSettings.Utility.Enums.TroglodyteTypes.Simple;
            try
            {
                string name = record?.SpawnName ?? string.Empty;
                foreach (global::OutwardGameSettings.Utility.Enums.TroglodyteTypes candidate in Enum.GetValues(typeof(global::OutwardGameSettings.Utility.Enums.TroglodyteTypes)))
                {
                    if (name.IndexOf(candidate.ToString(), StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        type = candidate;
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@TryGetTroglodyteTypeFromRecord");
            }

            return false;
        }

        public static void ApplyVitals(EnemySpawnRecord record, Character character)
        {
            if (record == null || character?.Stats == null)
                return;

            try
            {
                // Burnt health shrinks ActiveMaxHealth. Clear it before restoring the saved
                // health ratio so the clamp uses the real maximum, not a burnt-down one.
                try
                {
                    float burntHealth = character.Stats.BurntHealth;
                    if (burntHealth > 0f)
                    {
                        character.Stats.RestoreBurntHealth(burntHealth, false);
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyVitals clearedBurntHealth uid='{character.UID}' amount={burntHealth:F1}");
#endif
                    }
                }
                catch (Exception burntEx)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyVitals clearBurntHealth failed uid='{character?.UID}': {burntEx.Message}");
#else
                    LogService.LogException(burntEx, "clearBurntHealth failed");
#endif
                }

                float currentBase = character.Stats.BaseMaxHealth;
                float currentMax = character.Stats.MaxHealth;
                float baseToApply = record.MaxHealth;

                if (baseToApply > 0f)
                {
                    // Guard against legacy compounded saves where effective MaxHealth was persisted as BaseMaxHealth.
                    float saneCap = Mathf.Max(1000f, currentBase * 10f, currentMax * 10f);
                    if (currentBase > 0f && baseToApply > saneCap)
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyVitals clamped inflated max uid='{character.UID}' record={baseToApply:F1} currentBase={currentBase:F1} currentMax={currentMax:F1} cap={saneCap:F1}");
#endif
                        baseToApply = currentBase;
                    }

                    character.Stats.BaseMaxHealth = Mathf.Max(1f, baseToApply);
                }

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

                try
                {
                    int slotKey = (int)slotId;
                    EquipmentSlot slot = character.Inventory?.Equipment?.GetMatchingSlot(slotId);
                    if (slot == null)
                        continue;

                    desiredBySlot.TryGetValue(slotKey, out int desiredItemId);

                    if (slot.HasItemEquipped && desiredItemId > 0 && slot.EquippedItemID == desiredItemId)
                        continue;

                    if (!desiredBySlot.ContainsKey(slotKey))
                    {
                        // Do NOT strip original template/unmapped equipment. Only reconcile slots
                        // that have a validated saved replacement. Preserve original model.
                        continue;
                    }

                    // Do not unequip/destroy here. TryEquipItem unequips only a slot once a
                    // validated replacement exists, and preserves original on failure.
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplyEquipmentCoroutine unequip failed uid='{character?.UID}' slot='{slotId}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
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
                    EquipmentSlot slot = character.Inventory?.Equipment?.GetMatchingSlot((EquipmentSlot.EquipmentSlotIDs)pair.Key);
                    if (slot != null && slot.HasItemEquipped && slot.EquippedItemID == pair.Value)
                        continue;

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
                catch (Exception ex)
                {
                    // cannot silently drop; report and skip malformed entry
                    LogService.LogException(ex, "malformed equipment entry in saved map");
                }
            }

            return desiredBySlot;
        }

        private static bool IsTemplateMappedEquipmentSlot(EquipmentSlot.EquipmentSlotIDs slotId)
        {
            switch (slotId)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                case EquipmentSlot.EquipmentSlotIDs.Back:
                case EquipmentSlot.EquipmentSlotIDs.RightHand:
                case EquipmentSlot.EquipmentSlotIDs.LeftHand:
                    return true;
                default:
                    return false;
            }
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
            if (record == null || character?.Inventory?.SkillKnowledge == null || record.LearnedSkillItemIds == null)
                yield break;

            // Part-2 gate: reading stored EnemySpawns skills can be disabled (e.g. a 3rd-party
            // mod shipping its own skill-restore workaround). Default true.
            if (!(EnemySpawnsConfigs.RestoreStoredSkills?.Value ?? true))
            {
                LogService.LogInfo($"stored skills restore disabled (RestoreStoredSkills=false); skipping {record.LearnedSkillItemIds.Count} stored skills uid='{record.SpawnedCharacterUID}'");
                yield break;
            }

            if (!TryClaimRestoreSkillApply(character))
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine skipped duplicate uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}'");
#endif
                yield break;
            }

            int savedCount = record.LearnedSkillItemIds.Count;
#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine begin uid='{character.UID}' recordUid='{record.SpawnedCharacterUID}' saved={savedCount} sepInstalled={EnemyModCompatibility.IsSepInstalled} fixers='{EnemyModCompatibility.DescribeSepCharacterFixers(character)}'");
#endif

            // Saved skills are OGS's responsibility, but AI roots and skill state are stabilized by
            // SideLoader/SEP for a short window after spawn. Claim the character first, then wait
            // for that window to close using component names and AI-root stability.
            SepSettleState settle = new SepSettleState();
            IEnumerator settleRoutine = WaitForSepSettlement(character, settle);
            while (MoveNextSafe(settleRoutine, "skills-sep-settle", record, character))
                yield return settleRoutine.Current;

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine sepSettle uid='{character.UID}' settled={settle.Settled} sepDetected={settle.SepDetected} elapsed={settle.Elapsed:F2}s stable={settle.StableSeconds:F2}s pendingSepSkill={settle.SawPendingSepSkill} sepSkillMarker={EnemyModCompatibility.HasSepSkillSetupMarker(character)} reason='{settle.Reason}'");
#endif

            if (!IsAlive(character) || character.Inventory?.SkillKnowledge == null)
                yield break;

            CharacterSkillKnowledge skillKnowledge = character.Inventory.SkillKnowledge;
            int attached = 0;
            int skippedLearned = 0;
            int failed = 0;

            for (int i = 0; i < savedCount; i++)
            {
                if (!IsAlive(character) || character.Inventory?.SkillKnowledge == null)
                    yield break;

                int skillId = record.LearnedSkillItemIds[i];
                if (skillId <= 0)
                    continue;

                try
                {
                    if (skillKnowledge.IsItemLearned(skillId))
                    {
                        skippedLearned++;
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine skippedLearned uid='{character.UID}' skillId={skillId}");
#endif
                        continue;
                    }

                    // Keep the original spawn-time ownership path intact: it parents the generated
                    // skill under SkillKnowledge and wires AICSkillAvailable/AIEUseSkill into the AI.
                    // Gate: cannot attach -> log error + skip (handled inside SetSkill).
                    SkillAttachResult result = EnemySkillsManager.Instance.SetSkill(character, skillId);
                    if (result.Attached)
                    {
                        attached++;
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine attached uid='{character.UID}' skillId={skillId}");
#endif
                    }
                    else
                    {
                        failed++;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    LogService.LogException(ex, $"attach failed uid='{character?.UID}' skillId={skillId}");
                }

                if ((i & 1) == 1)
                    yield return null;
            }

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemySpawnStateService@ApplySkillsCoroutine end uid='{character.UID}' attached={attached} skippedLearned={skippedLearned} failed={failed} learned={character.Inventory?.SkillKnowledge?.GetLearnedItems()?.Count ?? 0}");
#endif
        }

        private static bool TryClaimRestoreSkillApply(Character character)
        {
            try
            {
                if (character == null || character.gameObject == null)
                    return false;

                if (character.GetComponent<EnemySkillRestoreMarker>() != null)
                    return false;

                character.gameObject.AddComponent<EnemySkillRestoreMarker>();
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryClaimRestoreSkillApply failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static IEnumerator WaitForSepSettlement(Character character, SepSettleState state)
        {
            if (state == null)
                yield break;

            state.SepDetected = EnemyModCompatibility.IsSepInstalled || EnemyModCompatibility.HasSepCharacterFixers(character);

            const float maxSettleSeconds = 3f;
            const int maxSettleFrames = 600;
            float requiredStableSeconds = state.SepDetected ? 1f : 0.15f;
            AIRoot previousRoot = null;
            float stableSeconds = 0f;
            int frames = 0;

            while (state.Elapsed < maxSettleSeconds && frames < maxSettleFrames)
            {
                frames++;
                if (!IsAlive(character) || character.Inventory?.SkillKnowledge == null)
                {
                    state.Reason = "unusable";
                    yield break;
                }

                float delta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                AIRoot aiRoot = GetAiStatesRoot(character);
                bool pendingSepSkill = EnemyModCompatibility.HasPendingSepSkillSetup(character);
                bool loading = NetworkLevelLoader.Instance != null && !NetworkLevelLoader.Instance.IsOverallLoadingDone;
                bool rootReady = aiRoot != null && aiRoot.gameObject.activeInHierarchy && aiRoot == previousRoot;

                if (pendingSepSkill)
                    state.SawPendingSepSkill = true;

                if (pendingSepSkill || loading || !rootReady)
                {
                    stableSeconds = 0f;
                    state.StableSeconds = 0f;
                    if (pendingSepSkill)
                        state.Reason = "pending-sep-skill";
                    else if (loading)
                        state.Reason = "loading";
                    else
                        state.Reason = aiRoot == null ? "no-ai-root" : "ai-root-changing";
                }
                else
                {
                    stableSeconds += delta;
                    state.StableSeconds = stableSeconds;
                    state.Reason = "stable";
                }

                previousRoot = aiRoot;
                state.Elapsed += delta;

                if (stableSeconds >= requiredStableSeconds)
                {
                    state.Settled = true;
                    yield break;
                }

                yield return null;
            }

            state.Reason = state.SawPendingSepSkill ? "pending-sep-skill-timeout" : "timeout";
        }

        private static AIRoot GetAiStatesRoot(Character character)
        {
            try
            {
                CharacterAI characterAi = character?.GetComponentInChildren<CharacterAI>();
                return characterAi?.AIStatesRoot;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "GetAiStatesRoot failed");
                return null;
            }
        }

        private sealed class SepSettleState
        {
            public bool Settled;
            public bool SepDetected;
            public bool SawPendingSepSkill;
            public float Elapsed;
            public float StableSeconds;
            public string Reason = "not-run";
        }

        /// <summary>
        /// Unequip only; does NOT destroy original equipment/model. Callers must only call after a
        /// validated replacement is ready, and restore original on failure.
        /// </summary>
        private static void UnequipOnly(EquipmentSlot slot)
        {
            try
            {
                if (slot == null || !slot.HasItemEquipped)
                    return;

                slot.Unequip();
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "UnequipOnly failed");
            }
        }

        /// <summary>Equipment restoration gate (DIP, OCP).</summary>
        public static IEquipmentRestoreGate EquipmentRestoreGate { get; set; } = new EquipmentRestoreGate();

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

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem begin uid='{character.UID}' recordUid='{recordUid}' slot={slotId} item={itemId}");
#endif

                if (!TryGenerateOwnedItem(itemId, character, $"equip-slot-{slotId}", out generatedItem))
                    return;

                Equipment equipmentItem = generatedItem as Equipment;
                if (equipmentItem == null)
                {
                    // "certain type": restoring a non-Equipment item would break/crash; error + skip.
                    LogService.LogError($"generated non-equipment uid='{character.UID}' slot={slotId} item={itemId} type={generatedItem?.GetType().Name}; skipping");
                    SafeDestroyItem(generatedItem);
                    return;
                }

                // Part-1 gate: restoring that weapon/equipment is certain type + slot-compatible + can equip.
                EquipmentRestoreDecision restoreDecision = EquipmentRestoreGate.Evaluate(new EquipmentRestoreContext
                {
                    Slot = (EquipmentSlot.EquipmentSlotIDs)slotId,
                    ItemId = itemId,
                    RecordUid = recordUid,
                    Character = character,
                    Equipment = equipmentItem,
                    Prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(itemId.ToString())
                });

                if (!restoreDecision.Allowed)
                {
                    LogService.LogError($"cannot restore equipment uid='{character.UID}' slot={slotId} item={itemId}; skipping: {restoreDecision.Reason}");
                    SafeDestroyItem(generatedItem);
                    return;
                }

                if (generatedItem.OwnerCharacter != character)
                {
                    try
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem TakeItem uid='{character.UID}' slot={slotId} item={itemId} itemUid='{generatedItem.UID}'");
#endif
                        character.Inventory.TakeItem(generatedItem, false);
                    }
                    catch (Exception takeEx)
                    {
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem TakeItem failed uid='{character?.UID}' slot={slotId} item={itemId}: {takeEx.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(takeEx.ToString());
#endif
                    }
                }

                if (targetSlot.HasItemEquipped && targetSlot.EquippedItemID != itemId)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem UnequipOnly uid='{character.UID}' slot={slotId} current={targetSlot.EquippedItemID} desired={itemId}");
#endif
                    UnequipOnly(targetSlot);
                }

                if (!targetSlot.HasItemEquipped)
                {
                    try
                    {
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem slot.Equip uid='{character.UID}' slot={slotId} item={itemId} itemUid='{equipmentItem.UID}'");
#endif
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
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryEquipItem Inventory.EquipItem uid='{character.UID}' slot={slotId} item={itemId} itemUid='{equipmentItem.UID}'");
#endif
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

        private static bool TryGenerateOwnedItem(int itemId, Character character, string context, out Item item)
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
                    OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateOwnedItem null uid='{character.UID}' context='{context}' itemId={itemId}");
#endif
                    return false;
                }

                SafeParentGeneratedItem(item, character);

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateOwnedItem uid='{character.UID}' context='{context}' itemId={itemId} itemUid='{item.UID}' owner='{item.OwnerCharacter?.UID}'");
#endif
                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@TryGenerateOwnedItem failed uid='{character?.UID}' context='{context}' itemId={itemId}: {ex.Message}");
                SafeDestroyItem(item);
                item = null;
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static void SafeParentGeneratedItem(Item item, Character character)
        {
            try
            {
                if (item == null || character == null)
                    return;

                Transform parent = character.Inventory?.Pouch?.transform
                    ?? character.Inventory?.transform
                    ?? character.transform;

                if (parent == null)
                    return;

                // Prevent generated restore items from lingering at world origin if take/equip fails.
                item.ChangeParent(parent);
                item.transform.localPosition = Vector3.zero;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@SafeParentGeneratedItem failed uid='{character?.UID}' itemId={item?.ItemID}: {ex.Message}");
#else
                LogService.LogException(ex, "guarded");
#endif
            }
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
                LogService.LogException(ex, "guarded");
#endif
            }
        }

        private static void SafeDestroyItemUid(string uid)
        {
            try
            {
                if (string.IsNullOrEmpty(uid))
                    return;

                ItemManager.Instance?.DestroyItem(uid);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnStateService@SafeDestroyItemUid failed uid='{uid}': {ex.Message}");
#else
                LogService.LogException(ex, "guarded");
#endif
            }
        }

        private static int GetItemStackCount(Item item)
        {
            try
            {
                if (item == null)
                    return 1;

                return Mathf.Max(1, item.RemainingAmount);
            }
            catch
            {
                return 1;
            }
        }

        private static void TrySetItemStackCount(Item item, int quantity)
        {
            try
            {
                if (item == null)
                    return;

                int amount = Mathf.Max(1, quantity);
                item.RemainingAmount = amount;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemySpawnStateService@TrySetItemStackCount");
            }
        }

        private static bool IsAlive(Character character)
        {
            try
            {
                return character != null && !character.IsDead;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "IsAlive probe failed");
                return false;
            }
        }
    }
}
