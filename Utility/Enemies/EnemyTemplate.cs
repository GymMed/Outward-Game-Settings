using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Data;
using OutwardGameSettings.Utility.Enemies.Equipment;
using OutwardGameSettings.Utility.Enemies.Visuals;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Enemies.Fixers;
using OutwardGameSettings.Utility.Enemies.Defense.Application;
using OutwardGameSettings.Utility.Enemies.Defense.Interfaces;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;
using OutwardGameSettings.Utility.Enemies.Restore;
using OutwardGameSettings.Utility.Enemies.Restore.Gates;
using OutwardGameSettings.Utility.Enemies.Restore.Policies;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Scaling;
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

            if (record.Visuals != null)
                VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(record.Visuals.ToSideLoaderVisualData());

            ApplyRestoreEquipment(record);

            // Restore stats assigned too: apply saved defensive stats via shared applier.
            if (record.DefensiveStats != null)
                ApplyDefensiveStats(record.DefensiveStats);

            // The assigned profile is the real max health; record.MaxHealth is the base value that
            // ApplyVitals writes back to BaseMaxHealth. Taking the larger keeps both correct and
            // prevents a stale base value from clobbering the restored profile.
            float restoredHealth = Mathf.Max(record.MaxHealth, record.DefensiveStats?.Health ?? 0f);
            if (restoredHealth > 0f)
            {
                int maxHealth = Mathf.Max(1, Mathf.RoundToInt(restoredHealth));
                Template.Health = maxHealth;
                Health = maxHealth;
            }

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

        public virtual void SpawnOrReset(string characterUid = null, bool isRestoreSpawn = false)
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
                // Restore path: scale was already applied to Template in PrepareRestoreSpawn (GetRestoreScale).
                // Saved visuals are re-applied here; ApplyCharacterVisuals provides a template fallback
                // (troglodyte -999 / human) so CharacterVisualsData is never null before Spawn.
                ApplyCharacterVisuals();
                ApplyVisuals();
                ApplyRestoreStats();
            }
            else
            {
                ApplyCharacterVisuals();      // derived classes populate VisualData (virtual)
                ApplyRandomCharacterScale();
                ApplyEquipment();
                ApplyStats();
                ApplyVisuals();               // shared application of VisualData via policy
            }

            EnsureTemplateVisuals();
            ApplyWeaponDropPolicy();
            ApplyDropTables();

            Template.LootableOnDeath = true;
            Template.DropPouchContents = true;

            bool restoreSpawn = IsRestoreSpawn;
            Template.OnSpawn += (spawningChar, name) =>
            {
                try
                {
                    EnemyScaleService.Apply(spawningChar, Template.Scale);
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemyTemplate@SpawnOrReset scale application failed");
                }

                // Restore skills are owned by EnemySpawnStateService.ApplySkillsCoroutine.
                // Running the original EnemySkillsManager here too would generate a second copy
                // and add duplicate AICSkillAvailable/AIEUseSkill pairs to the AI combat state.
                if (restoreSpawn)
                {
                    OnCharacterSpawned(spawningChar, true);
                    return;
                }

                AddTypeNeeds();
                EnemyWaveManager.Instance.StartCoroutine(AddSkills(false));
                OnCharacterSpawned(spawningChar, false);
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

        protected virtual float DefaultHealthRegen => 5f;

        public virtual void ApplyStats()
        {
            if (Health != null)
                Template.Health = Health;
            else
                Template.Health = 100;

            Template.HealthRegen = DefaultHealthRegen;

            // Shared defensive stats (virtual + DI); derived templates override ApplyDefensiveStats/DefensiveStats.
            ApplyDefensiveStats();
        }

        protected virtual void ApplyRestoreStats()
        {
            if (Template == null)
                return;

            // Restore works for stats assigned too: defensive stats were already applied to the
            // Template from the record in PrepareRestoreSpawn (shared applier). Do NOT re-apply the
            // template's base DefensiveStats here — that would clobber the saved values on reload.
            if (Template.Health == null && Health != null)
                Template.Health = Health;

            if (Template.HealthRegen == null)
                Template.HealthRegen = DefaultHealthRegen;
        }

        protected virtual void ApplyWeaponDropPolicy()
        {
            if (Template == null)
                return;

            try
            {
                int weaponId = Template.Weapon_ID ?? 0;
                int partyGoldWorth = 0;
                try { partyGoldWorth = global::OutwardGameSettings.Utility.Helpers.CharacterHelpers.GetLobbiesSilverWorth(); } catch { partyGoldWorth = 0; }

                global::OutwardGameSettings.Utility.Enemies.Loot.Models.WeaponDropContext context =
                    new global::OutwardGameSettings.Utility.Enemies.Loot.Models.WeaponDropContext
                    {
                        Faction = Template.Faction ?? Character.Factions.NONE,
                        WeaponItemId = weaponId,
                        DefaultWeaponItemId = null,
                        IsRandomizedWeapon = false,
                        PartyGoldWorth = partyGoldWorth
                    };

                Template.DropWeapons = global::OutwardGameSettings.Utility.Enemies.Loot.Policies.WeaponDropPolicy.Instance.ShouldDropWeapon(context);
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "EnemyTemplate@ApplyWeaponDropPolicy");
            }
        }

        /// <summary>
        /// Applies faction/custom drop tables for the spawned template. Called for both normal
        /// and restored spawns before the character is spawned so SideLoader can generate them.
        /// </summary>
        protected virtual void ApplyDropTables()
        {
        }

        protected virtual bool UsesTroglodyteVisuals => false;

        public virtual void ApplyCharacterVisuals()
        {
            VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(VisualData);
            Template.CharacterVisualsData = VisualData;
        }

        protected virtual void OnCharacterSpawned(Character character, bool isRestoreSpawn)
        {
        }

        protected virtual void EnsureTemplateVisuals()
        {
            if (Template == null)
                return;

            if (Template.CharacterVisualsData == null && VisualData != null)
                Template.CharacterVisualsData = VisualData;

            if (Template.CharacterVisualsData != null)
            {
                VisualData = VisualDataSanitizer.SanitizeOrCreateHuman(Template.CharacterVisualsData);
                Template.CharacterVisualsData = VisualData;
                return;
            }

            VisualData = UsesTroglodyteVisuals
                ? HumanVisualsFactory.CreateTroglodyte()
                : HumanVisualsFactory.CreateRandomHuman();
            Template.CharacterVisualsData = VisualData;
            OutwardGameSettings.LogMessage($"EnemyTemplate@EnsureTemplateVisuals missing visuals, applied fallback name='{Name}' trog={UsesTroglodyteVisuals}");
        }

        /// <summary>Shared visual application point. Used by both spawn and restore paths so model
        /// restoration is independent of Weapon_ID/equipment. Never strips the original model.</summary>
        public virtual void ApplyVisuals()
        {
            ModelVisualsPolicy?.ApplyVisuals(Template, VisualData);
        }

        public virtual void ApplyRandomCharacterScale()
        {
            if (Template == null)
                return;

            if (!(EnemiesConfigs.HasScalingEnemies?.Value ?? true))
                return;

            float min = EnemiesConfigs.MinimumScaleEnemy?.Value ?? 0.6f;
            float max = EnemiesConfigs.MaximumScaleEnemy?.Value ?? 1.4f;

            if (min > max)
            {
                float temp = min;
                min = max;
                max = temp;
            }

            min = Mathf.Max(0.1f, min);
            max = Mathf.Max(min, max);

            float randomScale = UnityEngine.Random.Range(min, max);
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
                // Canonicalize saved entries before touching SL_Character fields. This collapses
                // duplicate two-handed hand entries and drops an off-hand slot that the weapon owns.
                Dictionary<EquipmentSlot.EquipmentSlotIDs, int> desired =
                    EquipmentRestoreMapBuilder.Build(record.EquippedItems);

                foreach (KeyValuePair<EquipmentSlot.EquipmentSlotIDs, int> pair in desired)
                    ApplyRestoreEquipmentSlot(pair.Key, pair.Value);

                ReconcileTemplateHands();
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemyTemplate@ApplyRestoreEquipment failed; restoring template snapshot");
                snapshot.Restore(Template);
            }
        }

        /// <summary>
        /// SideLoader equips Weapon_ID before Shield_ID. A two-handed Weapon_ID already occupies
        /// the off-hand, so a stale Shield_ID would equip the same weapon twice or leak a shield.
        /// </summary>
        private void ReconcileTemplateHands()
        {
            if (Template == null)
                return;

            int? weaponId = Template.Weapon_ID;
            if (!weaponId.HasValue || weaponId.Value <= 0)
                return;

            global::Equipment weaponPrefab = EquipmentPrefabLookup.GetEquipment(weaponId.Value);
            if (weaponPrefab != null && weaponPrefab.TwoHanded)
                Template.Shield_ID = null;
        }

        /// <summary>Equipment restoration gate (DIP, OCP).</summary>
        public IEquipmentRestoreGate EquipmentRestoreGate { get; set; } = new EquipmentRestoreGate();

        /// <summary>Armor selection policy (DIP, OCP). Default no exclusions; BanditTemplate overrides.</summary>
        public virtual IArmorSelectionPolicy ArmorSelectionPolicy => NullArmorPolicy.Instance;

        /// <summary>Shared defensive-stat applier (DIP). Replaces per-template hand-setting.</summary>
        public IDefensiveStatsApplier DefensiveStatsApplier { get; set; } = new SideLoaderDefensiveStatsApplier();

        /// <summary>Defensive stats for this template; override in derived templates. No extra bandit stats.</summary>
        public virtual EnemyDefensiveStats DefensiveStats => null;

        /// <summary>Applies model visuals independently of equipment/Weapon_ID (DIP). Never strips the model.</summary>
        public IModelVisualsPolicy ModelVisualsPolicy { get; set; } = Defense.Application.ModelVisualsPolicy.Instance;

        /// <summary>Reconciles saved equipment slots against the template original (DIP). Keeps original on rejection.</summary>
        public IEquipmentReconciler EquipmentReconciler { get; set; } = new DefaultEquipmentReconciler();

        /// <summary>Single shared entry point. Same stats applying on each template -> virtual + DI.</summary>
        public virtual void ApplyDefensiveStats(EnemyDefensiveStats stats = null)
        {
            if (Template == null) return;
            EnemyDefensiveStats profile = stats ?? DefensiveStats;
            // No-op profile: don't clobber ApplyStats Health/HealthRegen.
            if (profile == null) return;
            DefensiveStatsApplier.Apply(Template, profile);
        }

        protected virtual void ApplyRestoreEquipmentSlot(EquipmentSlot.EquipmentSlotIDs slot, int itemId)
        {
            if (Template == null)
                return;

            // Reconcile saved entry against the template original. Keep the original on rejection
            // so Weapon_ID / armor / model are never stripped or destroyed.
            int? templateItemId = TemplateSlotItemId(slot);
            int? reconciled = EquipmentReconciler.ReconcileSlot((int)slot, templateItemId, itemId);
            if (!reconciled.HasValue)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipmentSlot slot={slot} saved itemId={itemId} disallowed; keeping template original name='{Name}'");
#endif
                return;
            }

            int applyId = reconciled.Value;
            if (applyId == templateItemId)
                return; // nothing changed

            switch (slot)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                    Template.Helmet_ID = applyId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                    Template.Chest_ID = applyId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                    Template.Boots_ID = applyId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.Back:
                    Template.Backpack_ID = applyId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.RightHand:
                    Template.Weapon_ID = applyId;
                    break;
                case EquipmentSlot.EquipmentSlotIDs.LeftHand:
                    Template.Shield_ID = applyId;
                    break;
                default:
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyTemplate@ApplyRestoreEquipmentSlot unmapped slot={slot} itemId={itemId} name='{Name}'");
#endif
                    break;
            }
        }

        private int? TemplateSlotItemId(EquipmentSlot.EquipmentSlotIDs slot)
        {
            if (Template == null)
                return null;

            switch (slot)
            {
                case EquipmentSlot.EquipmentSlotIDs.Helmet:
                    return Template.Helmet_ID;
                case EquipmentSlot.EquipmentSlotIDs.Chest:
                    return Template.Chest_ID;
                case EquipmentSlot.EquipmentSlotIDs.Foot:
                    return Template.Boots_ID;
                case EquipmentSlot.EquipmentSlotIDs.Back:
                    return Template.Backpack_ID;
                case EquipmentSlot.EquipmentSlotIDs.RightHand:
                    return Template.Weapon_ID;
                case EquipmentSlot.EquipmentSlotIDs.LeftHand:
                    return Template.Shield_ID;
                default:
                    return null;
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
