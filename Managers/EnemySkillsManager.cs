using HarmonyLib;
using MapMagic;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.Restore;
using OutwardGameSettings.Utility.Enemies.Restore.Gates;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Logging;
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

        public SkillAttachResult SetSkill(EnemyTemplate template, int skillId)
        {
            if (template == null || !template.CharacterExists)
            {
                LogService.LogError($"SetSkill character null! skillId={skillId}");
                return SkillAttachResult.Fail("character null");
            }

            return SetSkill(template.Character, skillId);
        }

        /// <summary>Gate used to decide whether a skill may be attached (DIP, OCP).</summary>
        public ISkillAttachGate SkillAttachGate { get; set; } = new SkillAttachGate();

        public SkillAttachResult SetSkill(Character character, int skillId)
        {
            if (character?.Inventory?.SkillKnowledge == null)
            {
                LogService.LogError($"you can only attach skills when Character is spawned. Make sure Character.Inventory.SkillKnowledge exist! skillId={skillId}");
                return SkillAttachResult.Fail("SkillKnowledge null");
            }

            if (skillId <= 0)
            {
                LogService.LogError($"tried to attach skill with invalid id: {skillId}");
                return SkillAttachResult.Fail("invalid skill id");
            }

            if (ItemManager.Instance == null)
            {
                LogService.LogError($"ItemManager.Instance is null; cannot attach skill id={skillId}");
                return SkillAttachResult.Fail("ItemManager null");
            }

            //Skill skill = (Skill)ResourcesPrefabManager.Instance.GenerateItem(skillId.ToString());
            //Skill skill = (Skill)ResourcesPrefabManager.Instance.GetItemPrefab(skillId);
            Skill skill = null;
            try
            {
                skill = ItemManager.Instance.GenerateItemNetwork(skillId) as Skill;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"GenerateItemNetwork threw for skill id={skillId}");
                return SkillAttachResult.Fail($"generate threw: {ex.Message}");
            }

            if (skill == null)
            {
                // "certain type" + missing: cannot attach -> error + skip
                LogService.LogError($"tried to attach missing/non-Skill id={skillId}; skipping");
                return SkillAttachResult.Fail("not a Skill");
            }

            // Gate: skill must be attachable; cannot attach -> log error + skip.
            var gateContext = new SkillAttachContext
            {
                Character = character,
                SkillItemId = skillId,
                Skill = skill
            };

            SkillAttachDecision decision;
            try
            {
                decision = SkillAttachGate.Evaluate(gateContext);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"skill attach gate threw for id={skillId}");
                SafeDestroySkill(skill);
                return SkillAttachResult.Fail($"gate threw: {ex.Message}");
            }

            if (!decision.CanAttach)
            {
                LogService.LogError($"cannot attach skill id={skillId}; skipping: {decision.Reason}");
                SafeDestroySkill(skill);
                return SkillAttachResult.Fail(decision.Reason);
            }

            bool added;
            try
            {
                RemoveSkillPrerequisites(skill);
                skill.transform.SetParent(character.Inventory.SkillKnowledge.transform);
                skill.ForceUpdateParentChange();
                character.Inventory.SkillKnowledge.AddItem(skill);
                added = true;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"AddItem failed for skill id={skillId}");
                SafeDestroySkill(skill);
                return SkillAttachResult.Fail($"AddItem threw: {ex.Message}");
            }

            if (!added)
                return SkillAttachResult.Fail("AddItem failed");

            bool aiAttached = AttachSkillToAI(character, skill);
            if (!aiAttached)
            {
                LogService.LogError($"skill id={skillId} could not be attached to AI; skipping");
                try { character.Inventory.SkillKnowledge.RemoveItem(skill); }
                catch (Exception ex) { LogService.LogException(ex, $"RemoveItem rollback failed id={skillId}"); }
                SafeDestroySkill(skill);
                return SkillAttachResult.Fail("AttachSkillToAI failed");
            }

            return SkillAttachResult.Ok();
        }

        private void SafeDestroySkill(Skill skill)
        {
            try
            {
                if (skill == null) return;
                ItemManager.Instance?.DestroyItem(skill.UID);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"SafeDestroySkill failed id={skill?.ItemID}");
            }
        }

        public bool AttachSkillToAI(Character character, Skill skill)
        {
            try
            {
                if (character == null || skill == null)
                    return false;

                RemoveSkillPrerequisites(skill);

                CharacterAI characterAI = character.GetComponentInChildren<CharacterAI>();
                if (characterAI == null)
                {
                    LogService.LogError("missing CharacterAI! Cannot attach skill.");
                    return false;
                }

                if (characterAI.AIStatesRoot == null)
                {
                    LogService.LogError("missing AIStatesRoot! Cannot attach skill.");
                    return false;
                }

                AISCombat combatState = characterAI.AIStatesRoot.GetComponentInChildren<AISCombat>(true);
                if (combatState == null)
                {
                    LogService.LogError($"missing AISCombat! Cannot attach skill. {characterAI.AIStatesRoot?.name}");
                    return false;
                }

                combatState.gameObject.SetActive(true);

                // use if he can
                AICSkillAvailable skillUseCondition = new GameObject($"Condition_{skill.Name}").AddComponent<AICSkillAvailable>();
                skillUseCondition.SkillToCheck = skill;
                //skillUseCondition.m_characterAI = characterAI;
                skillUseCondition.transform.SetParent(combatState.transform);
                skillUseCondition.SubCondition = false;
                skillUseCondition.ChildConditions = Array.Empty<AICondition>();

                //skillUseCondition.m_subConditionsValid = true;
                //skillUseCondition.m_timeOfLastUpdate = 0.0f;

                //AICTargetInRange skillTargetInRangeCondition = skillUseCondition.transform.gameObject.AddComponent<AICTargetInRange>();
                //skillTargetInRangeCondition.m_characterAI = characterAI;
                //skillTargetInRangeCondition.transform.SetParent(combatMeele.transform);

                //skillTargetInRangeCondition.SubCondition = true;
                //skillUseCondition.ChildConditions = new AICondition[] { skillTargetInRangeCondition };

                //skillUseCondition.m_conditions = new AICondition[] {skillTargetInRangeCondition};

                AIEUseSkill effectUseSkill = new GameObject($"ValidEffects").AddComponent<AIEUseSkill>();
                effectUseSkill.transform.SetParent(skillUseCondition.transform);
                effectUseSkill.SkillToUse = skill;

                //skillTargetInRangeCondition.m_validEffects = new AIEffect[] { effectUseSkill };
                //skillUseCondition.m_validEffects = new AIEffect[] { effectUseSkill };

                skillUseCondition.GroupValidEffectTrans = effectUseSkill.transform;
                //combatMeele.m_conditions = new AICondition[] { skillTargetInRangeCondition, skillTargetInRangeCondition };
                combatState.Init(characterAI);
                return true;
            }
            catch (Exception e)
            {
                LogService.LogException(e, "AttachSkillToAI we encountered an error");
                return false;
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
            skill.ManaCost = 0;
            skill.Cooldown = 8;
            skill.m_additionalConditions = new Skill.ActivationCondition[] { };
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
