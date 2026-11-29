using HarmonyLib;
using OutwardGameSettings.Managers;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.AI
{
    /// <summary>
    /// Stamps AICondition time-gate fields to prevent immediate first evaluation on spawn/restore/attach.
    /// Mirrors OCD's AIStampHelper behavior (m_timeOfLastUpdate / m_timeOfLastCheck).
    /// </summary>
    internal static class EnemyAIConditionStampUtility
    {
        private static readonly string[] TimeFieldNames = { "m_timeOfLastUpdate", "m_timeOfLastCheck" };
        private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly object Sync = new object();

        public static void StampAll(Character character, string context = null)
        {
            StampAll(character, context, 0f);
        }

        public static void StampAll(Character character, string context, float extraDelaySeconds)
        {
            try
            {
                if (character == null)
                    return;

                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                if (ai?.AIStatesRoot == null)
                    return;

                AICondition[] conditions = ai.AIStatesRoot.GetComponentsInChildren<AICondition>(true);
                if (conditions == null || conditions.Length == 0)
                    return;

                float now = Time.time + Mathf.Max(0f, extraDelaySeconds);
                int stamped = 0;
                for (int i = 0; i < conditions.Length; i++)
                {
                    if (Stamp(conditions[i], now))
                        stamped++;
                }

                if (stamped > 0)
                {
                    RestoreDiagnostics.Breadcrumb("ai-conditions-stamped", character.UID, $"count={stamped} delay={extraDelaySeconds:F2} context={context ?? ""}");
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIConditionStampUtility@StampAll failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
            }
        }

        public static bool Stamp(AICondition condition)
        {
            return Stamp(condition, Time.time);
        }

        public static bool Stamp(AICondition condition, float now)
        {
            try
            {
                if (condition == null)
                    return false;

                // Fast path for the condition type we create at runtime.
                if (condition is AICSkillAvailable skillAvailable)
                {
                    skillAvailable.m_timeOfLastUpdate = now;
                    return true;
                }

                FieldInfo[] fields = GetTimeFields(condition.GetType());
                if (fields == null || fields.Length == 0)
                    return false;

                bool stamped = false;
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo field = fields[i];
                    if (field == null)
                        continue;

                    field.SetValue(condition, now);
                    stamped = true;
                }

                return stamped;
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIConditionStampUtility@Stamp failed type='{condition?.GetType().Name}': {ex.Message}");
#endif
                return false;
            }
        }

        private static FieldInfo[] GetTimeFields(Type type)
        {
            if (type == null)
                return Array.Empty<FieldInfo>();

            lock (Sync)
            {
                if (FieldCache.TryGetValue(type, out FieldInfo[] cached))
                    return cached;
            }

            List<FieldInfo> found = null;
            for (int i = 0; i < TimeFieldNames.Length; i++)
            {
                FieldInfo field = AccessTools.Field(type, TimeFieldNames[i]);
                if (field == null || field.FieldType != typeof(float))
                    continue;

                if (found == null)
                    found = new List<FieldInfo>(2);
                found.Add(field);
            }

            FieldInfo[] result = found == null ? Array.Empty<FieldInfo>() : found.ToArray();
            lock (Sync)
            {
                FieldCache[type] = result;
            }

            return result;
        }
    }
}
