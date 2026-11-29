using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    /// <summary>
    /// One-shot animation stabilization for restored/spawned enemies.
    /// Implements IKProblems-recommended SpawnAnim reset sequence without attaching persistent components.
    /// </summary>
    public static class EnemySpawnAnimationFixService
    {
        private static readonly FieldInfo SpawnAnimDoneField = AccessTools.Field(typeof(Character), "m_spawnAnimDone");
        private static readonly FieldInfo SpawnAnimPlayedField = AccessTools.Field(typeof(Character), "m_spawnAnimPlayed");
        private static readonly MethodInfo SpawnAnimTriggerMethod = AccessTools.Method(typeof(Character), "SpawnAnimTrigger", Type.EmptyTypes);

        public static void Apply(Character character, string uid, string sceneName)
        {
            try
            {
                if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                    return;

                if (!character.Initialized || character.Animator == null)
                    return;

#if DEBUG
                bool hasModelFixer = HasComponentByTypeName(character, "CharacterModelFixer");
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@Apply begin uid='{uid}' scene='{sceneName}' hasModelFixer={hasModelFixer} animatorInitialized={character.Animator.isInitialized} enabled={character.Animator.enabled}");
#endif
                RestoreDiagnostics.Breadcrumb("animfix-begin", uid, $"scene={sceneName}");

                SafeStep(uid, sceneName, "animfix-spawnanim-reset", () => ResetSpawnAnimationState(character, uid));
                SafeStep(uid, sceneName, "animfix-reset-animator", () => TryRefreshAnimator(character, uid));
                SafeStep(uid, sceneName, "animfix-fixbug", () =>
                {
                    if (character != null && !character.IsDead && character.gameObject.activeInHierarchy)
                        character.FixAnimationBugCheat();
                });
                SafeStep(uid, sceneName, "animfix-forcecancel", () =>
                {
                    if (character != null && !character.IsDead && character.gameObject.activeInHierarchy)
                        character.ForceCancel(true, true);
                });
                SafeStep(uid, sceneName, "animfix-weapon-refresh", () => RefreshEquipmentVisualState(character));

                RestoreDiagnostics.Breadcrumb("animfix-end", uid, $"scene={sceneName}");
#if DEBUG
                bool hasModelFixerAfter = HasComponentByTypeName(character, "CharacterModelFixer");
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@Apply end uid='{uid}' scene='{sceneName}' hasModelFixerAfter={hasModelFixerAfter}");
#endif
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@Apply failed uid='{uid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void ResetSpawnAnimationState(Character character, string uid)
        {
            try
            {
                if (character == null)
                    return;

                // IKProblems/OCD pattern: cancel delayed spawn anim invoke and mark spawn anim done.
                try { character.CancelInvoke("SpawnAnimTrigger"); }
                catch { /* ignore */ }

                if (SpawnAnimTriggerMethod != null)
                {
                    try { character.CancelInvoke(SpawnAnimTriggerMethod.Name); }
                    catch { /* ignore */ }
                }

                Animator animator = character.Animator;
                if (animator != null && animator.isInitialized)
                {
                    try { animator.ResetTrigger("ForceLocomotion"); } catch { /* ignore */ }
                    try { animator.ResetTrigger("SpawnAnim"); } catch { /* ignore */ }
                    try { animator.SetBool("SpawnAnimDone", true); } catch { /* ignore */ }
                }

                TrySetField(SpawnAnimDoneField, character, true);
                TrySetField(SpawnAnimPlayedField, character, true);

                // One-shot root motion suppression can help during restore settle; persistent guard is intentionally not attached.
                if (animator != null)
                {
                    try { animator.applyRootMotion = false; } catch { /* ignore */ }
                }

                RestoreDiagnostics.Breadcrumb("animfix-spawnanim-reset-done", uid, null);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@ResetSpawnAnimationState failed uid='{uid}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void TrySetField(FieldInfo field, object target, object value)
        {
            try
            {
                field?.SetValue(target, value);
            }
            catch
            {
                // ignore reflection failures
            }
        }

        private static void SafeStep(string uid, string sceneName, string step, Action action)
        {
            RestoreDiagnostics.Breadcrumb($"{step}-before", uid, $"scene={sceneName}");
            try
            {
                action?.Invoke();
                RestoreDiagnostics.Breadcrumb($"{step}-after", uid, $"scene={sceneName}");
            }
            catch (Exception ex)
            {
                RestoreDiagnostics.Breadcrumb($"{step}-error", uid, $"scene={sceneName} err={ex.GetType().Name}");
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@{step} failed uid='{uid}' scene='{sceneName}': {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }

        private static void TryRefreshAnimator(Character character, string uid)
        {
            try
            {
                Animator animator = character?.Animator;
                if (animator == null)
                    return;

                if (!animator.enabled)
                    animator.enabled = true;

                if (!animator.isInitialized)
                    return;

                animator.SetFloat("moveSide", 0f);
                animator.SetFloat("moveForward", 0f);

                int locomotionHash = Animator.StringToHash("Locomotion");
                if (animator.HasState(0, locomotionHash))
                {
                    animator.CrossFade(locomotionHash, 0.1f, 0, 0f);
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemySpawnAnimationFixService@TryRefreshAnimator failed uid='{uid}': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

        private static void RefreshEquipmentVisualState(Character character)
        {
            try
            {
                if (character?.Animator == null || !character.Animator.isInitialized)
                    return;

                character.WeaponChanged();
                character.LeftHandChanged();
            }
            catch
            {
                // ignore
            }
        }

        private static bool HasComponentByTypeName(Character character, string typeName)
        {
            try
            {
                if (character == null || string.IsNullOrEmpty(typeName))
                    return false;

                Component[] components = character.GetComponents<Component>();
                if (components == null)
                    return false;

                for (int i = 0; i < components.Length; i++)
                {
                    Component component = components[i];
                    if (component != null && string.Equals(component.GetType().Name, typeName, StringComparison.Ordinal))
                        return true;
                }
            }
            catch
            {
                // ignore
            }

            return false;
        }
    }
}
