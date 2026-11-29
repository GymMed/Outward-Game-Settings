using OutwardGameSettings.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.AI
{
    /// <summary>
    /// Centralizes AI stabilization for spawned/restored enemies:
    /// condition stamping with safety buffer and controlled AI-root disable/enable windows.
    /// Works without OCD; compatible when OCD is present. No Harmony patches.
    /// </summary>
    internal static class EnemyAIStabilizationService
    {
        public const float DefaultStampDelaySeconds = 1.0f;
        public const float MinDisableWindowSeconds = 0.5f; // OCD SetActiveFix-proven window
        public const float PostEnableSettleSeconds = 0.05f;

        private static readonly Dictionary<string, string> s_airRootWindowOwnerByUid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object s_airRootWindowLock = new object();
        private static FieldInfo s_disableAIRootField;
        private static bool s_disableAIRootFieldResolved;

        private static FieldInfo GetDisableAIRootField()
        {
            if (s_disableAIRootFieldResolved)
                return s_disableAIRootField;

            s_disableAIRootFieldResolved = true;
            try
            {
                s_disableAIRootField = typeof(CharacterAI).GetField("m_disableAIRoot", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@GetDisableAIRootField failed: {ex.Message}");
#endif
                s_disableAIRootField = null;
            }
            return s_disableAIRootField;
        }

        private static bool GetDisableAIRoot(CharacterAI ai)
        {
            try
            {
                FieldInfo f = GetDisableAIRootField();
                if (f != null && ai != null)
                    return (bool)f.GetValue(ai);
            }
            catch { /* ignore */ }
            return false;
        }

        private static void SetDisableAIRoot(CharacterAI ai, bool value)
        {
            try
            {
                FieldInfo f = GetDisableAIRootField();
                if (f != null && ai != null)
                    f.SetValue(ai, value);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@SetDisableAIRoot failed value={value}: {ex.Message}");
#endif
            }
        }

        private static bool TryAcquireAIRootWindow(string uid, string owner)
        {
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(owner))
                return true;

            lock (s_airRootWindowLock)
            {
                if (s_airRootWindowOwnerByUid.TryGetValue(uid, out string current))
                    return string.Equals(current, owner, StringComparison.OrdinalIgnoreCase);

                s_airRootWindowOwnerByUid[uid] = owner;
                return true;
            }
        }

        private static string GetAIRootWindowOwner(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return null;

            lock (s_airRootWindowLock)
            {
                s_airRootWindowOwnerByUid.TryGetValue(uid, out string current);
                return current;
            }
        }

        private static void ReleaseAIRootWindow(string uid, string owner)
        {
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(owner))
                return;

            lock (s_airRootWindowLock)
            {
                if (s_airRootWindowOwnerByUid.TryGetValue(uid, out string current)
                    && string.Equals(current, owner, StringComparison.OrdinalIgnoreCase))
                {
                    s_airRootWindowOwnerByUid.Remove(uid);
                }
            }
        }

        internal static bool IsAIRootWindowHeld(string uid)
        {
            return !string.IsNullOrEmpty(GetAIRootWindowOwner(uid));
        }

        /// <summary>
        /// Lifecycle guard for AI mutation/finalize. Returns true when AIRoot is disabled, or when an owned
        /// AIRoot window exists for this UID and we successfully reassert the disabled state (defensive against
        /// external re-enables like SEP SetActiveFix during our window). Returns false when AIRoot is active and
        /// no owned window is held.
        /// </summary>
        internal static bool TryEnsureAIRootDisabledForMutation(Character character, CharacterAI characterAI, string context)
        {
            try
            {
                if (characterAI?.AIStatesRoot == null)
                    return false;

                if (!characterAI.AIStatesRoot.gameObject.activeInHierarchy)
                    return true;

                string uid = character?.UID;
                string owner = GetAIRootWindowOwner(uid);
                if (string.IsNullOrEmpty(owner))
                    return false;

                RestoreDiagnostics.Breadcrumb("ai-root-redisable-during-window", uid,
                    $"context={context} owner={owner}");

                // Sticky reassert while we own the window. Prefer canonical SetNPCActive over direct SetActive fight.
                SetDisableAIRoot(characterAI, true);
                if (characterAI.AIStatesRoot.gameObject.activeSelf)
                {
                    characterAI.SetNPCActive(false);
                }

                bool disabled = !characterAI.AIStatesRoot.gameObject.activeInHierarchy;
                RestoreDiagnostics.Breadcrumb(disabled ? "ai-root-redisable-ok" : "ai-root-redisable-failed", uid,
                    $"context={context} owner={owner} disableAIRoot={GetDisableAIRoot(characterAI)}");
                return disabled;
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("ai-root-redisable-error", character?.UID,
                    $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@TryEnsureAIRootDisabledForMutation failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                return false;
            }
        }

        internal struct AIRootWindow
        {
            public bool Valid;
            public bool RootWasActive;
            public bool PreviousDisableAIRoot;
            public int PreviousStateId;
            public int CombatStateId;
            public bool WasInCombat;
            public float DisabledRealtime;
        }

        public static void StampConditions(Character character, string context, float extraDelaySeconds = DefaultStampDelaySeconds)
        {
            EnemyAIConditionStampUtility.StampAll(character, context, extraDelaySeconds);
        }

        public static bool IsCastPipelineReady(Character character)
        {
            try
            {
                if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                    return false;

                if (!character.Initialized || character.Inventory == null || character.Stats == null || character.Visuals == null)
                    return false;

                if (character.Inventory.SkillKnowledge == null)
                    return false;

                Animator animator = character.Animator;
                if (animator == null || !animator.enabled || !animator.isInitialized)
                    return false;

                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                if (ai == null || ai.AIStatesRoot == null)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AIRootWindow BeginAIRootDisabledWindow(Character character, string context)
        {
            AIRootWindow window = default;
            try
            {
                if (character == null)
                    return window;

                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                if (ai == null || ai.AIStatesRoot == null)
                    return window;

                AISCombat combatState = ai.AIStatesRoot.GetComponentInChildren<AISCombat>(true);
                AIState currentState = null;
                try { currentState = ai.CurrentAiState; } catch { currentState = null; }

                window.Valid = true;
                window.RootWasActive = ai.AIStatesRoot.gameObject.activeInHierarchy;
                window.PreviousDisableAIRoot = GetDisableAIRoot(ai);
                window.PreviousStateId = currentState != null ? currentState.StateID : 0;
                window.CombatStateId = combatState != null ? combatState.StateID : -1;
                window.WasInCombat = currentState != null && combatState != null && currentState == combatState;
                window.DisabledRealtime = Time.realtimeSinceStartup;

                RestoreDiagnostics.Breadcrumb("ai-root-disable-before", character.UID,
                    $"context={context} prevState={window.PreviousStateId} wasCombat={window.WasInCombat} rootActive={window.RootWasActive} prevDisableAIRoot={window.PreviousDisableAIRoot}");

                // Sticky disable: prevent CharacterAI from re-enabling AIRoot mid-window.
                SetDisableAIRoot(ai, true);
                if (ai.AIStatesRoot.gameObject.activeSelf)
                {
                    // Canonical transition: switches to state 0 and deactivates AIStatesRoot.
                    ai.SetNPCActive(false);
                }
                else if (ai.AIStatesRoot.gameObject.activeInHierarchy)
                {
                    // Defensive: active in hierarchy but activeSelf false should be rare; ensure canonical off.
                    ai.SetNPCActive(false);
                }

                RestoreDiagnostics.Breadcrumb("ai-root-disable-after", character.UID,
                    $"context={context} disableAIRoot={GetDisableAIRoot(ai)} rootActive={ai.AIStatesRoot.gameObject.activeInHierarchy}");
            }
            catch (Exception ex)
            {
                window.Valid = false;
                RestoreDiagnostics.Breadcrumb("ai-root-disable-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@BeginAIRootDisabledWindow failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
            }

            return window;
        }

        public static void EndAIRootDisabledWindow(Character character, AIRootWindow window, string context, bool reenableAi = true)
        {
            EndAIRootDisabledWindow(character, window, context, reenableAi, DefaultStampDelaySeconds);
        }

        public static void EndAIRootDisabledWindow(Character character, AIRootWindow window, string context, bool reenableAi, float stampDelaySeconds)
        {
            try
            {
                if (character == null || !window.Valid)
                    return;

                CharacterAI ai = character.GetComponentInChildren<CharacterAI>();
                if (ai == null || ai.AIStatesRoot == null)
                    return;

                if (character.IsDead)
                {
                    RestoreDiagnostics.Breadcrumb("ai-root-enable-skip-dead", character.UID, $"context={context}");
                    return;
                }

                float effectiveStampDelay = stampDelaySeconds > 0f ? stampDelaySeconds : DefaultStampDelaySeconds;

                // Stamp before enabling/holding so no condition evaluates immediately on first update.
                StampConditions(character, context + "-pre-enable", effectiveStampDelay);

                if (!reenableAi)
                {
                    // Restore activation gate: keep AI root disabled until persistence/completion gate re-enables it.
                    SetDisableAIRoot(ai, true);
                    if (ai.AIStatesRoot.gameObject.activeSelf)
                        ai.SetNPCActive(false);
                    StampConditions(character, context + "-hold-disabled", 30f);
                    RestoreDiagnostics.Breadcrumb("ai-root-hold-disabled", character.UID,
                        $"context={context} prevState={window.PreviousStateId} wasCombat={window.WasInCombat} disableAIRoot={GetDisableAIRoot(ai)}");
                    return;
                }

                bool targetDisableAIRoot = !reenableAi;
                RestoreDiagnostics.Breadcrumb("ai-root-enable-before", character.UID,
                    $"context={context} prevState={window.PreviousStateId} wasCombat={window.WasInCombat} prevDisableAIRoot={window.PreviousDisableAIRoot} targetDisableAIRoot={targetDisableAIRoot}");

                // Re-enable path: clear sticky disable flag. Vanilla CharacterAI.Update forces AIRoot inactive when
                // m_disableAIRoot is true; restoring a stale captured true here leaves restored enemies frozen.
                // Quest/event systems that legitimately need m_disableAIRoot reassert it through vanilla logic.
                SetDisableAIRoot(ai, targetDisableAIRoot);
                if (!ai.AIStatesRoot.gameObject.activeSelf)
                    ai.SetNPCActive(true);

                // Intentionally do NOT force SwitchAiState. SetNPCActive(false) moved AI to state 0;
                // forcing combat re-entry immediately after enable can race cast/attack init.
                // Natural AI transition is safer. Conditions are stamped with buffer.
                StampConditions(character, context + "-post-enable", effectiveStampDelay);
                RestoreDiagnostics.Breadcrumb("ai-root-enable-after", character.UID,
                    $"context={context} prevDisableAIRoot={window.PreviousDisableAIRoot} appliedDisableAIRoot={targetDisableAIRoot} disableAIRoot={GetDisableAIRoot(ai)} rootActive={ai.AIStatesRoot.gameObject.activeInHierarchy}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb("ai-root-enable-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@EndAIRootDisabledWindow failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
            }
        }

        public static IEnumerator WaitForEquipmentReady(Character character, string context, float timeoutSeconds = 2.0f)
        {
            return WaitForEquipmentSettle(character, context, timeoutSeconds);
        }

        /// <summary>
        /// Waits for hand equipment/CurrentWeapon to settle before AI can use skills.
        /// Actively syncs CurrentWeapon from right-hand slot when eligible main-hand weapon is present.
        /// Bounded: does not block unarmed enemies indefinitely.
        /// </summary>
        private static IEnumerator WaitForEquipmentSettle(Character character, string context, float timeoutSeconds)
        {
            if (character == null || character.IsDead)
                yield break;

            float start = Time.realtimeSinceStartup;
            float timeout = timeoutSeconds < 0f ? 0f : timeoutSeconds;
            const float minUnarmedSettleSeconds = 0.35f;
            bool loggedSyncWait = false;
            bool sawWeaponInSlot = false;

            while (Time.realtimeSinceStartup - start < timeout)
            {
                if (character == null || character.IsDead)
                    yield break;

                bool needsWeaponSync = false;
                bool hasEligibleWeaponInRightHand = false;
                try
                {
                    EquipmentSlot rightHand = character.Inventory?.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand);
                    Weapon rightWeapon = rightHand?.EquippedItem as Weapon;
                    hasEligibleWeaponInRightHand = rightWeapon != null && EnemySpawnStateService.IsEligibleMainHandCurrentWeapon(rightWeapon);
                    if (hasEligibleWeaponInRightHand)
                        sawWeaponInSlot = true;

                    needsWeaponSync = hasEligibleWeaponInRightHand && EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character);
                }
                catch
                {
                    needsWeaponSync = false;
                }

                float elapsed = Time.realtimeSinceStartup - start;
                if (needsWeaponSync)
                {
                    if (!loggedSyncWait)
                    {
                        loggedSyncWait = true;
                        RestoreDiagnostics.Breadcrumb("ai-root-wait-weapon-sync", character.UID, $"context={context}");
                    }

                    // Active low-churn sync: do not just wait for engine to catch up.
                    try
                    {
                        EnemySpawnStateService.TrySyncMainHandCurrentWeaponFromSlot(character, $"settle:{context}");
                    }
                    catch { /* ignore */ }

                    if (!EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character))
                    {
                        RestoreDiagnostics.Breadcrumb("ai-root-weapon-synced", character.UID, $"context={context} elapsedMs={(Time.realtimeSinceStartup - start) * 1000f:F0}");
                        yield break;
                    }

                    yield return new WaitForSecondsRealtime(0.05f);
                    continue;
                }

                // If we've seen an eligible weapon, it is synced now - safe to proceed.
                if (sawWeaponInSlot)
                {
                    if (loggedSyncWait)
                        RestoreDiagnostics.Breadcrumb("ai-root-weapon-synced", character.UID, $"context={context} elapsedMs={elapsed * 1000f:F0}");
                    yield break;
                }

                // No eligible main-hand weapon seen yet. Wait a short settle period for SL/template equip to land,
                // but do not block unarmed enemies forever.
                if (elapsed >= minUnarmedSettleSeconds)
                    yield break;

                yield return new WaitForSecondsRealtime(0.05f);
            }

            // Final best-effort sync before giving up.
            try
            {
                if (character != null && !character.IsDead && EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character))
                    EnemySpawnStateService.TrySyncMainHandCurrentWeaponFromSlot(character, $"settle-final:{context}");
            }
            catch { /* ignore */ }

            if (loggedSyncWait || EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character))
                RestoreDiagnostics.Breadcrumb("ai-root-wait-weapon-sync-timeout", character?.UID, $"context={context} stillNeedsSync={EnemySpawnStateService.NeedsMainHandCurrentWeaponSync(character)}");
        }



        public static IEnumerator RunWithAIRootDisabled(Character character, string context, Func<IEnumerator> mutation)
        {
            return RunWithAIRootDisabled(character, context, mutation, MinDisableWindowSeconds, reenableOnEnd: true, owner: null);
        }

        public static IEnumerator RunWithAIRootDisabled(Character character, string context, Func<IEnumerator> mutation, float minDisableSeconds)
        {
            return RunWithAIRootDisabled(character, context, mutation, minDisableSeconds, reenableOnEnd: true, owner: null);
        }

        public static IEnumerator RunWithAIRootDisabled(Character character, string context, Func<IEnumerator> mutation, float minDisableSeconds, bool reenableOnEnd)
        {
            return RunWithAIRootDisabled(character, context, mutation, minDisableSeconds, reenableOnEnd, owner: null);
        }

        public static IEnumerator RunWithAIRootDisabled(Character character, string context, Func<IEnumerator> mutation, float minDisableSeconds, bool reenableOnEnd, string owner)
        {
            return RunWithAIRootDisabled(character, context, mutation, minDisableSeconds, reenableOnEnd, owner, DefaultStampDelaySeconds);
        }

        /// <summary>
        /// Runs mutation while AI root is disabled. Per-UID serialized: overlapping callers wait for owner release.
        /// stampDelaySeconds controls pre-enable/post-enable condition stamps; keep short for strict/quick attach lifecycle.
        /// </summary>
        public static IEnumerator RunWithAIRootDisabled(Character character, string context, Func<IEnumerator> mutation, float minDisableSeconds, bool reenableOnEnd, string owner, float stampDelaySeconds)
        {
            float minWindow = minDisableSeconds < 0f ? 0f : minDisableSeconds;
            float effectiveStampDelay = stampDelaySeconds > 0f ? stampDelaySeconds : DefaultStampDelaySeconds;
            string uid = character?.UID;
            string windowOwner = string.IsNullOrEmpty(owner)
                ? (context ?? "ai-root-window") + "#" + Guid.NewGuid().ToString("N").Substring(0, 8)
                : owner;

            bool lockAcquired = TryAcquireAIRootWindow(uid, windowOwner);
            float waitStart = Time.realtimeSinceStartup;
            const float waitTimeoutSeconds = 30f;
            while (!lockAcquired)
            {
                if (character == null || character.IsDead)
                    yield break;

                float waited = Time.realtimeSinceStartup - waitStart;
                if (waited >= waitTimeoutSeconds)
                {
                    RestoreDiagnostics.Breadcrumb("ai-root-window-timeout", uid,
                        $"context={context} owner={windowOwner} current={GetAIRootWindowOwner(uid)} waitedMs={waited * 1000f:F0}");
                    // Fail open: proceed, but this is a serious ownership bug.
                    lockAcquired = true;
                    break;
                }

                RestoreDiagnostics.Breadcrumb("ai-root-window-wait", uid,
                    $"context={context} owner={windowOwner} current={GetAIRootWindowOwner(uid)} waitedMs={waited * 1000f:F0}");
                yield return new WaitForSecondsRealtime(0.05f);
                lockAcquired = TryAcquireAIRootWindow(uid, windowOwner);
            }

            RestoreDiagnostics.Breadcrumb("ai-root-window-acquire", uid, $"context={context} owner={windowOwner} reenable={reenableOnEnd} stampDelay={effectiveStampDelay:F2}");

            AIRootWindow window = default;
            Exception failure = null;
            bool windowEnded = false;
            try
            {
                window = BeginAIRootDisabledWindow(character, context);
                yield return null; // allow disable/state switch to settle

                // Stamp after disable so existing conditions can't fire if root is re-enabled unexpectedly.
                StampConditions(character, context + ":disabled", effectiveStampDelay);

                if (mutation != null)
                {
                    IEnumerator routine = null;
                    try
                    {
                        routine = mutation();
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                        OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled mutation init failed uid='{character?.UID}' context='{context}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    }

                    while (routine != null)
                    {
                        bool moved;
                        object current;
                        try
                        {
                            moved = routine.MoveNext();
                            current = moved ? routine.Current : null;
                        }
                        catch (Exception ex)
                        {
                            failure = ex;
                            OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled mutation step failed uid='{character?.UID}' context='{context}': {ex.Message}");
#if DEBUG
                            OutwardGameSettings.LogMessage(ex.ToString());
#endif
                            break;
                        }

                        if (!moved)
                            break;

                        yield return current;
                    }
                }

                // Ensure weapon/hand equip has settled before AI can use skills.
                yield return WaitForEquipmentSettle(character, context, 2.0f);

                // Keep AI disabled for the proven minimum window (OCD SetActiveFix uses 0.5s).
                float elapsed = Time.realtimeSinceStartup - window.DisabledRealtime;
                float remaining = minWindow - elapsed;
                if (remaining > 0f)
                    yield return new WaitForSecondsRealtime(remaining);

                // Hard precondition: only block combat skill conditions for sync-fixable main-hand CurrentWeapon issues.
                // Pistol_OH/Chakram_OH offhand-only configs are valid with no CurrentWeapon and must not be blocked.
                bool combatSkillBlocked = false;
                string combatSkillBlockReason = string.Empty;
                bool combatSkillNeedsSyncYield = false;
                CombatSkillSafetyDecision safetyAfterSync = new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, "not-evaluated");
                try
                {
                    CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
                    if (safety.IsSyncFixable)
                    {
                        EnemyCombatSkillSafety.TryRepairSyncable(character, $"pre-enable:{context}");
                        combatSkillNeedsSyncYield = true;
                    }
                    else
                    {
                        safetyAfterSync = safety;
                    }
                }
                catch (Exception ex)
                {
                    RestoreDiagnostics.Breadcrumb("ai-root-enable-combat-safety-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled combat safety check failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                    safetyAfterSync = new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, $"inspect-error:{ex.GetType().Name}");
                }

                if (combatSkillNeedsSyncYield)
                {
                    yield return null;
                    try
                    {
                        safetyAfterSync = EnemyCombatSkillSafety.Evaluate(character, context);
                    }
                    catch (Exception ex)
                    {
                        RestoreDiagnostics.Breadcrumb("ai-root-enable-combat-safety-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled combat safety recheck failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                        safetyAfterSync = new CombatSkillSafetyDecision(CombatSkillSafetyState.Safe, $"recheck-error:{ex.GetType().Name}");
                    }
                }

                try
                {
                    if (!safetyAfterSync.IsSafe)
                    {
                        combatSkillBlocked = true;
                        combatSkillBlockReason = safetyAfterSync.Reason ?? string.Empty;
                        const float blockSeconds = 30f;
                        RestoreDiagnostics.Breadcrumb("ai-root-enable-blocked-combat-skill", character?.UID,
                            $"context={context} kind=sync reason={combatSkillBlockReason}");
#if DEBUG
                        OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled blocking combat skill re-enable uid='{character?.UID}' context='{context}' kind=sync reason='{combatSkillBlockReason}'");
#endif
                        StampConditions(character, context + ":combat-skill-blocked-sync", blockSeconds);
                    }
                }
                catch (Exception ex)
                {
                    RestoreDiagnostics.Breadcrumb("ai-root-enable-combat-safety-error", character?.UID, $"context={context} err={ex.GetType().Name}");
#if DEBUG
                    OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled combat safety block failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
                }

                // Final stamp while still disabled, then re-enable or hold for restore activation gate.
                float preEnableDelay = combatSkillBlocked ? 30f : effectiveStampDelay;
                StampConditions(character, context + ":pre-enable-final", preEnableDelay);
                yield return null;

                try
                {
                    EndAIRootDisabledWindow(character, window, context, reenableOnEnd, preEnableDelay);
                    windowEnded = true;
                }
                catch (Exception ex)
                {
                    failure = ex;
                    windowEnded = true; // attempted; avoid double-applying normal end
                    OutwardGameSettings.LogMessage($"EnemyAIStabilizationService@RunWithAIRootDisabled re-enable failed uid='{character?.UID}' context='{context}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                }

                if (combatSkillBlocked && reenableOnEnd)
                {
                    // Re-stamp because EndAIRootDisabledWindow stamps default delay on enable.
                    try { StampConditions(character, context + ":combat-skill-blocked-post-enable", 30f); } catch { /* ignore */ }
                    RestoreDiagnostics.Breadcrumb("ai-root-enable-blocked-combat-skill-post", character?.UID,
                        $"context={context} kind=sync reason={combatSkillBlockReason}");
                }
                else if (combatSkillBlocked)
                {
                    try { StampConditions(character, context + ":combat-skill-blocked-hold", 30f); } catch { /* ignore */ }
                    RestoreDiagnostics.Breadcrumb("ai-root-hold-combat-skill-blocked", character?.UID,
                        $"context={context} kind=sync reason={combatSkillBlockReason}");
                }

                if (reenableOnEnd)
                    yield return new WaitForSecondsRealtime(PostEnableSettleSeconds);
            }
            finally
            {
                if (!windowEnded && window.Valid)
                {
                    try
                    {
                        RestoreDiagnostics.Breadcrumb("ai-root-window-finally-end", uid,
                            $"context={context} owner={windowOwner} reenable={reenableOnEnd} reason=unexpected-exit");
                        EndAIRootDisabledWindow(character, window, context, reenableOnEnd, effectiveStampDelay);
                    }
                    catch (Exception ex)
                    {
                        RestoreDiagnostics.Breadcrumb("ai-root-window-finally-end-error", uid,
                            $"context={context} owner={windowOwner} reenable={reenableOnEnd} err={ex.GetType().Name}");
                    }
                }

                ReleaseAIRootWindow(uid, windowOwner);
                RestoreDiagnostics.Breadcrumb("ai-root-window-release", uid, $"context={context} owner={windowOwner} reenable={reenableOnEnd}");
            }

            if (failure != null)
                RestoreDiagnostics.Breadcrumb("ai-root-window-failure", character?.UID, $"context={context} err={failure.GetType().Name} reenable={reenableOnEnd}");
            else
                RestoreDiagnostics.Breadcrumb("ai-root-window-ok", character?.UID, $"context={context} disabledMs={(Time.realtimeSinceStartup - window.DisabledRealtime) * 1000f:F0} reenable={reenableOnEnd}");
        }
    }
}
