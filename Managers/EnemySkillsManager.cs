using HarmonyLib;
using MapMagic;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Enemies.AI;
using OutwardGameSettings.Utility.Enemies.Skills;
using SideLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    public class EnemySkillsManager
    {
        private static EnemySkillsManager _instance;

        private EnemySkillsManager()
        {
        }

        public static EnemySkillsManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new EnemySkillsManager();

                return _instance;
            }
        }

        Dictionary<Weapon.WeaponType, List<int>> skills = new();
        List<int> weaponlessSkills = new();

        public void Init(Dictionary<Weapon.WeaponType, List<int>> skills, List<int> weaponlessSkills)
        {
            this.skills = skills;
            this.weaponlessSkills = weaponlessSkills;
        }

        public bool IsSkillInWeaponTypePool(int skillId, Weapon.WeaponType weaponType)
        {
            if (skillId <= 0)
                return false;

            return skills.TryGetValue(weaponType, out List<int> pool) && pool != null && pool.Contains(skillId);
        }

        public bool IsSkillInAnyEquippedWeaponTypePool(int skillId, IEnumerable<Weapon.WeaponType> weaponTypes)
        {
            if (skillId <= 0 || weaponTypes == null)
                return false;

            foreach (Weapon.WeaponType weaponType in weaponTypes)
            {
                if (IsSkillInWeaponTypePool(skillId, weaponType))
                    return true;
            }

            return false;
        }

        public bool IsSkillInWeaponlessPool(int skillId)
        {
            return skillId > 0 && weaponlessSkills != null && weaponlessSkills.Contains(skillId);
        }

        public bool IsSkillInAnyKnownPool(int skillId)
        {
            if (skillId <= 0)
                return false;

            if (IsSkillInWeaponlessPool(skillId))
                return true;

            foreach (KeyValuePair<Weapon.WeaponType, List<int>> pair in skills)
            {
                List<int> pool = pair.Value;
                if (pool != null && pool.Contains(skillId))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Fresh-spawn restore policy: Skeleton templates generate only weapon-type skills.
        /// Bandit/Ghost/Troglodyte/Dummy/custom templates default to allowing weaponless pool skills.
        /// </summary>
        public static bool ResolveAllowRestoreWeaponlessPoolSkills(string waveType)
        {
            if (string.IsNullOrEmpty(waveType))
                return true;

            return waveType.IndexOf("Skeleton", StringComparison.OrdinalIgnoreCase) < 0;
        }

        /// <summary>
        /// Filters saved skill IDs for AI-condition attachment eligibility (fresh-spawn equivalent).
        /// Keeps equipped weapon-type-pool skills, optionally weaponless-pool skills, required type-need
        /// skills, and unknown-pool skills (conservative). Excludes known-pool skills incompatible with
        /// the equipped weapon combo. This does NOT remove skills from save/SkillKnowledge; callers should
        /// preserve learned skills separately when needed.
        /// </summary>
        public HashSet<int> FilterRestoreSkillIds(
            IEnumerable<int> savedSkillIds,
            IEnumerable<Weapon.WeaponType> equippedWeaponTypes,
            bool allowWeaponlessPool,
            IEnumerable<int> requiredTypeNeedSkillIds = null)
        {
            HashSet<int> result = new HashSet<int>();
            HashSet<int> required = new HashSet<int>();
            if (requiredTypeNeedSkillIds != null)
            {
                foreach (int id in requiredTypeNeedSkillIds)
                {
                    if (id > 0)
                        required.Add(id);
                }
            }

            HashSet<Weapon.WeaponType> equipped = null;
            if (equippedWeaponTypes != null)
            {
                equipped = new HashSet<Weapon.WeaponType>();
                foreach (Weapon.WeaponType type in equippedWeaponTypes)
                    equipped.Add(type);
            }

            if (savedSkillIds != null)
            {
                foreach (int skillId in savedSkillIds)
                {
                    if (skillId <= 0 || !result.Add(skillId))
                        continue;

                    if (required.Contains(skillId))
                        continue;

                    bool inWeaponPool = equipped != null && IsSkillInAnyEquippedWeaponTypePool(skillId, equipped);
                    bool inWeaponlessPool = IsSkillInWeaponlessPool(skillId);
                    bool inKnownPool = IsSkillInAnyKnownPool(skillId);

                    bool eligibleForAI = inWeaponPool
                        || (inWeaponlessPool && allowWeaponlessPool)
                        || !inKnownPool; // conservative for unknown-pool

                    if (!eligibleForAI)
                    {
                        result.Remove(skillId);
#if DEBUG
                        RestoreDiagnostics.Breadcrumb("restore-skill-filter-excluded", null, $"skill={skillId} allowWeaponless={allowWeaponlessPool}");
#endif
                    }
                }
            }

            foreach (int id in required)
                result.Add(id);

            return result;
        }

        private static bool ContainsInt(IEnumerable<int> values, int value)
        {
            if (values == null)
                return false;

            foreach (int v in values)
            {
                if (v == value)
                    return true;
            }

            return false;
        }

        public static List<Weapon.WeaponType> GetEquippedWeaponTypesFromRecord(EnemySpawnRecord record)
        {
            List<Weapon.WeaponType> types = new List<Weapon.WeaponType>();
            HashSet<Weapon.WeaponType> seen = new HashSet<Weapon.WeaponType>();
            if (record?.EquippedItems == null)
                return types;

            for (int i = 0; i < record.EquippedItems.Count; i++)
            {
                EnemySpawnEquipmentEntry entry = record.EquippedItems[i];
                if (entry == null || entry.ItemId <= 0)
                    continue;

                try
                {
                    Item prefab = ResourcesPrefabManager.Instance?.GetItemPrefab(entry.ItemId.ToString());
                    if (prefab is Weapon weapon && seen.Add(weapon.Type))
                        types.Add(weapon.Type);
                }
                catch
                {
                    // ignore bad prefab lookup
                }
            }

            return types;
        }

        public static HashSet<int> GetRequiredTypeNeedSkillIds(AIClassTypes aiType)
        {
            HashSet<int> ids = new HashSet<int>();
            if (aiType == AIClassTypes.Gunner)
                ids.Add(8200600); // Fire/Reload - matches EnemyTemplate.AddTypeNeeds
            return ids;
        }

        public static AIClassTypes ResolveRecordAIType(EnemySpawnRecord record)
        {
            try
            {
                if (record != null && !string.IsNullOrEmpty(record.AIType)
                    && Enum.TryParse(record.AIType, true, out AIClassTypes parsed))
                {
                    return parsed;
                }
            }
            catch { /* ignore */ }

            string waveType = record?.WaveType ?? string.Empty;
            if (waveType.IndexOf("Gunner", StringComparison.OrdinalIgnoreCase) >= 0)
                return AIClassTypes.Gunner;
            if (waveType.IndexOf("Archer", StringComparison.OrdinalIgnoreCase) >= 0)
                return AIClassTypes.Archer;
            return AIClassTypes.Warrior;
        }

        /// <summary>
        /// DRY restore-skill eligibility for paths that only have record/character (no template instance).
        /// </summary>
        public HashSet<int> GetRestoreEligibleSkillIds(EnemySpawnRecord record, IEnumerable<int> savedSkillIds = null)
        {
            IEnumerable<int> source = savedSkillIds ?? record?.LearnedSkillItemIds;
            if (source == null)
                return new HashSet<int>();

            List<Weapon.WeaponType> equippedWeaponTypes = GetEquippedWeaponTypesFromRecord(record);
            bool allowWeaponless = ResolveAllowRestoreWeaponlessPoolSkills(record?.WaveType);
            HashSet<int> requiredTypeNeeds = GetRequiredTypeNeedSkillIds(ResolveRecordAIType(record));

            return FilterRestoreSkillIds(source, equippedWeaponTypes, allowWeaponless, requiredTypeNeeds);
        }

        public void SetRandomSkill(EnemyTemplate template, Weapon.WeaponType type)
        {
            // 50/50
            int weaponlessDice = UnityEngine.Random.Range(0, 2);

            if (weaponlessDice == 1)
            {
                SetSkill(template, GetRandomWeaponlessSkillId());
                return;
            }

            if (!GetRandomSkillOfWeaponType(type, out int skillId))
                OutwardGameSettings.LogMessage($"EnemySkillsManager@SetRandomSkill failed to retrieve Skill! Total skills: {skills.Count}, failed weapon type: {type}");

            SetSkill(template, skillId);
        }

        public void SetSkill(EnemyTemplate template, int skillId)
        {
            if (!template.CharacterExists)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@SetSkill character null!");
                return;
            }

            SetSkill(template.Character, skillId);
        }

        public void SetSkill(Character character, int skillId)
        {
            EnsureSkillLearnedAndAttached(character, skillId, "set-skill");
        }

        /// <summary>
        /// Backward-compatible single-skill API. Ensures skill is known; AI attach/finalize is routed through
        /// the safe deferred AIRoot-disabled window to avoid live-AI mutation crashes.
        /// </summary>
        public bool EnsureSkillLearnedAndAttached(Character character, int skillId, string context = "ensure-skill")
        {
            return EnsureSkillLearnedAndAttached(character, skillId, context, deferFinalize: IsCharacterRestoreInProgress(character?.UID));
        }

        /// <summary>
        /// Single-skill API. Learns skill immediately; for mode>=2 schedules deferred attach/finalize in a
        /// controlled AIRoot-disabled window (OCD-style 0.5s window). This avoids attaching skills while AI is live.
        /// </summary>
        public bool EnsureSkillLearnedAndAttached(Character character, int skillId, string context, bool deferFinalize)
        {
            if (character == null || skillId <= 0)
                return false;

            CharacterSkillKnowledge skillKnowledge = character.Inventory?.SkillKnowledge;
            if (skillKnowledge == null)
                return false;

            Skill skill = EnsureSkillKnown(character, skillKnowledge, skillId, context);
            if (skill == null)
                return false;

            int mode = GetRestoreSkillAIAttachMode();
            if (mode <= 0)
            {
                RestoreDiagnostics.Breadcrumb("skill-ai-skip-known-only", character.UID, $"skillId={skillId} context={context}");
                return true;
            }

            // Route AI attach/finalize through deferred stabilizer. Direct live attach is unsafe.
            EnemySkillDeferredAttacher.Schedule(character, new[] { skillId }, context, isRestoreSpawn: IsCharacterRestoreInProgress(character?.UID));
            if (deferFinalize)
                MarkCombatFinalizeNeeded(character.UID);
            RestoreDiagnostics.Breadcrumb("skill-ai-deferred-single", character.UID, $"skillId={skillId} context={context} defer={deferFinalize} mode={mode}");
            return true;
        }

        private static bool IsCharacterRestoreInProgress(string uid)
        {
            try
            {
                return EnemyWaveManager.Instance?.SpawnPersistence?.IsRestoreInProgress(uid) ?? false;
            }
            catch
            {
                return false;
            }
        }

        private static void MarkCombatFinalizeNeeded(string uid)
        {
            try
            {
                EnemyWaveManager.Instance?.SpawnPersistence?.MarkCombatFinalizeNeeded(uid);
            }
            catch
            {
                // ignore
            }
        }

        /// <summary>
        /// Batch restore/apply: dedupe, ensure known, attach missing, optional single AISCombat.Init.
        /// Mode is controlled by EnemiesConfigs.RestoreSkillAIAttachMode for crash isolation:
        /// 0=KnownOnly, 1=AttachNoInit, 2=AttachAndInit.
        /// </summary>
        public int RestoreSkillsBatch(Character character, IList<int> skillIds, string context = "restore-skill-batch")
        {
            return RestoreSkillsBatch(character, skillIds, context, deferFinalize: false, out _);
        }

        /// <summary>
        /// Batch restore/apply. For mode>=2, learns skills immediately and routes AI attach/finalize through
        /// the safe deferred AIRoot-disabled window. Direct live AI mutation is unsafe and is avoided.
        /// </summary>
        public int RestoreSkillsBatch(Character character, IList<int> skillIds, string context, bool deferFinalize, out bool needsCombatFinalize)
        {
            int applied = 0;
            needsCombatFinalize = false;
            if (character == null || skillIds == null || skillIds.Count == 0)
                return 0;

            int mode = GetRestoreSkillAIAttachMode();
            RestoreDiagnostics.Breadcrumb("restore-skills-mode", character.UID, $"mode={mode} count={skillIds.Count} defer={deferFinalize} context={context}");

            HashSet<int> seen = new HashSet<int>();
            List<int> deferredIds = new List<int>();

            for (int i = 0; i < skillIds.Count; i++)
            {
                int skillId = skillIds[i];
                if (skillId <= 0 || !seen.Add(skillId))
                    continue;

                try
                {
                    CharacterSkillKnowledge skillKnowledge = character.Inventory?.SkillKnowledge;
                    if (skillKnowledge == null)
                        continue;

                    Skill skill = EnsureSkillKnown(character, skillKnowledge, skillId, context);
                    if (skill == null)
                        continue;

                    applied++;
                    if (mode > 0)
                        deferredIds.Add(skillId);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@RestoreSkillsBatch skill failed uid='{character?.UID}' skillId={skillId} context='{context}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }
            }

            if (deferredIds.Count > 0 && mode >= 2)
            {
                EnemySkillDeferredAttacher.Schedule(character, deferredIds, context, isRestoreSpawn: IsCharacterRestoreInProgress(character.UID));
                needsCombatFinalize = true;
                MarkCombatFinalizeNeeded(character.UID);
                RestoreDiagnostics.Breadcrumb("restore-skills-deferred-batch", character.UID, $"count={deferredIds.Count} context={context} defer={deferFinalize} mode={mode}");
            }
            else if (deferredIds.Count > 0 && mode == 1)
            {
                // Mode 1: attach without init/finalize. Still unsafe to do live; schedule deferred and let attach mode gate init.
                EnemySkillDeferredAttacher.Schedule(character, deferredIds, context, isRestoreSpawn: IsCharacterRestoreInProgress(character.UID));
                RestoreDiagnostics.Breadcrumb("restore-skills-deferred-batch-mode1", character.UID, $"count={deferredIds.Count} context={context}");
            }

            return applied;
        }

        /// <summary>
        /// Coroutine variant of RestoreSkillsBatch. Adds scaled throttling between skill attachments/finalize
        /// to reduce burst-load AI/init crashes during mass restores/spawns.
        /// </summary>
        public IEnumerator RestoreSkillsBatchCoroutine(
            Character character,
            IList<int> skillIds,
            string context,
            bool deferFinalize,
            int[] result,
            int managedAliveEnemiesInScene = -1,
            bool reenableAIRootOnEnd = true)
        {
            int applied = 0;
            bool needsCombatFinalize = false;

            if (result != null && result.Length > 0) result[0] = 0;
            if (result != null && result.Length > 1) result[1] = 0;

            if (character == null || skillIds == null || skillIds.Count == 0)
                yield break;

            int mode = GetRestoreSkillAIAttachMode();
            if (managedAliveEnemiesInScene < 0)
                managedAliveEnemiesInScene = EnemySpawnThrottle.GetManagedAliveEnemiesInActiveScene();

            float delaySeconds = EnemySpawnThrottle.GetDelaySeconds(managedAliveEnemiesInScene);
            bool effectiveDeferFinalize = deferFinalize || !reenableAIRootOnEnd;
            RestoreDiagnostics.Breadcrumb("restore-skills-mode", character.UID, $"mode={mode} count={skillIds.Count} defer={effectiveDeferFinalize} reenable={reenableAIRootOnEnd} context={context} delay={delaySeconds:F3}s sceneEnemies={managedAliveEnemiesInScene}");

            // Phase 1: prepare outside AIRoot window (dedupe, eligibility, SkillKnowledge prep, AI attach plan).
            float planStart = Time.realtimeSinceStartup;
            SkillBatchPlan plan = BuildSkillBatchPlan(character, skillIds, context, mode);
#if DEBUG
            RestoreDiagnostics.Breadcrumb("restore-skills-plan", character?.UID,
                $"ctx={context} total={skillIds.Count} unique={plan.UniqueCount} known={plan.KnownOrPreserved} attach={plan.AttachCandidates.Count} ineligible={plan.IneligibleKnowledgeOnly} elapsedMs={(Time.realtimeSinceStartup - planStart) * 1000f:F0}");
#endif

            if (plan.AttachCandidates.Count == 0)
            {
                // No AI hierarchy mutation needed. Knowledge-only prep done outside window.
                if (result != null && result.Length > 0) result[0] = plan.KnownOrPreserved;
                if (result != null && result.Length > 1) result[1] = 0;
                yield break;
            }

            if (mode >= 2)
            {
                int[] appliedBox = new int[1];
                bool[] needsFinalizeBox = new bool[1];
                IEnumerator window = EnemyAIStabilizationService.RunWithAIRootDisabled(
                    character,
                    $"skills:{context}",
                    () => RestoreSkillsBatchApplyPreparedCoroutine(character, plan, context, effectiveDeferFinalize, mode, appliedBox, needsFinalizeBox),
                    EnemyAIStabilizationService.MinDisableWindowSeconds,
                    reenableAIRootOnEnd,
                    owner: null,
                    stampDelaySeconds: EnemyAIStabilizationService.DefaultStampDelaySeconds);

                while (window.MoveNext())
                    yield return window.Current;

                applied = appliedBox[0];
                needsCombatFinalize = needsFinalizeBox[0];
            }
            else
            {
                int[] appliedBox = new int[1];
                bool[] needsFinalizeBox = new bool[1];
                IEnumerator routine = RestoreSkillsBatchApplyPreparedCoroutine(character, plan, context, effectiveDeferFinalize, mode, appliedBox, needsFinalizeBox);
                while (routine.MoveNext())
                    yield return routine.Current;
                applied = appliedBox[0];
                needsCombatFinalize = needsFinalizeBox[0];
            }

            if (result != null && result.Length > 0) result[0] = applied;
            if (result != null && result.Length > 1) result[1] = needsCombatFinalize ? 1 : 0;
        }

        private sealed class SkillBatchPlan
        {
            public readonly List<Skill> AttachCandidates = new List<Skill>();
            public int UniqueCount;
            public int KnownOrPreserved;
            public int IneligibleKnowledgeOnly;
        }

        private SkillBatchPlan BuildSkillBatchPlan(Character character, IList<int> skillIds, string context, int mode)
        {
            SkillBatchPlan plan = new SkillBatchPlan();
            if (character == null || skillIds == null || skillIds.Count == 0)
                return plan;

            HashSet<int> seen = new HashSet<int>();
            HashSet<int> allowedRestoreSkills = null;
            try
            {
                if (context != null && context.IndexOf("restore", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    EnemySpawnRecord record = EnemyWaveManager.Instance?.SpawnPersistence?.GetRecord(character?.UID);
                    if (record != null)
                        allowedRestoreSkills = GetRestoreEligibleSkillIds(record, skillIds);
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@BuildSkillBatchPlan eligibility resolve failed uid='{character?.UID}' context='{context}': {ex.Message}");
#else
                _ = ex;
#endif
            }

            CharacterSkillKnowledge skillKnowledge = character.Inventory?.SkillKnowledge;
            if (skillKnowledge == null)
                return plan;

            for (int i = 0; i < skillIds.Count; i++)
            {
                int skillId = skillIds[i];
                if (skillId <= 0 || !seen.Add(skillId))
                    continue;
                plan.UniqueCount++;

                if (character.IsDead)
                    break;

                bool aiEligible = allowedRestoreSkills == null || allowedRestoreSkills.Contains(skillId);
                if (!aiEligible)
                {
                    try { EnsureSkillKnown(character, skillKnowledge, skillId, context + ":known-only"); } catch { /* ignore */ }
                    plan.KnownOrPreserved++;
                    plan.IneligibleKnowledgeOnly++;
                    RestoreDiagnostics.Breadcrumb("restore-skill-ai-skip-incompatible", character.UID, $"skill={skillId} ctx={context}");
                    continue;
                }

                Skill skill = null;
                try
                {
                    skill = EnsureSkillKnown(character, skillKnowledge, skillId, context);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@BuildSkillBatchPlan EnsureSkillKnown failed uid='{character?.UID}' skillId={skillId} context='{context}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                if (skill == null)
                    continue;

                plan.KnownOrPreserved++;
                if (mode >= 2)
                    plan.AttachCandidates.Add(skill);
            }

            return plan;
        }

        private IEnumerator RestoreSkillsBatchApplyPreparedCoroutine(
            Character character,
            SkillBatchPlan plan,
            string context,
            bool deferFinalize,
            int mode,
            int[] appliedBox,
            bool[] needsFinalizeBox)
        {
            int applied = 0;
            bool needsCombatFinalize = false;
            bool anyAttached = false;
            bool deferActivation = deferFinalize && mode >= 2;

            if (character == null || plan == null)
            {
                if (appliedBox != null && appliedBox.Length > 0) appliedBox[0] = 0;
                if (needsFinalizeBox != null && needsFinalizeBox.Length > 0) needsFinalizeBox[0] = false;
                yield break;
            }

            float applyStart = Time.realtimeSinceStartup;
#if DEBUG
            RestoreDiagnostics.Breadcrumb("restore-skills-apply-start", character.UID,
                $"ctx={context} candidates={plan.AttachCandidates.Count} defer={deferFinalize} mode={mode}");
#endif

            for (int i = 0; i < plan.AttachCandidates.Count; i++)
            {
                Skill skill = plan.AttachCandidates[i];
                if (skill == null || skill.ItemID <= 0)
                    continue;
                if (character == null || character.IsDead)
                    break;

                try
                {
                    if (mode <= 0)
                    {
                        applied++;
                        continue;
                    }

                    if (!EnemySpawnRestoreReadiness.IsCharacterReadyForCombatAI(character))
                    {
                        RestoreDiagnostics.Breadcrumb("skill-ai-skip-not-ready", character.UID, $"skillId={skill.ItemID} context={context}");
                        applied++;
                        continue;
                    }

                    CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
                    if (!safety.IsSafe)
                    {
                        RestoreDiagnostics.Breadcrumb("skill-ai-skip-unsafe", character.UID, $"skillId={skill.ItemID} context={context} kind=sync reason={safety.Reason}");
                        EnemyAIStabilizationService.StampConditions(character, $"{context}:combat-skill-sync-blocked", 30f);
                        applied++;
                        continue;
                    }

                    if (TryAttachSkillToAI(character, skill, context, out bool newlyAttached, deferActivation) && newlyAttached)
                        anyAttached = true;
                    applied++;
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@RestoreSkillsBatchApplyPreparedCoroutine skill failed uid='{character?.UID}' skillId={skill?.ItemID} context='{context}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }
            }

            needsCombatFinalize = anyAttached && mode >= 2;
            if (needsCombatFinalize && !deferFinalize)
            {
                RestoreDiagnostics.Breadcrumb("combat-ai-finalize-wait", character?.UID, $"context={context}");
                bool finalized = FinalizeCombatAI(character, context, reenableConditions: false);
                bool reenabled = finalized && ReenableCombatConditions(character, context);
                EnemyAIStabilizationService.StampConditions(character, $"post-finalize:{context}", EnemyAIStabilizationService.DefaultStampDelaySeconds);

                if (finalized && reenabled)
                {
                    RestoreDiagnostics.Breadcrumb("combat-ai-finalize-ready", character?.UID, $"context={context}");
                    needsCombatFinalize = false;
                }
                else
                {
                    MarkCombatFinalizeNeeded(character?.UID);
                    RestoreDiagnostics.Breadcrumb("combat-ai-finalize-incomplete", character?.UID,
                        $"context={context} finalized={finalized} reenabled={reenabled} mode={mode}");
                    needsCombatFinalize = true;
                }
            }
            else if (needsCombatFinalize)
            {
                MarkCombatFinalizeNeeded(character?.UID);
                EnemyAIStabilizationService.StampConditions(character, $"{context}:deferred-finalize-hold", 30f);
                RestoreDiagnostics.Breadcrumb("combat-ai-finalize-deferred", character?.UID, $"context={context} mode={mode}");
            }

#if DEBUG
            RestoreDiagnostics.Breadcrumb("restore-skills-apply-done", character?.UID,
                $"ctx={context} applied={applied} attached={anyAttached} needsFinalize={needsCombatFinalize} elapsedMs={(Time.realtimeSinceStartup - applyStart) * 1000f:F0}");
#endif

            if (appliedBox != null && appliedBox.Length > 0) appliedBox[0] = applied;
            if (needsFinalizeBox != null && needsFinalizeBox.Length > 0) needsFinalizeBox[0] = needsCombatFinalize;
            yield break;
        }

        private static int GetRestoreSkillAIAttachMode()
        {
            try
            {
                int mode = EnemiesConfigs.RestoreSkillAIAttachMode?.Value ?? 2;
                if (mode < 0) return 0;
                if (mode > 2) return 2;
                return mode;
            }
            catch
            {
                return 2;
            }
        }

        private bool EnsureSkillKnownAndAttach(Character character, int skillId, string context, int mode, ref bool anyAttached, bool deferActivation)
        {
            if (character == null || skillId <= 0)
                return false;

            CharacterSkillKnowledge skillKnowledge = character.Inventory?.SkillKnowledge;
            if (skillKnowledge == null)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnownAndAttach missing SkillKnowledge uid='{character.UID}' skillId={skillId} context='{context}'");
                return false;
            }

            Skill skill = EnsureSkillKnown(character, skillKnowledge, skillId, context);
            if (skill == null)
                return false;

            if (mode <= 0)
            {
                RestoreDiagnostics.Breadcrumb("skill-ai-skip-known-only", character.UID, $"skillId={skillId} context={context}");
                return true;
            }

            // Gate: only attach AI when character is ready. Learn is safe; attach/finalize is the risky part.
            if (!EnemySpawnRestoreReadiness.IsCharacterReadyForCombatAI(character))
            {
                RestoreDiagnostics.Breadcrumb("skill-ai-skip-not-ready", character.UID, $"skillId={skillId} context={context}");
                return true;
            }

            CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
            if (!safety.IsSafe)
            {
                RestoreDiagnostics.Breadcrumb("skill-ai-skip-unsafe", character.UID, $"skillId={skillId} context={context} kind=sync reason={safety.Reason}");
                EnemyAIStabilizationService.StampConditions(character, $"{context}:combat-skill-sync-blocked", 30f);
                return true;
            }

            if (TryAttachSkillToAI(character, skill, context, out bool newlyAttached, deferActivation) && newlyAttached)
                anyAttached = true;

            return true;
        }

        private Skill EnsureSkillKnown(Character character, CharacterSkillKnowledge skillKnowledge, int skillId, string context)
        {
            try
            {
                if (skillKnowledge.IsItemLearned(skillId))
                {
                    Skill learnedSkill = GetLearnedSkill(skillKnowledge, skillId);
                    if (learnedSkill != null)
                        RemoveSkillPrerequisites(learnedSkill);
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnown already learned uid='{character.UID}' skillId={skillId} context='{context}'");
#endif
                    return learnedSkill;
                }

                RestoreDiagnostics.Breadcrumb("skill-generate-before", character.UID, $"skillId={skillId} context={context}");
                Skill skill = ItemManager.Instance.GenerateItemNetwork(skillId) as Skill;
                RestoreDiagnostics.Breadcrumb("skill-generate-after", character.UID, $"skillId={skillId} itemUid={skill?.UID} context={context}");
                if (skill == null)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnown failed to generate skill uid='{character.UID}' skillId={skillId} context='{context}'");
                    return null;
                }

                try
                {
                    skill.transform.SetParent(skillKnowledge.transform);
                    skill.ForceUpdateParentChange();
                    skillKnowledge.AddItem(skill);
                    RemoveSkillPrerequisites(skill);
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnown learned uid='{character.UID}' skillId={skillId} itemUid='{skill.UID}' context='{context}'");
#endif
                    return skill;
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnown add failed uid='{character.UID}' skillId={skillId} context='{context}': {ex.Message}");
                    SafeDestroyItem(skill);
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    return null;
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@EnsureSkillKnown failed uid='{character?.UID}' skillId={skillId} context='{context}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return null;
            }
        }

        /// <summary>
        /// Restore skill reconciliation (non-destructive). Crash cause is restore state/timing equivalence,
        /// not skills themselves. Do NOT drop/detach known-pool skills here. This reports diagnostics only;
        /// activation gate + proper equip/weapon/AI init are responsible for safe activation.
        /// </summary>
        public void ReconcileRestoredSkills(Character character, EnemySpawnRecord record, string context)
        {
            if (character == null || record == null)
                return;

            try
            {
                CharacterSkillKnowledge skillKnowledge = character.Inventory?.SkillKnowledge;
                HashSet<int> eligible = GetRestoreEligibleSkillIds(record, record.LearnedSkillItemIds);
                HashSet<int> liveLearned = new HashSet<int>();

                if (skillKnowledge != null)
                {
                    IList<Item> learnedItems = skillKnowledge.GetLearnedItems();
                    if (learnedItems != null)
                    {
                        for (int i = 0; i < learnedItems.Count; i++)
                        {
                            if (learnedItems[i] is Skill learnedSkill && learnedSkill.ItemID > 0)
                                liveLearned.Add(learnedSkill.ItemID);
                        }
                    }
                }

                List<int> wouldDropOldGate = new List<int>();
                foreach (int skillId in liveLearned)
                {
                    if (eligible.Contains(skillId))
                        continue;
                    if (IsSkillInAnyKnownPool(skillId))
                        wouldDropOldGate.Add(skillId);
                }

                // Targeted NPC-safety: detach NPC-unsafe deployable skills from AI conditions.
                // Do NOT remove from SkillKnowledge (non-destructive to saved/learned skill identity).
                int detachedNpcUnsafe = 0;
                List<int> npcUnsafeSkillIds = new List<int>();
                try
                {
                    CharacterAI characterAI = character.GetComponentInChildren<CharacterAI>();
                    AISCombat combatState = characterAI?.AIStatesRoot?.GetComponentInChildren<AISCombat>(true);
                    if (combatState != null && skillKnowledge != null)
                    {
                        IList<Item> learnedItems = skillKnowledge.GetLearnedItems();
                        if (learnedItems != null)
                        {
                            for (int i = 0; i < learnedItems.Count; i++)
                            {
                                if (learnedItems[i] is Skill learnedSkill && IsNpcUnsafeAISkill(learnedSkill))
                                {
                                    npcUnsafeSkillIds.Add(learnedSkill.ItemID);
                                    detachedNpcUnsafe += DetachSkillAIConditions(combatState, learnedSkill.ItemID, character?.UID, context);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@ReconcileRestoredSkills npc-unsafe detach failed uid='{character?.UID}': {ex.Message}");
#else
                    _ = ex;
#endif
                }

                RestoreDiagnostics.Breadcrumb("restore-skill-reconcile", character?.UID,
                    $"ctx={context} live={liveLearned.Count} eligible={eligible.Count} wouldDropOldGate={wouldDropOldGate.Count} npcUnsafeDetached={detachedNpcUnsafe} destructive=false");
#if DEBUG
                if (wouldDropOldGate.Count > 0 || detachedNpcUnsafe > 0 || liveLearned.Count != eligible.Count)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@ReconcileRestoredSkills uid='{character?.UID}' wave='{record.WaveType}' ai='{record.AIType}' ctx={context} live={liveLearned.Count} eligible={eligible.Count} wouldDropOldGate=[{string.Join(",", wouldDropOldGate)}] npcUnsafe=[{string.Join(",", npcUnsafeSkillIds)}] detachedNpcUnsafe={detachedNpcUnsafe} destructive=false");
                }
#endif
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("restore-skill-reconcile-error", character?.UID, $"ctx={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@ReconcileRestoredSkills failed uid='{character?.UID}' ctx={context}: {ex.Message}\n{ex}");
#else
                _ = ex;
#endif
            }
        }

        private static int DetachSkillAIConditions(AISCombat combatState, int skillId, string uid, string context)
        {
            int detached = 0;
            AICSkillAvailable[] conditions = combatState.GetComponentsInChildren<AICSkillAvailable>(true);
            if (conditions == null)
                return 0;

            for (int i = 0; i < conditions.Length; i++)
            {
                AICSkillAvailable condition = conditions[i];
                Skill checkedSkill = condition?.SkillToCheck;
                if (checkedSkill == null || checkedSkill.ItemID != skillId)
                    continue;

                try
                {
                    condition.enabled = false;
                    GameObject go = condition.gameObject;
                    if (go != null)
                    {
                        UnityEngine.Object.Destroy(go);
                        detached++;
                        RestoreDiagnostics.Breadcrumb("restore-skill-detach-ai", uid, $"skillId={skillId} ctx={context}");
                    }
                }
                catch (Exception ex)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@DetachSkillAIConditions failed uid='{uid}' skillId={skillId}: {ex.Message}");
#else
                    _ = ex;
#endif
                }
            }

            return detached;
        }

        private static bool TryRemoveLearnedSkill(CharacterSkillKnowledge skillKnowledge, int skillId, string uid, string context)
        {
            Skill learnedSkill = GetLearnedSkill(skillKnowledge, skillId);
            if (learnedSkill == null)
                return false;

            try
            {
                skillKnowledge.RemoveItem(learnedSkill);
                SafeDestroyItem(learnedSkill);
                RestoreDiagnostics.Breadcrumb("restore-skill-remove-knowledge", uid, $"skillId={skillId} ctx={context}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@TryRemoveLearnedSkill uid='{uid}' skillId={skillId} ctx={context}");
#endif
                return true;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@TryRemoveLearnedSkill failed uid='{uid}' skillId={skillId}: {ex.Message}");
#else
                _ = ex;
#endif
                return false;
            }
        }

        /// <summary>
        /// Attaches skill to AI condition tree if missing. Does NOT call AISCombat.Init; caller should batch-finalize.
        /// </summary>
        public bool TryAttachSkillToAI(Character character, Skill skill, string context, out bool newlyAttached)
        {
            return TryAttachSkillToAI(character, skill, context, out newlyAttached, deferActivation: false);
        }

        /// <summary>
        /// Attaches skill to AI condition tree if missing. Simple, strict wiring (original/OCD-like shape):
        /// Condition GO + AICSkillAvailable + effect GO + AIEUseSkill, parented to AISCombat.
        /// Does not re-enable AIRoot. Init/enable is finalized by FinalizeCombatAI/ReenableTopLevelConditions in a safe window.
        /// </summary>
        public bool TryAttachSkillToAI(Character character, Skill skill, string context, out bool newlyAttached, bool deferActivation)
        {
            newlyAttached = false;
            try
            {
                if (character == null || skill == null)
                    return false;

                if (IsNpcUnsafeAISkill(skill))
                {
                    RestoreDiagnostics.Breadcrumb("skill-ai-skip-npc-unsafe", character.UID, $"skillId={skill.ItemID} type={skill.GetType().Name} context={context}");
                    return false;
                }

                RemoveSkillPrerequisites(skill);

                CharacterAI characterAI = character.GetComponentInChildren<CharacterAI>();
                AISCombat combatState = characterAI?.AIStatesRoot?.GetComponentInChildren<AISCombat>(true);
                if (characterAI == null || combatState == null)
                {
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@TryAttachSkillToAI missing AI uid='{character.UID}' skillId={skill.ItemID} context='{context}'");
#endif
                    return false;
                }

                if (IsSkillAttachedToAI(combatState, skill))
                    return true;

                bool combatActive = characterAI.CurrentAiState == combatState || combatState.gameObject.activeInHierarchy;
                RestoreDiagnostics.Breadcrumb("skill-ai-attach-before", character.UID,
                    $"skillId={skill.ItemID} itemUid={skill.UID} context={context} defer={deferActivation} combatActive={combatActive}");

                // Original simple shape: active GOs, explicit wiring, parented into AISCombat.
                GameObject conditionGo = new GameObject($"Condition_{skill.Name}_{skill.ItemID}");
                AICSkillAvailable skillUseCondition = conditionGo.AddComponent<AICSkillAvailable>();
                skillUseCondition.SkillToCheck = skill;
                skillUseCondition.SubCondition = false;
                skillUseCondition.ChildConditions = Array.Empty<AICondition>();
                skillUseCondition.ParentState = combatState;
                skillUseCondition.enabled = false;

                GameObject effectGo = new GameObject("ValidEffects");
                AIEUseSkill effectUseSkill = effectGo.AddComponent<AIEUseSkill>();
                effectUseSkill.SkillToUse = skill;
                effectGo.transform.SetParent(conditionGo.transform, false);
                skillUseCondition.GroupValidEffectTrans = effectGo.transform;

                conditionGo.transform.SetParent(combatState.transform, false);

                // Stamp as safety buffer; actual Init/enable happens in Finalize/Reenable under controlled window.
                EnemyAIConditionStampUtility.Stamp(skillUseCondition, Time.time + EnemyAIStabilizationService.DefaultStampDelaySeconds);

                // If caller explicitly wants immediate setup and AIRoot is not active, do quick Init+enable now.
                if (!deferActivation)
                {
                    bool aiRootActive = characterAI.AIStatesRoot != null && characterAI.AIStatesRoot.gameObject.activeInHierarchy;
                    if (!aiRootActive || EnemyAIStabilizationService.TryEnsureAIRootDisabledForMutation(character, characterAI, $"attach:{context}"))
                    {
                        if (!skillUseCondition.m_initialized)
                            skillUseCondition.Init(characterAI);
                        skillUseCondition.ParentState = combatState;
                        if (!EnemyCombatSkillSafety.IsSkillSafeToEnable(character, skill, context))
                        {
                            skillUseCondition.enabled = false;
                            EnemyAIConditionStampUtility.Stamp(skillUseCondition, Time.time + 30f);
                        }
                        else
                        {
                            EnemyAIConditionStampUtility.Stamp(skillUseCondition, Time.time + EnemyAIStabilizationService.DefaultStampDelaySeconds);
                            skillUseCondition.enabled = true;
                        }
                    }
                }

                newlyAttached = true;
                RestoreDiagnostics.Breadcrumb("skill-ai-attach-after", character.UID,
                    $"skillId={skill.ItemID} itemUid={skill.UID} context={context} defer={deferActivation} combatActive={combatActive}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@TryAttachSkillToAI attached uid='{character.UID}' skillId={skill.ItemID} itemUid='{skill.UID}' context='{context}' defer={deferActivation}");
#endif
                return true;
            }
            catch (Exception e)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@TryAttachSkillToAI failed uid='{character?.UID}' skillId={skill?.ItemID} context='{context}': {e.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(e.ToString());
#endif
                return false;
            }
        }

        /// <summary>
        /// Backward-compatible API. Routes through safe deferred AIRoot-disabled window.
        /// Prefer RestoreSkillsBatchCoroutine for batch operations.
        /// </summary>
        public void AttachSkillToAI(Character character, Skill skill)
        {
            if (character == null || skill == null)
                return;

            int mode = GetRestoreSkillAIAttachMode();
            if (mode <= 0)
                return;

            // Direct attach/finalize while AI is live is unsafe. Defer through stabilizer.
            EnemySkillDeferredAttacher.Schedule(character, new[] { skill.ItemID }, "attach-skill-legacy", IsCharacterRestoreInProgress(character.UID));
            RestoreDiagnostics.Breadcrumb("skill-ai-deferred-legacy", character.UID, $"skillId={skill.ItemID} context=attach-skill");
        }

        public bool FinalizeCombatAI(Character character, string context = "finalize-combat-ai", bool reenableConditions = true, string activationOwner = null)
        {
            try
            {
                if (character == null)
                    return false;

                CharacterAI characterAI = character.GetComponentInChildren<CharacterAI>();
                AISCombat combatState = characterAI?.AIStatesRoot?.GetComponentInChildren<AISCombat>(true);
                if (characterAI == null || combatState == null)
                    return false;

                // Single-owner restore activation invariant: only the activation owner may finalize during restore.
                string uid = character.UID;
                if (!string.IsNullOrEmpty(uid) && EnemySpawnRestoreReadiness.ShouldDeferRestoreActivation(uid, activationOwner))
                {
                    RestoreDiagnostics.Breadcrumb("combat-ai-finalize-bail-owner", uid,
                        $"context={context} owner={activationOwner} current={EnemySpawnRestoreReadiness.GetRestoreActivationOwner(uid)} restore={EnemySpawnRestoreReadiness.IsRestoreInProgress(uid)}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@FinalizeCombatAI bail: activation owner defer uid='{uid}' context='{context}' owner='{activationOwner}' current='{EnemySpawnRestoreReadiness.GetRestoreActivationOwner(uid)}'");
#endif
                    StampTopLevelConditions(combatState, uid, context, EnemyAIStabilizationService.DefaultStampDelaySeconds);
                    return false;
                }

                // Lifecycle invariant: finalize/init/reenable only inside AIRoot-disabled window.
                // If an owned AIRoot window is active, reassert disabled state defensively (external re-enable race).
                if (characterAI.AIStatesRoot.gameObject.activeInHierarchy
                    && !EnemyAIStabilizationService.TryEnsureAIRootDisabledForMutation(character, characterAI, $"finalize:{context}"))
                {
                    RestoreDiagnostics.Breadcrumb("combat-ai-finalize-bail-airoot-active", uid, $"context={context} reenable={reenableConditions}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@FinalizeCombatAI bail: AIRoot active uid='{uid}' context='{context}' reenable={reenableConditions}");
#endif
                    StampTopLevelConditions(combatState, uid, context, EnemyAIStabilizationService.DefaultStampDelaySeconds);
                    return false;
                }

                bool combatActive = characterAI.CurrentAiState == combatState || combatState.gameObject.activeInHierarchy;
                RestoreDiagnostics.Breadcrumb("combat-ai-init-before", character.UID, $"context={context} reenable={reenableConditions} combatActive={combatActive}");

                CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
                bool allowReenable = reenableConditions && safety.IsSafe;
                if (reenableConditions && !safety.IsSafe)
                {
                    const float blockSeconds = 30f;
                    RestoreDiagnostics.Breadcrumb("combat-ai-finalize-blocked", character.UID, $"context={context} kind=sync reason={safety.Reason}");
                    EnemyAIStabilizationService.StampConditions(character, $"{context}:finalize-combat-skill-blocked-sync", blockSeconds);
                }

#if DEBUG
                global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogSnapshot(
                    character, $"finalize-decision:{context}", null, null);
#endif

                bool initialized = true;
                if (combatActive)
                {
                    initialized = RefreshActiveCombatConditions(characterAI, combatState, character.UID, context);
                }
                else
                {
                    // Activate prepared inactive GOs before vanilla Init so GetComponentsInChildren(false) finds them.
                    ActivatePreparedConditionGos(combatState, character.UID, context);
                    combatState.Init(characterAI);
                }

                // Long stamp after Init: prevents AICSkillAvailable from firing immediately when AIRoot/combat state becomes active.
                EnemyAIStabilizationService.StampConditions(character, $"{context}:post-init", EnemyAIStabilizationService.DefaultStampDelaySeconds);

                bool reenabled = false;
                if (allowReenable)
                {
                    reenabled = ReenableTopLevelConditions(combatState, character, character.UID, context);
                }
                else if (reenableConditions)
                {
                    StampTopLevelConditions(combatState, character.UID, context, 30f);
                }

                bool activationComplete = initialized && (!reenableConditions || allowReenable ? reenabled || !reenableConditions : true);
                // When reenable requested and allowed, ReenableTopLevelConditions false means it bailed (e.g. unowned AIRoot active) - treat as incomplete.
                if (reenableConditions && allowReenable && !reenabled)
                    activationComplete = false;

                RestoreDiagnostics.Breadcrumb(activationComplete ? "combat-ai-init-after" : "combat-ai-init-incomplete", character.UID,
                    $"context={context} reenable={allowReenable} requestedReenable={reenableConditions} combatActive={combatActive} initialized={initialized} reenabled={reenabled}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@FinalizeCombatAI uid='{character.UID}' context='{context}' reenable={reenableConditions} combatActive={combatActive} complete={activationComplete}");
#endif
                return activationComplete;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@FinalizeCombatAI failed uid='{character?.UID}' context='{context}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static bool RefreshActiveCombatConditions(CharacterAI characterAI, AISCombat combatState, string uid, string context)
        {
            // Lifecycle invariant: only mutate/init conditions while AIRoot is disabled.
            Character character = characterAI?.Character;
            if (characterAI?.AIStatesRoot != null && characterAI.AIStatesRoot.gameObject.activeInHierarchy
                && !EnemyAIStabilizationService.TryEnsureAIRootDisabledForMutation(character, characterAI, $"refresh:{context}"))
            {
                RestoreDiagnostics.Breadcrumb("combat-ai-refresh-bail-airoot-active", uid, $"context={context}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@RefreshActiveCombatConditions bail: AIRoot active uid='{uid}' context='{context}'");
#endif
                return false;
            }

            // Active/current combat state must not be deactivated/reinitialized via AIState.Init().
            // Refresh condition list and initialize only newly attached conditions.
            AICondition[] conditions = combatState.GetComponentsInChildren<AICondition>(true);
            if (conditions == null)
                return true;

            combatState.m_characterAI = characterAI;
            combatState.m_character = characterAI.Character;
            combatState.m_conditions = conditions;

            int initialized = 0;
            int activatedGos = 0;
            for (int i = 0; i < conditions.Length; i++)
            {
                AICondition condition = conditions[i];
                if (condition == null)
                    continue;

                // Activate prepared inactive GOs inside owned AIRoot-disabled window before Init.
                if (!condition.gameObject.activeSelf)
                {
                    condition.gameObject.SetActive(true);
                    activatedGos++;
                }
                ActivateConditionChildEffectGos(condition);

                condition.ParentState = combatState;
                if (!condition.m_initialized)
                {
                    condition.Init(characterAI);
                    condition.ParentState = combatState;
                    initialized++;
                }

                // Prevent immediate evaluation on next Update after attach/refresh.
                EnemyAIConditionStampUtility.Stamp(condition, Time.time + EnemyAIStabilizationService.DefaultStampDelaySeconds);
            }

            if (initialized > 0 || activatedGos > 0)
                RestoreDiagnostics.Breadcrumb("combat-ai-refresh-active", uid, $"count={initialized} activatedGos={activatedGos} context={context}");
            return true;
        }

        public bool ReenableCombatConditions(Character character, string context = "reenable-combat-conditions", string activationOwner = null)
        {
            try
            {
                if (character == null)
                    return false;

                CharacterAI characterAI = character.GetComponentInChildren<CharacterAI>();
                AISCombat combatState = characterAI?.AIStatesRoot?.GetComponentInChildren<AISCombat>(true);
                if (characterAI == null || combatState == null)
                    return false;

                string uid = character.UID;
                if (!string.IsNullOrEmpty(uid) && EnemySpawnRestoreReadiness.ShouldDeferRestoreActivation(uid, activationOwner))
                {
                    RestoreDiagnostics.Breadcrumb("combat-ai-reenable-bail-owner", uid,
                        $"context={context} owner={activationOwner} current={EnemySpawnRestoreReadiness.GetRestoreActivationOwner(uid)}");
                    StampTopLevelConditions(combatState, uid, context, EnemyAIStabilizationService.DefaultStampDelaySeconds);
                    return false;
                }

                CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
                if (!safety.IsSafe)
                {
                    const float blockSeconds = 30f;
                    RestoreDiagnostics.Breadcrumb("combat-ai-reenable-blocked", character.UID, $"context={context} kind=sync reason={safety.Reason}");
                    StampTopLevelConditions(combatState, character.UID, context, blockSeconds);
                    EnemyAIStabilizationService.StampConditions(character, $"{context}:reenable-combat-skill-blocked-sync", blockSeconds);
#if DEBUG
                    global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogSnapshot(character, $"reenable-blocked:{context}", null, null);
#endif
                    return true; // intentional hold, not a transient AIRoot-window failure
                }

                bool reenabled = ReenableTopLevelConditions(combatState, character, character.UID, context);
#if DEBUG
                if (reenabled)
                    global::OutwardGameSettings.Utility.Enemies.Diagnostics.EnemySpawnStateEquivalenceDiagnostics.LogSnapshot(character, $"reenable-ok:{context}", null, null);
#endif
                return reenabled;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySkillsManager@ReenableCombatConditions failed uid='{character?.UID}' context='{context}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        /// <summary>
        /// Re-enables top-level (non-SubCondition) AIConditions after AISCombat.Init.
        /// Lifecycle invariant: full chain must be prepared+initialized+stamped before enable, and AIRoot must stay disabled
        /// until post-enable settle/stamp. This prevents AICSkillAvailable from firing into cast/attack before runtime is ready.
        /// </summary>
        private static bool ReenableTopLevelConditions(AISCombat combatState, Character character, string uid, string context)
        {
            if (combatState == null)
                return false;

            try
            {
                // Lifecycle invariant: never enable AI conditions while AIRoot is active. Legitimate callers
                // must run inside EnemyAIStabilizationService.RunWithAIRootDisabled.
                CharacterAI ai = character?.GetComponentInChildren<CharacterAI>();
                if (ai?.AIStatesRoot != null && ai.AIStatesRoot.gameObject.activeInHierarchy
                    && !EnemyAIStabilizationService.TryEnsureAIRootDisabledForMutation(character, ai, $"reenable:{context}"))
                {
                    RestoreDiagnostics.Breadcrumb("combat-ai-reenable-bail-airoot-active", uid, $"context={context}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemySkillsManager@ReenableTopLevelConditions bail: AIRoot active uid='{uid}' context='{context}'");
#endif
                    StampTopLevelConditions(combatState, uid, context, EnemyAIStabilizationService.DefaultStampDelaySeconds);
                    return false;
                }

                AICondition[] conditions = combatState.GetComponentsInChildren<AICondition>(true);
                if (conditions == null || conditions.Length == 0)
                    return true;

                int reenabled = 0;
                int heldUnsafe = 0;
                int heldUninitialized = 0;
                float stampDelay = EnemyAIStabilizationService.DefaultStampDelaySeconds;
                for (int i = 0; i < conditions.Length; i++)
                {
                    AICondition condition = conditions[i];
                    if (condition == null)
                        continue;

                    // SubConditions/ChildConditions are managed by their parent condition; do not force-enable.
                    if (condition.SubCondition)
                        continue;

                    // Activate prepared inactive GOs inside safe AIRoot-disabled window.
                    if (!condition.gameObject.activeSelf)
                        condition.gameObject.SetActive(true);
                    ActivateConditionChildEffectGos(condition);

                    // Defensive: never enable an uninitialized condition. AICSkillAvailable.Update NREs on null m_characterAI.
                    if (!condition.m_initialized)
                    {
                        if (ai != null)
                        {
                            try
                            {
                                condition.Init(ai);
                                condition.ParentState = combatState;
                                RestoreDiagnostics.Breadcrumb("combat-ai-init-defensive", uid,
                                    $"cond={condition.GetType().Name} ctx={context}");
                            }
                            catch (Exception initEx)
                            {
                                RestoreDiagnostics.Breadcrumb("combat-ai-init-defensive-failed", uid,
                                    $"cond={condition.GetType().Name} err={initEx.GetType().Name} ctx={context}");
                            }
                        }

                        if (!condition.m_initialized)
                        {
                            if (condition.enabled)
                                condition.enabled = false;
                            EnemyAIConditionStampUtility.Stamp(condition, Time.time + 30f);
                            heldUninitialized++;
                            continue;
                        }
                    }

                    // Full chain must be present before enabling: condition initialized, effect refs/components wired.
                    if (!HasValidPreparedChain(condition))
                    {
                        if (condition.enabled)
                            condition.enabled = false;
                        EnemyAIConditionStampUtility.Stamp(condition, Time.time + 30f);
                        heldUninitialized++;
                        RestoreDiagnostics.Breadcrumb("combat-ai-skip-invalid-chain", uid,
                            $"cond={condition.GetType().Name} ctx={context}");
                        continue;
                    }

                    EnableConditionEffectComponents(condition);

                    // Always stamp top-level conditions before enabling to avoid immediate fire on reset/enter.
                    EnemyAIConditionStampUtility.Stamp(condition, Time.time + stampDelay);

                    // Only NPC-unsafe deployable skill conditions are held/disabled (no skill drop).
                    if (IsConditionUnsafeToEnable(character, condition, context))
                    {
                        if (condition.enabled)
                            condition.enabled = false;
                        EnemyAIConditionStampUtility.Stamp(condition, Time.time + 30f);
                        heldUnsafe++;
                        continue;
                    }

                    if (!condition.enabled)
                    {
                        condition.enabled = true;
                        reenabled++;
                    }

                    // Post-enable stamp: keep long delay after enabling.
                    EnemyAIConditionStampUtility.Stamp(condition, Time.time + stampDelay);
                }

                if (reenabled > 0)
                    RestoreDiagnostics.Breadcrumb("combat-ai-reenable-conditions", uid, $"count={reenabled} context={context}");
                if (heldUnsafe > 0)
                    RestoreDiagnostics.Breadcrumb("combat-ai-held-unsafe-conditions", uid, $"count={heldUnsafe} context={context}");
                if (heldUninitialized > 0)
                    RestoreDiagnostics.Breadcrumb("combat-ai-held-uninitialized-conditions", uid, $"count={heldUninitialized} context={context}");

                return heldUninitialized == 0;
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("combat-ai-reenable-error", uid, $"context={context} err={ex.GetType().Name}");
                OutwardGameSettings.LogMessage($"EnemySkillsManager@ReenableTopLevelConditions failed uid='{uid}' context='{context}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
                return false;
            }
        }

        private static bool HasValidPreparedChain(AICondition condition)
        {
            try
            {
                if (condition == null)
                    return false;

                if (!condition.m_initialized)
                    return false;

                AICSkillAvailable skillCondition = condition as AICSkillAvailable;
                if (skillCondition == null)
                    return true; // non-skill top-level conditions: init is the main guard

                if (skillCondition.SkillToCheck == null)
                    return false;

                Transform fxTrans = skillCondition.GroupValidEffectTrans;
                if (fxTrans == null)
                    return false;

                AIEUseSkill[] effects = fxTrans.GetComponentsInChildren<AIEUseSkill>(true);
                if (effects == null || effects.Length == 0)
                    return false;

                for (int i = 0; i < effects.Length; i++)
                {
                    AIEUseSkill fx = effects[i];
                    if (fx != null && fx.SkillToUse != null)
                        return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsConditionUnsafeToEnable(Character character, AICondition condition, string context)
        {
            try
            {
                AICSkillAvailable skillCondition = condition as AICSkillAvailable;
                if (skillCondition == null)
                    return false;

                Skill skill = skillCondition.SkillToCheck;
                if (skill == null)
                    return false;

                return !EnemyCombatSkillSafety.IsSkillSafeToEnable(character, skill, context);
            }
            catch
            {
                // Do not block unknown condition types on inspection failure.
                return false;
            }
        }

        private static void StampTopLevelConditions(AISCombat combatState, string uid, string context, float delaySeconds)
        {
            if (combatState == null)
                return;

            try
            {
                AICondition[] conditions = combatState.GetComponentsInChildren<AICondition>(true);
                if (conditions == null || conditions.Length == 0)
                    return;

                float targetTime = Time.time + Mathf.Max(0f, delaySeconds);
                int stamped = 0;
                for (int i = 0; i < conditions.Length; i++)
                {
                    AICondition condition = conditions[i];
                    if (condition == null || condition.SubCondition)
                        continue;

                    EnemyAIConditionStampUtility.Stamp(condition, targetTime);
                    stamped++;
                }

                if (stamped > 0)
                    RestoreDiagnostics.Breadcrumb("combat-ai-stamp-conditions", uid, $"count={stamped} delay={delaySeconds:F2} context={context}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("combat-ai-stamp-error", uid, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@StampTopLevelConditions failed uid='{uid}' context='{context}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void ActivateConditionChildEffectGos(AICondition condition)
        {
            if (condition == null)
                return;

            try
            {
                // Prepared conditions are created inactive (GO + effect GO). Activate effect GOs only when
                // condition GO is active/being activated inside a safe AIRoot-disabled window.
                Transform validFx = condition.GroupValidEffectTrans;
                if (validFx != null && !validFx.gameObject.activeSelf)
                    validFx.gameObject.SetActive(true);

                Transform invalidFx = condition.GroupInvalidEffectTrans;
                if (invalidFx != null && !invalidFx.gameObject.activeSelf)
                    invalidFx.gameObject.SetActive(true);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@ActivateConditionChildEffectGos failed cond='{condition?.name}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void EnableConditionEffectComponents(AICondition condition)
        {
            if (condition == null)
                return;

            try
            {
                EnableEffectsOnTransform(condition.GroupValidEffectTrans);
                EnableEffectsOnTransform(condition.GroupInvalidEffectTrans);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@EnableConditionEffectComponents failed cond='{condition?.name}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void EnableEffectsOnTransform(Transform fxTransform)
        {
            if (fxTransform == null)
                return;

            try
            {
                AIEffect[] effects = fxTransform.GetComponentsInChildren<AIEffect>(true);
                if (effects == null)
                    return;

                for (int i = 0; i < effects.Length; i++)
                {
                    AIEffect fx = effects[i];
                    if (fx != null && !fx.enabled)
                        fx.enabled = true;
                }
            }
            catch
            {
                // ignore
            }
        }

        private static void ActivatePreparedConditionGos(AISCombat combatState, string uid, string context)
        {
            if (combatState == null)
                return;

            try
            {
                AICondition[] conditions = combatState.GetComponentsInChildren<AICondition>(true);
                if (conditions == null)
                    return;

                int activated = 0;
                for (int i = 0; i < conditions.Length; i++)
                {
                    AICondition condition = conditions[i];
                    if (condition == null)
                        continue;

                    if (!condition.gameObject.activeSelf)
                    {
                        condition.gameObject.SetActive(true);
                        activated++;
                    }
                    ActivateConditionChildEffectGos(condition);
                }

                if (activated > 0)
                    RestoreDiagnostics.Breadcrumb("combat-ai-activate-prepared-gos", uid, $"count={activated} context={context}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("combat-ai-activate-prepared-gos-error", uid, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@ActivatePreparedConditionGos failed uid='{uid}' context='{context}': {ex.Message}");
#endif
            }
        }

        private static bool IsNpcUnsafeAISkill(Skill skill)
        {
            try
            {
                if (skill == null)
                    return false;

                // NPC AI cannot safely use player deployable placement flow (Character.StartDeploy NRE).
                // BasicDeployable is an ItemExtension; skill/item may carry it as a component.
                if (skill.GetComponent<BasicDeployable>() != null)
                    return true;
                if (skill.GetComponentInChildren<BasicDeployable>(true) != null)
                    return true;

                // Defensive: some deployables may be named/typed with "Deployable".
                string typeName = skill.GetType().Name;
                if (!string.IsNullOrEmpty(typeName) && typeName.IndexOf("Deployable", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            catch
            {
                // ignore - do not block on inspection failure
            }

            return false;
        }

        private static bool IsSkillAttachedToAI(AISCombat combatState, Skill skill)
        {
            try
            {
                if (combatState == null || skill == null)
                    return false;

                AICSkillAvailable[] conditions = combatState.GetComponentsInChildren<AICSkillAvailable>(true);
                if (conditions == null)
                    return false;

                for (int i = 0; i < conditions.Length; i++)
                {
                    AICSkillAvailable condition = conditions[i];
                    Skill checkedSkill = condition?.SkillToCheck;
                    if (checkedSkill == null)
                        continue;

                    if (checkedSkill == skill)
                        return true;

                    if (checkedSkill.ItemID == skill.ItemID)
                        return true;
                }

                return false;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@IsSkillAttachedToAI failed: {ex.Message}");
#else
                _ = ex;
#endif
                return false;
            }
        }

        private static Skill GetLearnedSkill(CharacterSkillKnowledge skillKnowledge, int skillId)
        {
            try
            {
                IList<Item> learnedItems = skillKnowledge?.GetLearnedItems();
                if (learnedItems == null)
                    return null;

                for (int i = 0; i < learnedItems.Count; i++)
                {
                    if (learnedItems[i] is Skill skill && skill.ItemID == skillId)
                        return skill;
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@GetLearnedSkill failed skillId={skillId}: {ex.Message}");
#else
                _ = ex;
#endif
            }

            return null;
        }

        private static void SafeDestroyItem(Item item)
        {
            try
            {
                if (item == null || string.IsNullOrEmpty(item.UID))
                    return;

                ItemManager.Instance?.DestroyItem(item.UID);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillsManager@SafeDestroyItem failed itemId={item?.ItemID}: {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        public bool GetRandomSkills(Weapon.WeaponType type, out List<int> addSkillsIds, int randomSkillLearnCount = -1)
        {
            addSkillsIds = new List<int>();

            if (!skills.TryGetValue(type, out List<int> skillIds))
            {
                return false;
            }

            int maxSkillsDice = skillIds.Count > 10 ? 10 : skillIds.Count;

            if(randomSkillLearnCount < 0)
                randomSkillLearnCount = UnityEngine.Random.Range(0, maxSkillsDice);
            else if(randomSkillLearnCount > skillIds.Count)
                randomSkillLearnCount = skillIds.Count - 1;

            int weaponlessSkillsCount = UnityEngine.Random.Range(0, randomSkillLearnCount);

            if (weaponlessSkillsCount != randomSkillLearnCount)
            {
                if(GetRandomSkillsOfWeaponType(type, out List<int> addWeaponSkillsIds, randomSkillLearnCount - weaponlessSkillsCount))
                {
                    addSkillsIds.AddRange(addWeaponSkillsIds);
                }
            }

            if(GetRandomWeaponlessSkills(out List<int> addWeaponlessSkillsIds, weaponlessSkillsCount))
            {
                addSkillsIds.AddRange(addWeaponlessSkillsIds);
            }

            return true;
        }

        public bool GetRandomWeaponlessSkills(out List<int> addSkillsIds, int randomSkillLearnCount = -1)
        {
            int maxSkillsDice = weaponlessSkills.Count > 10 ? 10 : weaponlessSkills.Count;

            if(randomSkillLearnCount < 0)
                randomSkillLearnCount = UnityEngine.Random.Range(0, maxSkillsDice);
            else if(randomSkillLearnCount > weaponlessSkills.Count)
                randomSkillLearnCount = weaponlessSkills.Count - 1;

            List<int> availableSkills = new List<int>(weaponlessSkills);
            addSkillsIds = new List<int>();

            for(int currentSkill = 0; currentSkill < randomSkillLearnCount; currentSkill++)
            {
                int randomSkill = UnityEngine.Random.Range(0, availableSkills.Count);
                addSkillsIds.Add(availableSkills[randomSkill]);
                availableSkills.RemoveAt(randomSkill);
            }
            return true;

        }

        public bool GetRandomSkillsOfWeaponType(Weapon.WeaponType weaponType, out List<int> addSkillsIds, int randomSkillLearnCount = -1)
        {
            if (!skills.TryGetValue(weaponType, out List<int> skillIds))
            {
                addSkillsIds = new List<int>();
                return false;
            }

            int maxSkillsDice = skillIds.Count > 10 ? 10 : skillIds.Count;

            if(randomSkillLearnCount < 0)
                randomSkillLearnCount = UnityEngine.Random.Range(0, maxSkillsDice);
            else if(randomSkillLearnCount > skillIds.Count)
                randomSkillLearnCount = skillIds.Count - 1;

            List<int> availableSkills = new List<int>(skillIds);
            addSkillsIds = new List<int>();

            for(int currentSkill = 0; currentSkill < randomSkillLearnCount; currentSkill++)
            {
                int randomSkill = UnityEngine.Random.Range(0, availableSkills.Count);
                addSkillsIds.Add(availableSkills[randomSkill]);
                availableSkills.RemoveAt(randomSkill);
            }
            return true;
        }

        public void RemoveSkillPrerequisites(Skill skill)
        {
            if (skill == null)
                return;

            skill.ManaCost = 0f;
            skill.StaminaCost = 0f;
            skill.HealthCost = 0f;
            skill.Cooldown = 8f;
            skill.m_additionalConditions = new Skill.ActivationCondition[] { };
            skill.RequiredItems = null;
        }

        public int GetRandomWeaponlessSkillId()
        {
            return UnityEngine.Random.Range(0, weaponlessSkills.Count);
        }

        public bool GetRandomSkillOfWeaponType(Weapon.WeaponType weaponType, out int skillId)
        {
            if (!skills.TryGetValue(weaponType, out List<int> skillIds))
            {
                skillId = -1;
                return false;
            }

            int skillIndex = UnityEngine.Random.Range(0, skillIds.Count);
            skillId = skillIds[skillIndex];
            return true;
        }

        public bool GetUnownedRandomSkillOfWeaponType(Character character, Weapon.WeaponType weaponType, out int skillId)
        {
            skillId = -1;

            if (!skills.TryGetValue(weaponType, out List<int> skillIds))
                return false;

            if (!GetUnownedSkillFromList(character, skillIds, out skillId))
                return false;

            return true;
        }

        public bool GetUnownedRandomWeaponlessSkill(Character character, out int skillId)
        {
            if (!GetUnownedSkillFromList(character, weaponlessSkills, out skillId))
                return false;

            return true;
        }

        public bool GetUnownedRandomWeaponSkill(Character character, out int skillId)
        {
            skillId = -1;
            Weapon.WeaponType[] weaponTypes = Enum.GetValues(typeof(Weapon.WeaponType))
                .Cast<Weapon.WeaponType>()                       // cast to the correct type
                .OrderBy(x => UnityEngine.Random.value)          // randomize order
                .ToArray();      

            foreach (Weapon.WeaponType weaponType in weaponTypes)
            {
                if(GetUnownedRandomSkillOfWeaponType(character, weaponType, out skillId))
                    return true;
            }

            return false;
        }

        public bool GetUnownedSkillFromList(Character character, List<int> providedAvailableSkillsIds, out int skillId)
        {
            skillId = -1;

            List<int> availableSkillsIds = new List<int>(providedAvailableSkillsIds);
            List<Item> learnedSkills = character.Inventory.SkillKnowledge.m_learnedItems;

            availableSkillsIds.RemoveAll(skillId => learnedSkills.Any(item => item.ItemID == skillId));

            if (availableSkillsIds.Count == 0)
                return false;

            int skillIndex = UnityEngine.Random.Range(0, availableSkillsIds.Count);
            skillId = availableSkillsIds[skillIndex];

            return true;
        }
    }
}
