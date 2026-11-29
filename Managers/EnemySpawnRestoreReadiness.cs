using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Enemies.AI;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    /// <summary>
    /// Single readiness/grace authority for restored enemy combat AI.
    /// Do not block AI skill use globally here; restore flow should gate attachment/finalize/enablement instead.
    /// </summary>
    internal static class EnemySpawnRestoreReadiness
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, float> RestoreGraceUntilRealtime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> RestoreActivationOwnerByUid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Claims per-character restore activation ownership. Only the owner may finalize/reenable combat AI
        /// while restore activation is in progress for this UID.
        /// </summary>
        public static bool TryClaimRestoreActivationOwner(string uid, string owner)
        {
            if (string.IsNullOrEmpty(uid))
                return false;
            if (string.IsNullOrEmpty(owner))
                owner = "unknown";

            lock (Sync)
            {
                if (RestoreActivationOwnerByUid.TryGetValue(uid, out string current))
                    return string.Equals(current, owner, StringComparison.OrdinalIgnoreCase);

                RestoreActivationOwnerByUid[uid] = owner;
                RestoreDiagnostics.Breadcrumb("restore-activation-owner-claim", uid, $"owner={owner}");
                return true;
            }
        }

        public static void ReleaseRestoreActivationOwner(string uid, string owner)
        {
            if (string.IsNullOrEmpty(uid))
                return;

            lock (Sync)
            {
                if (!RestoreActivationOwnerByUid.TryGetValue(uid, out string current))
                    return;
                if (!string.IsNullOrEmpty(owner) && !string.Equals(current, owner, StringComparison.OrdinalIgnoreCase))
                    return;

                RestoreActivationOwnerByUid.Remove(uid);
                RestoreDiagnostics.Breadcrumb("restore-activation-owner-release", uid, $"owner={current}");
            }
        }

        public static bool HasRestoreActivationOwner(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return false;

            lock (Sync)
            {
                return RestoreActivationOwnerByUid.ContainsKey(uid);
            }
        }

        public static string GetRestoreActivationOwner(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return null;

            lock (Sync)
            {
                RestoreActivationOwnerByUid.TryGetValue(uid, out string owner);
                return owner;
            }
        }

        public static bool IsRestoreActivationOwnedBy(string uid, string owner)
        {
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(owner))
                return false;

            lock (Sync)
            {
                return RestoreActivationOwnerByUid.TryGetValue(uid, out string current)
                    && string.Equals(current, owner, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// True when another actor should not finalize/reenable combat AI for this UID.
        /// </summary>
        public static bool ShouldDeferRestoreActivation(string uid, string requesterOwner = null)
        {
            if (string.IsNullOrEmpty(uid))
                return false;

            // While restore coroutine is in progress, persistence post-settle is the sole activation owner.
            if (IsRestoreInProgress(uid))
            {
                if (string.IsNullOrEmpty(requesterOwner))
                    return true;

                lock (Sync)
                {
                    if (RestoreActivationOwnerByUid.TryGetValue(uid, out string current))
                        return !string.Equals(current, requesterOwner, StringComparison.OrdinalIgnoreCase);
                }

                // No owner claimed yet but restore is in progress - only persistence post-settle may claim/finalize.
                return !string.Equals(requesterOwner, "persistence-post-settle", StringComparison.OrdinalIgnoreCase);
            }

            lock (Sync)
            {
                if (RestoreActivationOwnerByUid.TryGetValue(uid, out string current))
                    return string.IsNullOrEmpty(requesterOwner) || !string.Equals(current, requesterOwner, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        public static void MarkRestoreCompleted(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return;

            float graceSeconds = GetGraceSeconds();
            if (graceSeconds <= 0f)
            {
                ClearRestoreGrace(uid);
                return;
            }

            float until = Time.realtimeSinceStartup + graceSeconds;
            lock (Sync)
            {
                RestoreGraceUntilRealtime[uid] = until;
            }

            RestoreDiagnostics.Breadcrumb("restore-ai-grace-start", uid, $"seconds={graceSeconds:F2}");
        }

        public static void ClearRestoreGrace(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return;

            lock (Sync)
            {
                RestoreGraceUntilRealtime.Remove(uid);
            }
        }

        public static void ClearAllRestoreGrace()
        {
            lock (Sync)
            {
                RestoreGraceUntilRealtime.Clear();
            }
        }

        public static bool IsInRestoreGrace(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return false;

            float now = Time.realtimeSinceStartup;
            lock (Sync)
            {
                if (!RestoreGraceUntilRealtime.TryGetValue(uid, out float until))
                    return false;

                if (until <= now)
                {
                    RestoreGraceUntilRealtime.Remove(uid);
                    return false;
                }

                return true;
            }
        }

        public static bool IsRestoreInProgress(string uid)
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

        public static bool IsCharacterReadyForSkillAttach(Character character)
        {
            return IsCharacterFullyReadyForSkillWork(character, isRestoreSpawn: false);
        }

        /// <summary>
        /// Single DRY readiness gate: character must be fully initialized before skill learn/attach/finalize.
        /// For restore spawns, require restore state application/post-settle owner window to be complete so we
        /// do not attach/enable on a partially restored character.
        /// </summary>
        public static bool IsCharacterFullyReadyForSkillWork(Character character, bool isRestoreSpawn)
        {
            try
            {
                if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                    return false;

                if (!character.Initialized || character.Inventory == null || character.Stats == null)
                    return false;

                if (character.Inventory.SkillKnowledge == null)
                    return false;

                if (character.Visuals == null)
                    return false;

                Animator animator = character.Animator;
                if (animator == null || !animator.isInitialized)
                    return false;

                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                if (ai == null || ai.AIStatesRoot == null)
                    return false;

                AISCombat combatState = ai.AIStatesRoot.GetComponentInChildren<AISCombat>(true);
                if (combatState == null)
                    return false;

                // Restore: do not attach/finalize until persistence post-settle has applied state and released ownership.
                // This enforces "character fully set up" before skill work.
                string uid = character.UID;
                if (isRestoreSpawn && !string.IsNullOrEmpty(uid))
                {
                    if (IsRestoreInProgress(uid))
                        return false;
                    if (HasRestoreActivationOwner(uid))
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsCharacterReadyForCombatAI(Character character, bool requireEquipmentVerified = false)
        {
            try
            {
                if (!IsCharacterFullyReadyForSkillWork(character, isRestoreSpawn: false))
                    return false;

                // Combat skill safety gate: prevents StartAttack/weapon-cast NREs from unsynced or incompatible
                // weapon/config (e.g. Pistol_OH-only with no CurrentWeapon causing type 2900 projectile NRE).
                try
                {
                    CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, "readiness");
                    if (!safety.IsSafe)
                        return false;
                }
                catch
                {
                    // ignore
                }

                _ = requireEquipmentVerified;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool ShouldDeferCombatAIAttach(Character character)
        {
            string uid = character?.UID;
            if (string.IsNullOrEmpty(uid))
                return false;

            if (IsRestoreInProgress(uid))
                return true;

            // If restore completed but grace is active, do not re-attach/finalize aggressively; restore flow owns it.
            if (IsInRestoreGrace(uid))
                return true;

            return !IsCharacterReadyForCombatAI(character);
        }

        private static float GetGraceSeconds()
        {
            try
            {
                float v = EnemiesConfigs.RestoreAIAfterRestoreGraceSeconds?.Value ?? 1f;
                if (v < 0f) v = 0f;
                if (v > 10f) v = 10f;
                return v;
            }
            catch
            {
                return 1f;
            }
        }
    }
}
