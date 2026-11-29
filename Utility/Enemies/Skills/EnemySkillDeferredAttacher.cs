using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.AI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Skills
{
    /// <summary>
    /// Simple, strict skill attachment: wait for full character initialization/readiness, then learn+attach+finalize.
    /// OCD-aligned principle: defer based on character full initialization, not complex polling/retry state machines.
    /// Runs on EnemyWaveManager (stable always-active runner).
    /// </summary>
    public static class EnemySkillDeferredAttacher
    {
        private static readonly HashSet<string> RunningClaims = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();

        public static void Schedule(Character character, IEnumerable<int> skillIds, string context, bool isRestoreSpawn)
        {
            try
            {
                if (character == null || skillIds == null)
                    return;
                if (character.GetComponent<EnemySkillSetupMarker>() != null)
                    return;

                string uid = character.UID;
                if (string.IsNullOrEmpty(uid))
                    return;

                lock (Sync)
                {
                    if (!RunningClaims.Add(uid))
                        return;
                }

                List<int> ids = skillIds.Where(id => id > 0).Distinct().ToList();
                if (ids.Count == 0)
                {
                    ReleaseClaim(uid);
                    return;
                }

                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null)
                {
                    ReleaseClaim(uid);
                    RestoreDiagnostics.Breadcrumb("skill-deferred-schedule-failed", uid, $"reason=no-runner context={context}");
                    return;
                }

                RestoreDiagnostics.Breadcrumb("skill-deferred-schedule", uid, $"count={ids.Count} restore={isRestoreSpawn} context={context}");
                runner.StartCoroutine(RunWhenFullyReady(character, ids, string.IsNullOrEmpty(context) ? "deferred-skill-setup" : context, isRestoreSpawn, uid));
            }
            catch (Exception ex)
            {
                ReleaseClaim(character?.UID);
                OutwardGameSettings.LogMessage($"EnemySkillDeferredAttacher@Schedule failed uid='{character?.UID}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static IEnumerator RunWhenFullyReady(Character character, List<int> skillIds, string context, bool isRestoreSpawn, string uid)
        {
            try
            {
                RestoreDiagnostics.Breadcrumb("skill-deferred-start", uid, $"context={context} restore={isRestoreSpawn} count={skillIds?.Count ?? 0}");

                if (character == null || skillIds == null || skillIds.Count == 0)
                    yield break;
                if (character.GetComponent<EnemySkillSetupMarker>() != null)
                    yield break;

                bool restoreSkillsEnabled = true;
                try { restoreSkillsEnabled = EnemiesConfigs.RestoreSkillsEnabled?.Value ?? true; } catch { restoreSkillsEnabled = true; }
                if (isRestoreSpawn && !restoreSkillsEnabled)
                {
                    RestoreDiagnostics.Breadcrumb("skill-deferred-skip-disabled", uid, $"context={context}");
                    if (character != null && character.GetComponent<EnemySkillSetupMarker>() == null)
                        character.gameObject.AddComponent<EnemySkillSetupMarker>();
                    yield break;
                }

                // One clear delay/gate: wait until character is fully initialized/set up.
                // For restores this includes restore state applied and activation owner released.
                const int maxWaitFrames = 600; // 60s safety cap
                bool ready = false;
                for (int i = 0; i < maxWaitFrames; i++)
                {
                    if (character == null || character.IsDead)
                        yield break;
                    if (character.GetComponent<EnemySkillSetupMarker>() != null)
                        yield break;

                    if (!isRestoreSpawn && (EnemyWaveManager.Instance?.SpawnPersistence?.IsRestoreInProgress(uid) ?? false))
                    {
                        RestoreDiagnostics.Breadcrumb("skill-deferred-skip-restore", uid, $"context={context}");
                        yield break;
                    }

                    bool sceneReady = NetworkLevelLoader.Instance == null || NetworkLevelLoader.Instance.IsOverallLoadingDone;
                    if (sceneReady && EnemySpawnRestoreReadiness.IsCharacterFullyReadyForSkillWork(character, isRestoreSpawn))
                    {
                        ready = true;
                        break;
                    }

                    yield return new WaitForSecondsRealtime(0.1f);
                }

                if (!ready || character == null || character.IsDead)
                {
                    RestoreDiagnostics.Breadcrumb("skill-deferred-not-ready", uid, $"context={context}");
                    yield break;
                }

                // Final short settle: one frame to let initialization settle before attach.
                yield return null;
                if (character == null || character.IsDead || character.GetComponent<EnemySkillSetupMarker>() != null)
                    yield break;

                // Quick sync-fixable equipment repair only; no 30s block/retry loops.
                CombatSkillSafetyDecision safety = EnemyCombatSkillSafety.Evaluate(character, context);
                if (safety.IsSyncFixable)
                {
                    EnemyCombatSkillSafety.TryRepairSyncable(character, $"deferred-pre-attach:{context}");
                    yield return null;
                }

                if (character == null || character.IsDead || character.GetComponent<EnemySkillSetupMarker>() != null)
                    yield break;

                EnemyAIStabilizationService.StampConditions(character, $"{context}:pre-attach", EnemyAIStabilizationService.DefaultStampDelaySeconds);

                // Single-owner restore activation invariant: if restore owner is active, defer finalize/enable.
                bool restoreInProgress = EnemyWaveManager.Instance?.SpawnPersistence?.IsRestoreInProgress(uid) ?? false;
                bool activationOwnedByOther = EnemySpawnRestoreReadiness.ShouldDeferRestoreActivation(uid, requesterOwner: "skill-deferred-attacher");
                bool holdRestoreActivation = restoreInProgress || activationOwnedByOther;

                int[] batchResult = new int[2];
                RestoreDiagnostics.Breadcrumb("skill-deferred-batch-before", uid, $"count={skillIds.Count} context={context} restore={isRestoreSpawn} hold={holdRestoreActivation}");

                IEnumerator batchRoutine = null;
                try
                {
                    batchRoutine = EnemySkillsManager.Instance.RestoreSkillsBatchCoroutine(
                        character,
                        skillIds,
                        context,
                        deferFinalize: holdRestoreActivation,
                        batchResult,
                        EnemySpawnThrottle.GetManagedAliveEnemiesInActiveScene(),
                        reenableAIRootOnEnd: !holdRestoreActivation);
                }
                catch (Exception ex)
                {
                    OutwardGameSettings.LogMessage($"EnemySkillDeferredAttacher@RunWhenFullyReady batch init failed uid='{uid}' context='{context}': {ex.Message}");
#if DEBUG
                    OutwardGameSettings.LogMessage(ex.ToString());
#endif
                    yield break;
                }

                bool batchFailed = false;
                while (batchRoutine != null)
                {
                    bool moved;
                    object current;
                    try
                    {
                        moved = batchRoutine.MoveNext();
                        current = moved ? batchRoutine.Current : null;
                    }
                    catch (Exception ex)
                    {
                        OutwardGameSettings.LogMessage($"EnemySkillDeferredAttacher@RunWhenFullyReady batch step failed uid='{uid}' context='{context}': {ex.Message}");
#if DEBUG
                        OutwardGameSettings.LogMessage(ex.ToString());
#endif
                        batchFailed = true;
                        break;
                    }

                    if (!moved)
                        break;
                    yield return current;
                }

                int appliedTotal = batchResult.Length > 0 ? batchResult[0] : 0;
                bool needsFinalize = batchResult.Length > 1 && batchResult[1] != 0;
                RestoreDiagnostics.Breadcrumb("skill-deferred-batch-after", uid, $"applied={appliedTotal} context={context} failed={batchFailed} needsFinalize={needsFinalize} held={holdRestoreActivation}");

                if (character != null && !character.IsDead && character.GetComponent<EnemySkillSetupMarker>() == null)
                {
                    if (holdRestoreActivation || needsFinalize)
                    {
                        RestoreDiagnostics.Breadcrumb(holdRestoreActivation ? "skill-deferred-hold-complete" : "skill-deferred-finalize-incomplete-retry", uid,
                            $"context={context} applied={appliedTotal} held={holdRestoreActivation} needsFinalize={needsFinalize}");
                        if (!holdRestoreActivation && needsFinalize)
                            ScheduleRetry(character, skillIds, context, isRestoreSpawn);
                    }
                    else
                    {
                        EnemyAIStabilizationService.StampConditions(character, $"{context}:post-attach-complete", EnemyAIStabilizationService.DefaultStampDelaySeconds);
                        character.gameObject.AddComponent<EnemySkillSetupMarker>();
                    }
                }

#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillDeferredAttacher@RunWhenFullyReady done uid='{uid}' applied={appliedTotal} context='{context}'");
#endif
            }
            finally
            {
                ReleaseClaim(uid);
            }
        }

        private static void ScheduleRetry(Character character, List<int> skillIds, string context, bool isRestoreSpawn)
        {
            try
            {
                MonoBehaviour runner = EnemyWaveManager.Instance;
                if (runner == null || character == null || skillIds == null || skillIds.Count == 0)
                    return;
                if (character.GetComponent<EnemySkillSetupMarker>() != null)
                    return;

                RestoreDiagnostics.Breadcrumb("skill-deferred-retry-schedule", character.UID, $"context={context} delay=1.0s");
                runner.StartCoroutine(RetryAfterDelay(character, skillIds, context, isRestoreSpawn));
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySkillDeferredAttacher@ScheduleRetry failed: {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static IEnumerator RetryAfterDelay(Character character, List<int> skillIds, string context, bool isRestoreSpawn)
        {
            yield return new WaitForSecondsRealtime(1.0f);
            if (character == null || character.IsDead || character.GetComponent<EnemySkillSetupMarker>() != null)
                yield break;
            Schedule(character, skillIds, context + ":retry", isRestoreSpawn);
        }

        private static void ReleaseClaim(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return;
            lock (Sync)
            {
                RunningClaims.Remove(uid);
            }
        }
    }
}
