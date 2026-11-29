#if DEBUG
using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Diagnostics
{
    internal static class EnemySpawnStateEquivalenceDiagnostics
    {
        internal sealed class Snapshot
        {
            public string Label;
            public string Uid;
            public string AIType;
            public string Scene;
            public float ScaleX, ScaleY, ScaleZ;
            public int CurrentWeaponId;
            public string CurrentWeaponType;
            public int LeftHandWeaponId;
            public string LeftHandWeaponType;
            public int RightHandId;
            public string RightHandType;
            public bool Sheathed;
            public bool Attacking;
            public int AnimStateHash;
            public bool AnimInitialized;
            public int LearnedSkillCount;
            public int CombatConditionCount;
            public int CombatConditionEnabledCount;
            public int CombatConditionInitializedCount;
            public string Slots;
        }

        public static Snapshot Capture(Character character, string label, string aiType = null, EnemySpawnRecord record = null)
        {
            var s = new Snapshot
            {
                Label = label ?? "snapshot",
                Uid = character?.UID,
                AIType = !string.IsNullOrEmpty(aiType) ? aiType : record?.AIType,
                Scene = record?.SceneName ?? SceneManagerHelper.ActiveSceneName,
            };

            if (character == null)
                return s;

            try
            {
                Vector3 scale = character.transform.localScale;
                s.ScaleX = scale.x; s.ScaleY = scale.y; s.ScaleZ = scale.z;
            }
            catch { /* ignore */ }

            try
            {
                Weapon cw = character.CurrentWeapon;
                s.CurrentWeaponId = cw?.ItemID ?? 0;
                s.CurrentWeaponType = cw != null ? cw.Type.ToString() : "null";
            }
            catch { /* ignore */ }

            try
            {
                CharacterEquipment equip = character.Inventory?.Equipment;
                EquipmentSlot right = equip?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                EquipmentSlot left = equip?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.LeftHand);
                s.RightHandId = right?.EquippedItem?.ItemID ?? 0;
                s.RightHandType = (right?.EquippedItem as Weapon)?.Type.ToString() ?? (right?.EquippedItem != null ? right.EquippedItem.GetType().Name : "null");
                s.LeftHandWeaponId = left?.EquippedItem?.ItemID ?? 0;
                s.LeftHandWeaponType = (left?.EquippedItem as Weapon)?.Type.ToString() ?? (left?.EquippedItem != null ? left.EquippedItem.GetType().Name : "null");
                s.Slots = DescribeSlots(equip);
            }
            catch { /* ignore */ }

            try { s.Sheathed = character.Sheathed; } catch { /* ignore */ }
            try { s.Attacking = false; /* Character has no stable Attacking property in this API surface */ } catch { /* ignore */ }

            try
            {
                Animator anim = character.Animator;
                s.AnimInitialized = anim != null && anim.isInitialized;
                if (anim != null && anim.isInitialized)
                    s.AnimStateHash = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
            }
            catch { /* ignore */ }

            try
            {
                IList<Item> learned = character.Inventory?.SkillKnowledge?.GetLearnedItems();
                s.LearnedSkillCount = learned?.Count ?? 0;
            }
            catch { /* ignore */ }

            try
            {
                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                AISCombat combat = ai?.AIStatesRoot?.GetComponentInChildren<AISCombat>(true);
                if (combat != null)
                {
                    AICondition[] conditions = combat.GetComponentsInChildren<AICondition>(true);
                    s.CombatConditionCount = conditions?.Length ?? 0;
                    if (conditions != null)
                    {
                        for (int i = 0; i < conditions.Length; i++)
                        {
                            AICondition c = conditions[i];
                            if (c == null) continue;
                            if (c.enabled) s.CombatConditionEnabledCount++;
                            if (c.m_initialized) s.CombatConditionInitializedCount++;
                        }
                    }
                }
            }
            catch { /* ignore */ }

            return s;
        }

        public static void LogSnapshot(Character character, string label, string aiType = null, EnemySpawnRecord record = null)
        {
            try
            {
                Snapshot s = Capture(character, label, aiType, record);
                OutwardGameSettings.LogMessage($"[EQDIAG] {FormatSnapshot(s)}");
                RestoreDiagnostics.Breadcrumb("eqdiag-snapshot", s.Uid, label);
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"[EQDIAG] snapshot failed label='{label}' uid='{character?.UID}': {ex.Message}");
            }
        }

        public static void LogDiff(Snapshot before, Snapshot after, string context)
        {
            try
            {
                if (before == null || after == null)
                    return;

                StringBuilder diff = new StringBuilder();
                AppendDiff(diff, "aiType", before.AIType, after.AIType);
                AppendDiff(diff, "scale", FormatScale(before), FormatScale(after));
                AppendDiff(diff, "curWpn", $"{before.CurrentWeaponId}:{before.CurrentWeaponType}", $"{after.CurrentWeaponId}:{after.CurrentWeaponType}");
                AppendDiff(diff, "right", $"{before.RightHandId}:{before.RightHandType}", $"{after.RightHandId}:{after.RightHandType}");
                AppendDiff(diff, "left", $"{before.LeftHandWeaponId}:{before.LeftHandWeaponType}", $"{after.LeftHandWeaponId}:{after.LeftHandWeaponType}");
                AppendDiff(diff, "sheathed", before.Sheathed.ToString(), after.Sheathed.ToString());
                AppendDiff(diff, "attacking", before.Attacking.ToString(), after.Attacking.ToString());
                AppendDiff(diff, "animHash", before.AnimStateHash.ToString(), after.AnimStateHash.ToString());
                AppendDiff(diff, "skills", before.LearnedSkillCount.ToString(), after.LearnedSkillCount.ToString());
                AppendDiff(diff, "conds", $"{before.CombatConditionEnabledCount}/{before.CombatConditionInitializedCount}/{before.CombatConditionCount}", $"{after.CombatConditionEnabledCount}/{after.CombatConditionInitializedCount}/{after.CombatConditionCount}");
                AppendDiff(diff, "slots", before.Slots, after.Slots);

                string diffText = diff.Length > 0 ? diff.ToString() : "no-diff";
                OutwardGameSettings.LogMessage($"[EQDIAG-DIFF] uid='{after.Uid ?? before.Uid}' ctx='{context}' {diffText}");
                RestoreDiagnostics.Breadcrumb("eqdiag-diff", after.Uid ?? before.Uid, $"{context} changed={diff.Length > 0}");
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"[EQDIAG-DIFF] failed ctx='{context}': {ex.Message}");
            }
        }

        private static void AppendDiff(StringBuilder sb, string name, string before, string after)
        {
            if (string.Equals(before ?? "", after ?? "", StringComparison.Ordinal))
                return;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append(name).Append(':').Append(before ?? "null").Append("->").Append(after ?? "null");
        }

        private static string FormatSnapshot(Snapshot s)
        {
            return $"label='{s.Label}' uid='{s.Uid}' aiType='{s.AIType}' scene='{s.Scene}' scale={FormatScale(s)} cur={s.CurrentWeaponId}:{s.CurrentWeaponType} right={s.RightHandId}:{s.RightHandType} left={s.LeftHandWeaponId}:{s.LeftHandWeaponType} sheathed={s.Sheathed} attacking={s.Attacking} animInit={s.AnimInitialized} animHash={s.AnimStateHash} skills={s.LearnedSkillCount} conds=en{s.CombatConditionEnabledCount}/in{s.CombatConditionInitializedCount}/tot{s.CombatConditionCount} slots=[{s.Slots}]";
        }

        private static string FormatScale(Snapshot s) => $"{s.ScaleX:F3},{s.ScaleY:F3},{s.ScaleZ:F3}";

        private static string DescribeSlots(CharacterEquipment equip)
        {
            if (equip == null) return "";
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (EquipmentSlot.EquipmentSlotIDs slotId in Enum.GetValues(typeof(EquipmentSlot.EquipmentSlotIDs)))
                {
                    if (slotId == EquipmentSlot.EquipmentSlotIDs.Count) continue;
                    EquipmentSlot slot = equip.GetMatchingSlot(slotId);
                    if (slot == null || !slot.HasItemEquipped || slot.EquippedItemID <= 0) continue;
                    if (sb.Length > 0) sb.Append(',');
                    sb.Append((int)slotId).Append(':').Append(slot.EquippedItemID);
                }
                return sb.ToString();
            }
            catch { return "err"; }
        }
    }
}
#endif
