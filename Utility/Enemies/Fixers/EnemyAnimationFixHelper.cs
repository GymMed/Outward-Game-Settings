using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;
using OutwardGameSettings.Utility.Logging;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Schedules and applies the lightweight OGS-only animation fallback.
    /// Sideloader Expansion Pack (SEP) owns these fixes when installed, so this helper yields to it completely.
    /// </summary>
    public static class EnemyAnimationFixHelper
    {
        private static readonly PropertyInfo SpawnAnimDoneProperty =
            AccessTools.Property(typeof(Character), "SpawnAnimDone");

        private static readonly FieldInfo SpawnAnimDoneField =
            AccessTools.Field(typeof(Character), "m_spawnAnimDone");

        private static readonly FieldInfo AnimMoveField =
            AccessTools.Field(typeof(Character), "m_animMove");

        /// <summary>
        /// Schedules a one-shot fix on the character's lifecycle. Immediate application is
        /// intentionally avoided: AI roots and equipment visuals are still being stabilized.
        /// </summary>
        public static void Schedule(Character character, string context = null)
        {
            if (!EnemyModCompatibility.ShouldApplyOgsAnimationFix(character))
                return;

            if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                return;

            if (character.GetComponent<EnemyAnimationFixMarker>() != null)
                return;

            character.gameObject.AddComponent<EnemyAnimationFixMarker>();

            EnemyAnimationFixAttacher attacher = character.gameObject.AddComponent<EnemyAnimationFixAttacher>();
            attacher.Initialize(character, context);
        }

        /// <summary>
        /// Applies the fallback once. Called only by <see cref="EnemyAnimationFixAttacher"/> after readiness.
        /// </summary>
        internal static void ApplyCore(Character character, string context)
        {
            try
            {
                if (character == null || character.IsDead || !character.gameObject.activeInHierarchy)
                    return;

                ResetSpawnAnimationState(character);
                ResetLocomotionState(character);

                if (character != null && !character.IsDead && character.gameObject.activeInHierarchy)
                    character.FixAnimationBugCheat();

                if (character != null && !character.IsDead && character.gameObject.activeInHierarchy)
                    character.ForceCancel(true, true);

                RefreshEquipmentVisualState(character);
                EnemyEquipmentVisualRefresher.Refresh(character);
                SetSpawnAnimDone(character, true);
            }
            catch (Exception ex)
            {
#if DEBUG
                OutwardGameSettings.LogMessage($"EnemyAnimationFixHelper@ApplyCore failed uid='{character?.UID}' context='{context}': {ex.Message}\n{ex}");
#else
                OutwardGameSettings.LogMessage($"EnemyAnimationFixHelper@ApplyCore failed uid='{character?.UID}' context='{context}': {ex.Message}");
#endif
            }
        }

        private static void ResetSpawnAnimationState(Character character)
        {
            try
            {
                character.CancelInvoke("SpawnAnimTrigger");
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }

            SetSpawnAnimDone(character, true);
            TrySetAnimMove(character);

            Animator animator = character.Animator;
            if (animator == null || !animator.isInitialized)
                return;

            try
            {
                animator.applyRootMotion = false;
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }

            if (HasParameter(animator, "ForceLocomotion"))
                SafeResetTrigger(animator, "ForceLocomotion");
            if (HasParameter(animator, "SpawnAnim"))
                SafeResetTrigger(animator, "SpawnAnim");
            if (HasParameter(animator, "SpawnAnimDone"))
                SafeSetBool(animator, "SpawnAnimDone", true);
        }

        private static void ResetLocomotionState(Character character)
        {
            Animator animator = character.Animator;
            if (animator == null)
                return;

            try
            {
                if (!animator.enabled)
                    animator.enabled = true;
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }

            if (!animator.isInitialized)
                return;

            if (HasParameter(animator, "moveSide"))
                SafeSetFloat(animator, "moveSide", 0f);
            if (HasParameter(animator, "moveForward"))
                SafeSetFloat(animator, "moveForward", 0f);

            try
            {
                int locomotionHash = Animator.StringToHash("Locomotion");
                if (animator.HasState(0, locomotionHash))
                    animator.CrossFade(locomotionHash, 0.1f, 0, 0f);
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }

        private static void RefreshEquipmentVisualState(Character character)
        {
            try
            {
                if (character.Animator == null || !character.Animator.isInitialized)
                    return;

                character.WeaponChanged();
                character.LeftHandChanged();
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }

        private static void SetSpawnAnimDone(Character character, bool value)
        {
            try
            {
                SpawnAnimDoneProperty?.GetSetMethod(true)?.Invoke(character, new object[] { value });
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }

            TrySetField(SpawnAnimDoneField, character, value);
        }

        private static void TrySetAnimMove(Character character)
        {
            TrySetField(AnimMoveField, character, Vector2.zero);
        }

        private static void TrySetField(FieldInfo field, object target, object value)
        {
            try
            {
                field?.SetValue(target, value);
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }

        private static bool HasParameter(Animator animator, string name)
        {
            if (animator == null || string.IsNullOrEmpty(name))
                return false;

            try
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i] != null && parameters[i].name == name)
                        return true;
                }
            }
            catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }

            return false;
        }

        private static void SafeResetTrigger(Animator animator, string name)
        {
            try { animator.ResetTrigger(name); } catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }

        private static void SafeSetBool(Animator animator, string name, bool value)
        {
            try { animator.SetBool(name, value); } catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }

        private static void SafeSetFloat(Animator animator, string name, float value)
        {
            try { animator.SetFloat(name, value); } catch (Exception ex) { LogService.LogException(ex, "animation fix step"); }
        }
    }
}
