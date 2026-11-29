#if DEBUG
using HarmonyLib;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.AI;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Patches
{
    /// <summary>
    /// DEBUG-only diagnostic. Logs skill-use context before AIEUseSkill.PerformEffect executes.
    /// No behavior change, no vanilla fix - investigation only per AGENTS.md restore-crash policy.
    /// </summary>
    [HarmonyPatch(typeof(AIEUseSkill), nameof(AIEUseSkill.PerformEffect))]
    internal static class Patch_AIEUseSkill_PerformEffect_Diagnostic
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, float> LastLogRealtime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private static FieldInfo _disableAIRootField;

        static void Prefix(AIEUseSkill __instance, CharacterAI _owner)
        {
            try
            {
                Character character = _owner?.Character;
                string uid = character?.UID;
                if (string.IsNullOrEmpty(uid))
                    return;

                float now = Time.realtimeSinceStartup;
                lock (Sync)
                {
                    if (LastLogRealtime.TryGetValue(uid, out float last) && now - last < 0.5f)
                        return;
                    LastLogRealtime[uid] = now;
                }

                Skill skill = __instance?.SkillToUse;
                int skillId = skill?.ItemID ?? 0;
                string skillName = SafeGet(() => skill?.Name) ?? "null";
                string skillType = skill != null ? skill.GetType().Name : "null";

                Weapon cur = character?.CurrentWeapon;
                Weapon right = character?.Inventory?.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand)?.EquippedItem as Weapon;
                Weapon left = character?.Inventory?.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.LeftHand)?.EquippedItem as Weapon;

                bool aiRootActive = _owner?.AIStatesRoot != null && _owner.AIStatesRoot.gameObject.activeInHierarchy;
                bool disableAIRoot = SafeGetDisableAIRoot(_owner);
                string owner = EnemySpawnRestoreReadiness.GetRestoreActivationOwner(uid);
                bool restore = EnemySpawnRestoreReadiness.IsRestoreInProgress(uid);
                bool grace = EnemySpawnRestoreReadiness.IsInRestoreGrace(uid);

                string detail =
                    $"skill={skillId}:{skillName}:{skillType}" +
                    $" cur={DescribeWeapon(cur)} right={DescribeWeapon(right)} left={DescribeWeapon(left)}" +
                    $" atkRelease={SafeGetBool(() => cur != null && cur.AttackOnRelease)}" +
                    $" sheathed={SafeGetBool(() => character.Sheathed)} charging={SafeGetBool(() => character.CurrentlyChargingAttack)}" +
                    $" aiState={SafeGet(() => _owner.CurrentAiState?.GetType().Name) ?? "null"}" +
                    $" aiRootActive={aiRootActive} disableAIRoot={disableAIRoot}" +
                    $" restore={restore} grace={grace} owner={owner ?? "null"}";

                RestoreDiagnostics.Breadcrumb("skill-use-diag", uid, detail);
                OutwardGameSettings.LogMessage($"Patch_AIEUseSkill_PerformEffect_Diagnostic uid='{uid}' name='{SafeGet(() => character.Name) ?? "null"}' {detail}");
            }
            catch
            {
                // Diagnostic only - never throw.
            }
        }

        private static bool SafeGetDisableAIRoot(CharacterAI ai)
        {
            try
            {
                if (ai == null) return false;
                if (_disableAIRootField == null)
                    _disableAIRootField = typeof(CharacterAI).GetField("m_disableAIRoot", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_disableAIRootField != null)
                    return (bool)_disableAIRootField.GetValue(ai);
            }
            catch { }
            return false;
        }

        private static string DescribeWeapon(Weapon w)
        {
            if (w == null) return "null";
            try { return $"{w.ItemID}:{w.Type}:atkRel={w.AttackOnRelease}"; }
            catch { return w.ItemID.ToString(); }
        }

        private static string SafeGet(Func<string> f) { try { return f(); } catch { return "err"; } }
        private static bool SafeGetBool(Func<bool> f) { try { return f(); } catch { return false; } }
    }
}
#endif
