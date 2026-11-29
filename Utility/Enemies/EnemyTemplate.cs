using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Skills;
using OutwardGameSettings.Utility.Enums;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies
{
    public class EnemyTemplate
    {
        public string Name { get; set; }
        public SL_Character Template { get; set; }

        public bool CharacterExists { get => Character != null; }
        public Character Character;
        public SL_Character.VisualData VisualData = null;
        public SL_CharacterAI AI = null;

        public bool AddCombatAI;
        public bool CanDodge;
        public bool CanBlock;
        public int? Health = null;

        public Vector3 SpawnPosition;

        public HashSet<int> SkillsIds { get; set; } = new();

        public AIClassTypes AIType = AIClassTypes.Warrior;

        /// <summary>True when this template is being spawned to restore a persisted enemy record.</summary>
        public bool IsRestoreSpawn { get; protected set; }

        public void DestroyCharacter()
        {
            CustomCharacters.DestroyCharacterRPC(Character);
        }

        /// <summary>
        /// Prepares template data from a persisted spawn record. No randomization; uses saved state.
        /// </summary>
        public virtual void PrepareRestoreSpawn(EnemySpawnRecord record)
        {
            if (record == null || Template == null)
                return;

            IsRestoreSpawn = true;

            if (!string.IsNullOrEmpty(record.SpawnName))
            {
                Name = record.SpawnName;
                Template.Name = record.SpawnName;
            }

            SpawnPosition = new Vector3(record.PosX, record.PosY, record.PosZ);
            AIType = ResolveRestoreAIType(record);
            Template.Scale = EnemySpawnStateService.GetRecordScale(record);

            // Restore order: health -> equipment -> skills. Equipment must be on template before skill/AI setup.
            if (record.MaxHealth > 0f)
            {
                float baseHealth = record.MaxHealth;
                float templateBase = 100f;
                if (Template.Health > 0f)
                    templateBase = (float)Template.Health;
                else if (Health.HasValue && Health.Value > 0)
                    templateBase = Health.Value;

                // Legacy guard: old saves persisted effective MaxHealth as BaseMaxHealth.
                if (templateBase > 0f && baseHealth > templateBase * 20f && baseHealth > 1000f)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyTemplate@PrepareRestoreSpawn clamped inflated max name='{Name}' uid='{record.SpawnedCharacterUID}' record={baseHealth:F1} templateBase={templateBase:F1}");
#endif
                    baseHealth = templateBase;
                }

                int maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseHealth));
                Template.Health = maxHealth;
                Health = maxHealth;
            }

            ApplyRestoreEquipment(record);

            // Restore saved learned skills into template so normal OnSpawn/AddSkills uses proven path.
            // Filter to fresh-spawn-equivalent eligibility so restore matches wave-spawned state.
            SkillsIds.Clear();
            HashSet<int> restoreSkills = BuildRestoreSkillSet(record);
            if (restoreSkills != null)
                SkillsIds.UnionWith(restoreSkills);
        }

        /// <summary>
        /// Spawns character using normal SideLoader/template route, but with saved record data instead of randomization.
        /// </summary>
        public virtual void SpawnRestored(EnemySpawnRecord record)
        {
            if (record == null)
                return;

            PrepareRestoreSpawn(record);
            SpawnOrReset(record.SpawnedCharacterUID);
        }

        /// <summary>
        /// Fresh-spawn equivalence policy. Skeleton templates generate weapon-type-only skills; Bandit/Ghost/Trog allow weaponless.
        /// </summary>
        protected virtual bool AllowRestoreWeaponlessPoolSkills => true;

        protected virtual HashSet<int> BuildRestoreSkillSet(EnemySpawnRecord record)
        {
            // Preserve all saved learned skills in SkillKnowledge (no save/data loss), but only
            // AI-attach compatible ones as combat conditions. The batch attach path enforces
            // AI eligibility via GetRestoreEligibleSkillIds/FilterRestoreSkillIds.
            HashSet<int> result = new HashSet<int>();
            if (record?.LearnedSkillItemIds == null || record.LearnedSkillItemIds.Count == 0)
                return result;

            for (int i = 0; i < record.LearnedSkillItemIds.Count; i++)
            {
                int id = record.LearnedSkillItemIds[i];
                if (id > 0)
                    result.Add(id);
            }

            HashSet<int> requiredTypeNeeds = GetRestoreRequiredTypeNeedSkillIds(record);
            foreach (int id in requiredTypeNeeds)
            {
                if (id > 0)
                    result.Add(id);
            }

#if DEBUG
            try
            {
                List<Weapon.WeaponType> equippedWeaponTypes = GetRestoreEquippedWeaponTypes(record);
                bool allowWeaponless = AllowRestoreWeaponlessPoolSkills;
                HashSet<int> aiEligible = EnemySkillsManager.Instance.FilterRestoreSkillIds(
                    result, equippedWeaponTypes, allowWeaponless, requiredTypeNeeds);
                List<int> aiIneligible = new List<int>();
                foreach (int id in result)
                {
                    if (!aiEligible.Contains(id))
                        aiIneligible.Add(id);
                }
                if (aiIneligible.Count > 0)
                {
                    OutwardGameSettings.LogMessage(
                        $"EnemyTemplate@BuildRestoreSkillSet uid='{record.SpawnedCharacterUID}' wave='{record.WaveType}' ai='{record.AIType}' allowWeaponless={allowWeaponless} knowledge={result.Count} aiEligible={aiEligible.Count} aiIneligible=[{string.Join(",", aiIneligible)}]");
                    RestoreDiagnostics.Breadcrumb("restore-skill-filter", record.SpawnedCharacterUID,
                        $"wave={record.WaveType} ai={record.AIType} knowledge={result.Count} aiEligible={aiEligible.Count} aiIneligible={aiIneligible.Count}");
                }
            }
            catch { /* debug only */ }
#endif

            return result;
        }

        protected virtual List<Weapon.WeaponType> GetRestoreEquippedWeaponTypes(EnemySpawnRecord record)
        {
            return EnemySkillsManager.GetEquippedWeaponTypesFromRecord(record);
        }

        protected virtual HashSet<int> GetRestoreRequiredTypeNeedSkillIds(EnemySpawnRecord record)
        {
            return EnemySkillsManager.GetRequiredTypeNeedSkillIds(ResolveRestoreAIType(record));
        }

        protected virtual void ApplyRestoreEquipment(EnemySpawnRecord record)
        {
            if (record?.EquippedItems == null || Template == null)
                return;

            // Clear template equipment IDs first so restore is authoritative.
            Template.Weapon_ID = null;
            Template.Shield_ID = null;
            Template.Helmet_ID = null;
            Template.Chest_ID = null;
            Template.Boots_ID = null;
            Template.Backpack_ID = null;

            for (int i = 0; i < record.EquippedItems.Count; i++)
            {
                EnemySpawnEquipmentEntry entry = record.EquippedItems[i];
                if (entry == null || entry.ItemId <= 0)
                {
#if DEBUG
                    if (entry != null && entry.ItemId <= 0)
                        OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipment skip invalid entry slot={entry.SlotId} itemId={entry.ItemId} name='{Name}' uid='{record?.SpawnedCharacterUID}'");
#endif
                    continue;
                }

                ApplyRestoreEquipmentSlot(entry.SlotId, entry.ItemId);
            }

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipment applied name='{Name}' uid='{record?.SpawnedCharacterUID}' weapon={Template.Weapon_ID} shield={Template.Shield_ID} helm={Template.Helmet_ID} chest={Template.Chest_ID} boots={Template.Boots_ID} backpack={Template.Backpack_ID} entries={record.EquippedItems.Count}");
#endif
        }

        protected virtual AIClassTypes ResolveRestoreAIType(EnemySpawnRecord record)
        {
            try
            {
                if (record != null && !string.IsNullOrEmpty(record.AIType)
                    && Enum.TryParse(record.AIType, true, out AIClassTypes parsed))
                {
                    return parsed;
                }
            }
            catch
            {
                // ignore malformed saved value
            }

            try
            {
                string waveType = record?.WaveType ?? string.Empty;
                if (waveType.IndexOf("Gunner", StringComparison.OrdinalIgnoreCase) >= 0)
                    return AIClassTypes.Gunner;
                if (waveType.IndexOf("Archer", StringComparison.OrdinalIgnoreCase) >= 0)
                    return AIClassTypes.Archer;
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
                            return AIClassTypes.Gunner;
                        if (weapon.Type == Weapon.WeaponType.Bow || weapon.Type == Weapon.WeaponType.Arrow)
                            return AIClassTypes.Archer;
                    }
                }
            }
            catch
            {
                // ignore inference errors
            }

            return AIType;
        }

        // No restore-time fallback weapon injection. Keep restored combat identity faithful to the saved record.

        protected virtual void ApplyRestoreEquipmentSlot(int slotId, int itemId)
        {
            if (Template == null || itemId <= 0)
                return;

            EquipmentSlot.EquipmentSlotIDs slot = (EquipmentSlot.EquipmentSlotIDs)slotId;
            switch (slot)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                    Template.Helmet_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                    Template.Chest_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                    Template.Boots_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Back:
                    Template.Backpack_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.RightHand:
                    Template.Weapon_ID = itemId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.LeftHand:
                    Template.Shield_ID = itemId;
                    break;
                default:
                    // Quiver/other slots not represented by SL_Character simple fields.
                    // Post-spawn fallback can handle them if needed; avoid late churn in normal case.
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipmentSlot unmapped slot={slot} itemId={itemId} name='{Name}'");
#endif
                    break;
            }
        }

        public virtual void SpawnOrReset(string characterUid = null)
        {
            if (Template == null)
            {
                OutwardGameSettings.LogMessage("EnemyTemplate@SpawnOrReset null template!");
                return;
            }
            else
                Template.Unregister();

            Template.SaveType = CharSaveType.Scene;

            if (AddCombatAI)
            {
                switch(AIType)
                {
                    case AIClassTypes.Gunner:
                        {
                            Template.AI = new SL_CharacterAIGunnerRanged();
                            break;
                        }
                    case AIClassTypes.Archer:
                        {
                            Template.AI = new SL_CharacterAIBowRanged();
                            break;
                        }
                    case AIClassTypes.Warrior:
                    default:
                        {
                            Template.AI = new SL_CharacterAIMeleeFixed();
                            break;
                        }
                }

                Template.AI.CanBlock = this.CanBlock;
                Template.AI.CanDodge = this.CanDodge;
            }

            if (IsRestoreSpawn)
            {
                // Restore uses saved record data. Avoid random visuals/scale/equipment/stats churn.
                if (VisualData != null)
                    Template.CharacterVisualsData = VisualData;
                ApplyRestoreStats();
            }
            else
            {
                ApplyCharacterVisuals();
                ApplyRandomCharacterScale();
                ApplyEquipment();
                ApplyStats();
            }

            Template.LootableOnDeath = true;
            Template.DropPouchContents = true;

            Template.OnSpawn += (spawningChar, name) =>
            {
                try { Character = spawningChar ?? Character; } catch { /* ignore */ }
                AddTypeNeeds();
                ScheduleDeferredSkillSetup(spawningChar);
                DelayedStampAIConditions(spawningChar ?? Character);
#if DEBUG
                global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogSnapshot(
                    spawningChar ?? Character, IsRestoreSpawn ? "restore-spawn-onspawn" : "fresh-spawn-onspawn", AIType.ToString(), null);
#endif
            };

            if (CharacterExists)
            {
                CustomCharacters.DestroyCharacterRPC(Character);
                Template.Unregister();
            }

            SL.Log("EnemyTamplate@SpawnOrReset Spawning clone, AI: " + (Template.AI?.ToString() ?? "null"));

            try
            {
                string uid = characterUid ?? Template.UID ?? UID.Generate().Value;
                Template.UID = uid;
                Template.ApplyTemplate();
                Character = Template.Spawn(SpawnPosition, uid);
            }
            catch(Exception ex)
            {
                SL.Log($"EnemyTamplate@SpawnOrReset encountered an error: \"{ex.Message}\"");
            }
        }

        public virtual IEnumerator AddSkills()
        {
            // Deferred to avoid mutating AI during SideLoader/SEP spawn/fix windows.
            ScheduleDeferredSkillSetup(Character);
            yield break;
        }

        protected virtual void ScheduleDeferredSkillSetup(Character character = null)
        {
            try
            {
                Character target = character ?? Character;
                if (target == null || SkillsIds == null || SkillsIds.Count == 0)
                    return;

                List<int> skillIds = SkillsIds.Where(id => id > 0).Distinct().ToList();
                if (skillIds.Count == 0)
                    return;

                string context = IsRestoreSpawn ? "restore-spawn-template" : "set-skill-template";
                EnemySkillDeferredAttacher.Schedule(target, skillIds, context, IsRestoreSpawn);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemyTemplate@ScheduleDeferredSkillSetup failed uid='{(character ?? Character)?.UID}' name='{Name}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void DelayedStampAIConditions(Character character)
        {
            try
            {
                if (character == null)
                    return;

                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                    return;

                runner.StartCoroutine(DelayedStampAIConditionsRoutine(character));
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyTemplate@DelayedStampAIConditions failed uid='{character?.UID}': {ex.Message}");
#endif
            }
        }

        private static IEnumerator DelayedStampAIConditionsRoutine(Character character)
        {
            // Strict/quick: let SideLoader/AI initialize one frame, then stamp to prevent immediate condition firing.
            yield return null;

            if (character == null || character.IsDead)
                yield break;

            EnemyAIStabilizationService.StampConditions(character, "template-onspawn", EnemyAIStabilizationService.DefaultStampDelaySeconds);
        }

        public virtual void AddTypeNeeds()
        {
            switch(AIType)
            {
                case AIClassTypes.Archer:
                {
                    if (!EnemyEquipmentManager.Instance.GetRandomWeaponOfType(Weapon.WeaponType.Arrow, out WeaponData randomArrow))
                    {
                        OutwardGameSettings.LogMessage($"EnemyTemplate@AddTypeNeeds failed to retrieve Arrow!");
                        return;
                    }

                    Item arrows = (Item)ResourcesPrefabManager.Instance.GenerateItem(randomArrow.ItemId.ToString());

                    if (arrows == null)
                        return;

                    Character.Inventory.GenerateItem(arrows, 5, true);
                    break;
                }
                case AIClassTypes.Gunner:
                {
                    int bulletsId = 4400080;
                    Item bullets = (Item)ResourcesPrefabManager.Instance.GenerateItem(bulletsId.ToString());

                    if (bullets == null)
                        return;

                    Character.Inventory.GenerateItem(bullets, 5, true);

                    int fireReloadSkill = 8200600;
                    SkillsIds.Add(fireReloadSkill);
                    break;
                }
                default:
                    break;
            }
        }

        public virtual void ApplyStats()
        {
            if(Health != null)
                Template.Health = Health;
            else
                Template.Health = 100;

            Template.HealthRegen = 5;
        }

        /// <summary>
        /// Restore-safe stats: preserve saved max/current health applied later, but ensure type defaults like regen.
        /// </summary>
        protected virtual void ApplyRestoreStats()
        {
            if (Template == null)
                return;

            if (Template.HealthRegen <= 0)
                Template.HealthRegen = 5;
        }

        public virtual void ApplyCharacterVisuals()
        {
            if (VisualData != null)
            {
                Template.CharacterVisualsData = VisualData;
                return;
            }
        }

        public virtual void ApplyRandomCharacterScale()
        {
            float randomScale = UnityEngine.Random.Range(0.6f, 1.4f);

            Template.Scale = new Vector3(randomScale, randomScale, randomScale);
        }

        public virtual void ApplyEquipment(int forPriceAmount = 0)
        {
            return;
        }

        [Obsolete]
        public void Reset(Vector3 pos, bool newspawn)
        {
            SpawnOrReset();
        }
    }
}
