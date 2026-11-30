using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Enemies.Fixers;
using OutwardGameSettings.Utility.Enemies.Restore;
using OutwardGameSettings.Utility.Enemies.Restore.Gates;
using OutwardGameSettings.Utility.Enemies.Restore.Policies;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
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

        /// <summary>True when spawning from a persisted enemy record. Disables randomization and uses saved template state.</summary>
        public bool IsRestoreSpawn { get; protected set; }

        public void DestroyCharacter()
        {
            CustomCharacters.DestroyCharacterRPC(Character);
        }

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
            string savedAi = record.AIType;
            AIType = ResolveRestoreAIType(record);

            // Legacy saves have no AIType element. Persist the inferred value so later reloads
            // do not have to guess again from WaveType or equipment.
            if (!string.Equals(record.AIType, AIType.ToString(), StringComparison.OrdinalIgnoreCase))
                record.AIType = AIType.ToString();

#if DEBUG
            OutwardGameSettings.LogMessage($"EnemyTemplate@PrepareRestoreSpawn uid='{record.SpawnedCharacterUID}' name='{Name}' savedAi='{savedAi}' inferredAi='{AIType}' wave='{record.WaveType}'");
#endif

            Template.Scale = GetRestoreScale(record);

            if (record.MaxHealth > 0f)
            {
                int maxHealth = Mathf.Max(1, Mathf.RoundToInt(record.MaxHealth));
                Template.Health = maxHealth;
                Health = maxHealth;
            }

            ApplyRestoreEquipment(record);

            // Restored skills are applied exactly once by EnemySpawnStateService.ApplySkillsCoroutine.
            // Keeping them out of SkillsIds stops EnemySkillsManager.SetSkill from generating a
            // second copy and attaching duplicate AI conditions in the spawn-time OnSpawn hook.
            SkillsIds.Clear();
        }

        public void SpawnRestored(EnemySpawnRecord record)
        {
            if (record == null)
                return;

            PrepareRestoreSpawn(record);
            SpawnOrReset(record.SpawnedCharacterUID, true);
        }

        public void SpawnOrReset(string characterUid = null, bool isRestoreSpawn = false)
        {
            IsRestoreSpawn = isRestoreSpawn;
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
                switch (AIType)
                {
                    case AIClassTypes.Gunner:
                        Template.AI = new SL_CharacterAIGunnerRanged();
                        break;
                    case AIClassTypes.Archer:
                        Template.AI = new SL_CharacterAIBowRanged();
                        break;
                    case AIClassTypes.Warrior:
                    default:
                        Template.AI = new SL_CharacterAIMeleeFixed();
                        break;
                }

                Template.AI.CanBlock = this.CanBlock;
                Template.AI.CanDodge = this.CanDodge;
            }

            if (IsRestoreSpawn)
            {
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

            bool restoreSpawn = IsRestoreSpawn;
            Template.OnSpawn += (spawningChar, name) =>
            {
                // Restore skills are owned by EnemySpawnStateService.ApplySkillsCoroutine.
                // Running the original EnemySkillsManager here too would generate a second copy
                // and add duplicate AICSkillAvailable/AIEUseSkill pairs to the AI combat state.
                if (restoreSpawn)
                    return;

                AddTypeNeeds();
                EnemyWaveManager.Instance.StartCoroutine(AddSkills(false));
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
            catch (Exception ex)
            {
                LogService.LogException(ex, "SpawnOrReset encountered an error");
            }
            finally
            {
                // Template instances may be reused; clear restore flag after spawn attempt.
                IsRestoreSpawn = false;
            }
        }

        public virtual IEnumerator AddSkills(bool isRestoreSpawn = false)
        {
            // SkillKnowledge is the only spawn-time dependency of EnemySkillsManager. The wait is
            // bounded by frames, not seconds, so it does not add a long artificial delay.
            const int maxFrames = 120;
            for (int i = 0; i < maxFrames; i++)
            {
                if (Character != null && !Character.IsDead && Character.Inventory?.SkillKnowledge != null)
                    break;
                yield return null;
            }

            if (Character == null || Character.IsDead || Character.Inventory?.SkillKnowledge == null)
                yield break;

            // Keep the original spawn-time ownership of skill learning/AI wiring intact.
            foreach (int skillId in SkillsIds)
            {
                if (Character == null || Character.IsDead)
                    yield break;

                EnemySkillsManager.Instance.SetSkill(this, skillId);
                yield return new WaitForSeconds(0.1f);
            }

            EnemyAnimationFixHelper.Schedule(Character, isRestoreSpawn ? "restore-spawn-skills" : "spawn-skills");
        }

        public virtual void AddTypeNeeds()
        {
            switch (AIType)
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
            if (Health != null)
                Template.Health = Health;
            else
                Template.Health = 100;

            Template.HealthRegen = 5;
        }

        protected virtual void ApplyRestoreStats()
        {
            if (Template.Health == null && Health != null)
                Template.Health = Health;

            if (Template.HealthRegen == null)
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

        protected virtual void ApplyRestoreEquipment(EnemySpawnRecord record)
        {
            if (record?.EquippedItems == null || Template == null)
                return;

            // MERGE, don't strip. Snapshot preconfigured SL_Character equipment; do NOT reset
            // Weapon_ID/Shield_ID/Helmet_ID/Chest_ID/Boots_ID/Backpack_ID to null. Saved entries
            // are applied only for slots that pass the gate; untouched fields keep original model.
            // (Checked 'complex' first-published EnemyTemplate: no nulling there.) Roll back on error.
            var snapshot = EquipmentTemplateSnapshot.Capture(Template);
            try
            {
                for (int i = 0; i < record.EquippedItems.Count; i++)
                {
                    EnemySpawnEquipmentEntry entry = record.EquippedItems[i];
                    if (entry == null || entry.ItemId <= 0)
                        continue;

                    ApplyRestoreEquipmentSlot(entry.SlotId, entry.ItemId);
                }
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "ApplyRestoreEquipment failed; restoring template snapshot");
                snapshot.Restore(Template);
            }
        }

        /// <summary>Equipment restoration gate (DIP, OCP).</summary>
        public IEquipmentRestoreGate EquipmentRestoreGate { get; set; } = new EquipmentRestoreGate();

        /// <summary>Armor selection policy (DIP, OCP). Default no exclusions; BanditTemplate overrides.</summary>
        public virtual IArmorSelectionPolicy ArmorSelectionPolicy => NullArmorPolicy.Instance;

        protected virtual void ApplyRestoreEquipmentSlot(int slotId, int itemId)
        {
            if (Template == null || itemId <= 0)
                return;

            EquipmentSlot.EquipmentSlotIDs slot = (EquipmentSlot.EquipmentSlotIDs)slotId;

            // Part-1 gate: restoring that weapon/equipment is certain type + slot-compatible.
            Item prefab = null;
            try { prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(itemId.ToString()); }
            catch (Exception ex) { LogService.LogException(ex, $"GetItemPrefab threw itemId={itemId}"); }

            EquipmentRestoreDecision restoreDecision = EquipmentRestoreGate.Evaluate(new EquipmentRestoreContext
            {
                Slot = slot,
                ItemId = itemId,
                RecordUid = null,
                Character = null, // template-time; runtime re-checks on generated instance
                Equipment = prefab as Equipment,
                Prefab = prefab
            });

            if (!restoreDecision.Allowed)
            {
                LogService.LogError($"cannot restore equipment slot={slot} itemId={itemId} name='{Name}'; skipping: {restoreDecision.Reason}");
                return;
            }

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
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipmentSlot unmapped slot={slot} itemId={itemId} name='{Name}'");
#endif
                    break;
            }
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
            catch (Exception ex)
            {
                // cannot silently ignore; report
                LogService.LogException(ex, "ignore malformed saved AIType value");
            }

            try
            {
                string waveType = record?.WaveType ?? string.Empty;
                if (waveType.IndexOf("Gunner", StringComparison.OrdinalIgnoreCase) >= 0)
                    return AIClassTypes.Gunner;
                if (waveType.IndexOf("Archer", StringComparison.OrdinalIgnoreCase) >= 0)
                    return AIClassTypes.Archer;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "wave-type inference failed");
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

                        // Only hand slots define the AI archetype. Quivers/ammo-only slots must
                        // not turn a melee character into an archer or gunner.
                        if (entry.SlotId != (int)EquipmentSlot.EquipmentSlotIDs.RightHand
                            && entry.SlotId != (int)EquipmentSlot.EquipmentSlotIDs.LeftHand)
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
            catch (Exception ex)
            {
                LogService.LogException(ex, "equipment inference failed");
            }

            return AIType;
        }

        protected static Vector3 GetRestoreScale(EnemySpawnRecord record)
        {
            if (record == null)
                return Vector3.one;

            float x = SanitizeScaleAxis(record.ScaleX);
            float y = SanitizeScaleAxis(record.ScaleY);
            float z = SanitizeScaleAxis(record.ScaleZ);
            return new Vector3(x, y, z);
        }

        private static float SanitizeScaleAxis(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0.001f)
                return 1f;
            return Mathf.Clamp(value, 0.1f, 10f);
        }

        [Obsolete]
        public void Reset(Vector3 pos, bool newspawn)
        {
            SpawnOrReset();
        }
    }
}
