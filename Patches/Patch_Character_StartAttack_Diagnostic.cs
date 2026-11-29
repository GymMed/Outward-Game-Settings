using HarmonyLib;
using OutwardGameSettings.Managers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Patches
{
    /// <summary>
    /// DEBUG-only diagnostic for StartAttack NREs. Logs rich context but does NOT swallow exceptions,
    /// because swallowing mid-attack can corrupt character state and lead to native crashes.
    /// </summary>
    [HarmonyPatch(typeof(Character), "StartAttack")]
    internal static class Patch_Character_StartAttack_Diagnostic
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, float> LastLogRealtime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        static Exception Finalizer(Character __instance, int _type, int _id, Exception __exception)
        {
            if (__exception == null)
                return null;

#if DEBUG
            try
            {
                if (__exception is NullReferenceException)
                {
                    string uid = SafeGet(() => __instance?.UID) ?? "null";
                    if (ShouldLog(uid, _type, _id))
                    {
                        string name = SafeGet(() => __instance?.Name) ?? "null";
                        bool dead = SafeGet(() => __instance != null && __instance.IsDead);
                        bool initialized = SafeGet(() => __instance != null && __instance.Initialized);
                        bool active = SafeGet(() => __instance != null && __instance.gameObject != null && __instance.gameObject.activeInHierarchy);
                        bool restore = SafeGet(() => EnemyWaveManager.Instance?.SpawnPersistence?.IsRestoreInProgress(uid) ?? false);
                        bool inGrace = SafeGet(() => EnemySpawnRestoreReadiness.IsInRestoreGrace(uid));

                        CharacterAI ai = SafeGet(() => __instance?.GetComponentInChildren<CharacterAI>());
                        string aiEnabled = ai != null ? ai.enabled.ToString() : "null";
                        string aiRootActive = SafeGet(() => ai?.AIStatesRoot != null ? ai.AIStatesRoot.gameObject.activeInHierarchy.ToString() : "null") ?? "null";

                        Animator animator = SafeGet(() => __instance?.Animator);
                        string animNull = animator == null ? "true" : "false";
                        string animInit = animator != null ? SafeGet(() => animator.isInitialized.ToString()) ?? "err" : "n/a";
                        string animEnabled = animator != null ? SafeGet(() => animator.enabled.ToString()) ?? "err" : "n/a";

                        string hasStats = SafeGet(() => (__instance?.Stats != null).ToString()) ?? "err";
                        string hasVisuals = SafeGet(() => (__instance?.Visuals != null).ToString()) ?? "err";
                        string hasWeapon = SafeGet(() => (__instance?.CurrentWeapon != null).ToString()) ?? "err";
                        string hasPhotonView = SafeGet(() => (__instance?.photonView != null).ToString()) ?? "err";

                        EquipmentSlot rightHandSlot = SafeGet(() => __instance?.Inventory?.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.RightHand));
                        Item rightItem = SafeGet(() => rightHandSlot?.EquippedItem);
                        string rightId = SafeGet(() => rightItem != null ? rightItem.ItemID.ToString() : "0") ?? "err";
                        string rightUid = SafeGet(() => rightItem?.UID) ?? "null";
                        string rightIsWeapon = SafeGet(() => (rightItem is Weapon).ToString()) ?? "err";
                        string rightUnityNull = SafeGet(() => ((UnityEngine.Object)rightItem == null).ToString()) ?? "err";
                        string curWeaponId = SafeGet(() => __instance?.CurrentWeapon != null ? __instance.CurrentWeapon.ItemID.ToString() : "0") ?? "err";
                        string curWeaponUid = SafeGet(() => __instance?.CurrentWeapon?.UID) ?? "null";
                        string sheathed = SafeGet(() => __instance?.Sheathed.ToString()) ?? "err";
                        string sheathing = SafeGet(() => __instance?.Sheathing.ToString()) ?? "err";

                        string detail = $"type={_type} id={_id} dead={dead} init={initialized} active={active} restore={restore} grace={inGrace} aiEnabled={aiEnabled} aiRootActive={aiRootActive} animNull={animNull} animInit={animInit} animEnabled={animEnabled} stats={hasStats} visuals={hasVisuals} weapon={hasWeapon} photonView={hasPhotonView} rightId={rightId} rightUid={rightUid} rightIsWeapon={rightIsWeapon} rightUnityNull={rightUnityNull} curWeaponId={curWeaponId} curWeaponUid={curWeaponUid} sheathed={sheathed} sheathing={sheathing}";
                        RestoreDiagnostics.Breadcrumb("startattack-nre", uid, detail);
                        OutwardGameSettings.LogMessage($"Patch_Character_StartAttack_Diagnostic NRE uid='{uid}' name='{name}' {detail}: {__exception.Message}");
                        OutwardGameSettings.LogMessage(__exception.ToString());
                    }
                }
            }
            catch
            {
                // Never throw from diagnostic finalizer.
            }
#endif

            return __exception;
        }

        private static bool ShouldLog(string uid, int type, int id)
        {
            try
            {
                float now = Time.realtimeSinceStartup;
                string key = $"{uid}|{type}|{id}";
                lock (Sync)
                {
                    if (LastLogRealtime.TryGetValue(key, out float last) && now - last < 5f)
                        return false;
                    LastLogRealtime[key] = now;
                }
                return true;
            }
            catch
            {
                return true;
            }
        }

        private static T SafeGet<T>(Func<T> getter)
        {
            try { return getter(); }
            catch { return default; }
        }
    }
}
