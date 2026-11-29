using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Helpers;
using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.AI
{
    internal enum CombatSkillSafetyState
    {
        Safe = 0,
        SyncFixable = 1,
        ConfigIncompatible = 2,
    }

    internal readonly struct CombatSkillSafetyDecision
    {
        public readonly CombatSkillSafetyState State;
        public readonly string Reason;

        public bool IsSafe => State == CombatSkillSafetyState.Safe;
        public bool IsSyncFixable => State == CombatSkillSafetyState.SyncFixable;
        public bool IsConfigIncompatible => State == CombatSkillSafetyState.ConfigIncompatible;

        public CombatSkillSafetyDecision(CombatSkillSafetyState state, string reason)
        {
            State = state;
            Reason = reason ?? string.Empty;
        }
    }

    /// <summary>
    /// DRY authority for "is it safe to enable/finalize combat skill AI on this character?".
    /// Prevents StartAttack/weapon-cast NREs from missing CurrentWeapon or incompatible weapon/config.
    /// No Harmony patches; uses direct publicized fields.
    /// </summary>
    internal static class EnemyCombatSkillSafety
    {
        public static CombatSkillSafetyDecision Evaluate(Character character, string context = null)
        {
            try
            {
                if (character == null || character.IsDead)
                    return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "no-character");

                CharacterInventory inventory = character.Inventory;
                CharacterEquipment equip = inventory?.Equipment;
                if (equip == null)
                    return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "no-equipment");

                EquipmentSlot rightSlot = equip.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                EquipmentSlot leftSlot = equip.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.LeftHand);
                Weapon rightWeapon = rightSlot?.EquippedItem as Weapon;
                Weapon leftWeapon = leftSlot?.EquippedItem as Weapon;
                Weapon currentWeapon = character.CurrentWeapon;

                bool rightIsEligibleMainHand = rightWeapon != null && EnemySpawnStateService.IsEligibleMainHandCurrentWeapon(rightWeapon);
                if (rightIsEligibleMainHand)
                {
                    if (EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character))
                    {
                        return new CombatSkillSafetyDecision(
                            CombatSkillSafetyState.SyncFixable,
                            $"mainhand-currentweapon-unsynced right={rightWeapon.ItemID} cur={currentWeapon?.ItemID ?? 0}");
                    }

                    return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "mainhand-currentweapon-synced");
                }

                // Pistol_OH/Chakram_OH offhand-only configs legitimately have no Character.CurrentWeapon.
                // Blocking combat skill AI here breaks valid gunners. Restore/fresh equivalence and correct
                // AIType/skill attachment should prevent incompatible attack selection.
                if (IsProjectileOffhandWeapon(rightWeapon) || IsProjectileOffhandWeapon(leftWeapon))
                {
#if DEBUG
                    RestoreDiagnostics.Breadcrumb("combat-skill-safety-offhand-only", character.UID,
                        $"left={DescribeWeapon(leftWeapon)} right={DescribeWeapon(rightWeapon)} cur={currentWeapon?.ItemID ?? 0} ctx={context}");
#endif
                    return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "offhand-projectile-no-currentweapon");
                }

                // Unarmed/no-weapon or melee-offhand-only configs: safe to enable combat AI/skills.
                return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "no-currentweapon-dependent-mainhand");
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyCombatSkillSafety@Evaluate failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                // Fail open for unexpected inspection errors to avoid permanent AI disable on benign issues.
                return new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, $"inspect-error:{ex.GetType().Name}");
            }
        }

        public static bool CanSafelyEnableCombatSkills(Character character, string context = null)
        {
            return Evaluate(character, context).IsSafe;
        }

        public static bool TryRepairSyncable(Character character, string context)
        {
            try
            {
                CombatSkillSafetyDecision decision = Evaluate(character, context);
                if (!decision.IsSyncFixable)
                    return decision.IsSafe;

                EnemySpawnStateService.TrySyncMainHandCurrentWeaponFromSlot(character, context ?? "combat-skill-safety-sync");
                return Evaluate(character, context).IsSafe;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Per-skill AI enablement check. Only blocks NPC-unsafe deployable skills from AI condition activation.
        /// Does NOT gate ambiguous/projectile AttackSkills: wave-spawn gating already proved safe and restore crashes
        /// were caused by skill-add throttling/lifecycle, not missing skill gates. Skill base requirements and
        /// runtime weapon/ammo checks remain the authority at use time.
        /// </summary>
        public static bool IsSkillSafeToEnable(Character character, Skill skill, string context = null)
        {
            try
            {
                if (character == null || character.IsDead || skill == null)
                    return false;

                // NPC-unsafe deployables must never be AI-enabled.
                if (IsNpcUnsafeDeployableSkill(skill))
                {
                    RestoreDiagnostics.Breadcrumb("combat-skill-hold-npc-unsafe", character.UID,
                        $"skill={skill.ItemID} type={skill.GetType().Name} ctx={context}");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyCombatSkillSafety@IsSkillSafeToEnable failed uid='{character?.UID}' skillId={skill?.ItemID} context='{context}': {ex.Message}");
#endif
                // Fail closed only for unexpected inspection errors on this specific skill.
                return false;
            }
        }

        private static bool IsNpcUnsafeDeployableSkill(Skill skill)
        {
            try
            {
                if (skill == null)
                    return false;
                if (skill.GetComponent<BasicDeployable>() != null || skill.GetComponentInChildren<BasicDeployable>(true) != null)
                    return true;
                string typeName = skill.GetType().Name;
                return !string.IsNullOrEmpty(typeName) && typeName.IndexOf("Deployable", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }


        private static bool IsProjectileOffhandWeapon(Weapon weapon)
        {
            if (weapon == null)
                return false;

            Weapon.WeaponType type = weapon.Type;
            return type == Weapon.WeaponType.Pistol_OH || type == Weapon.WeaponType.Chakram_OH;
        }

        private static bool IsProjectileLikeWeapon(Weapon weapon)
        {
            if (weapon == null)
                return false;

            try
            {
                if (weapon is ProjectileWeapon)
                    return true;
            }
            catch
            {
                // ignore type inspection failure
            }

            return weapon.Type == Weapon.WeaponType.Bow;
        }

        private static string DescribeWeapon(Weapon weapon)
        {
            if (weapon == null)
                return "null";

            try
            {
                return $"{weapon.ItemID}:{weapon.Type}:{weapon.UID}";
            }
            catch
            {
                return weapon.ItemID.ToString();
            }
        }
    }
}
