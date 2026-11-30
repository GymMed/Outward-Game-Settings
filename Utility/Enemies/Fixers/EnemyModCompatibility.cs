using BepInEx.Bootstrap;
using OutwardGameSettings.Utility.Logging;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Detects Sideloader Expansion Pack (SEP) without taking a compile-time dependency on it.
    /// OGS supports SEP by yielding overlapping character fixes to it, never by referencing its types.
    /// </summary>
    internal static class EnemyModCompatibility
    {
        public const string SepGuid = "gymmed.sideloader_expansion_pack";

        private const string SepSkillDeferredAttacherName = "SkillDeferredAttacher";
        private const string SepSkillSetupMarkerName = "SkillSetupMarker";

        private static readonly string[] SepCharacterComponentNames =
        {
            "SLCharacterMarker",
            "CharacterStructureFixer",
            "NavMeshGuardian",
            "RootMotionGuard",
            "EquipmentVisualGuard",
            SepSkillDeferredAttacherName,
            SepSkillSetupMarkerName
        };

        private static bool? _sepInstalled;

        public static bool IsSepInstalled
        {
            get
            {
                if (_sepInstalled.HasValue)
                    return _sepInstalled.Value;

                try
                {
                    _sepInstalled = Chainloader.PluginInfos.ContainsKey(SepGuid);
                }
                catch (System.Exception ex)
                {
                    LogService.LogException(ex, "IsSepInstalled probe failed");
                    _sepInstalled = false;
                }

                return _sepInstalled.Value;
            }
        }

        public static bool HasSepCharacterFixers(Character character)
        {
            if (character == null)
                return false;

            for (int i = 0; i < SepCharacterComponentNames.Length; i++)
            {
                try
                {
                    if (character.GetComponent(SepCharacterComponentNames[i]) != null)
                        return true;
                }
                catch (System.Exception ex)
                {
                    // Component-name lookup must never break the host mod; report, don't swallow.
                    LogService.LogException(ex, "HasSepCharacterFixers component lookup failed");
                }
            }

            return false;
        }

        /// <summary>
        /// SEP's transient skill attacher. OGS waits for it to disappear before wiring restored
        /// skills so it does not race SEP's deferred AI skill setup.
        /// </summary>
        public static bool HasPendingSepSkillSetup(Character character)
        {
            return HasComponentByName(character, SepSkillDeferredAttacherName);
        }

        public static bool HasSepSkillSetupMarker(Character character)
        {
            return HasComponentByName(character, SepSkillSetupMarkerName);
        }

        private static bool HasComponentByName(Character character, string componentName)
        {
            if (character == null || string.IsNullOrEmpty(componentName))
                return false;

            try
            {
                return character.GetComponent(componentName) != null;
            }
            catch (System.Exception ex)
            {
                // Component-name lookup must never break the host mod; report, don't swallow.
                LogService.LogException(ex, "HasComponentByName lookup failed");
                return false;
            }
        }

#if DEBUG
        public static string DescribeSepCharacterFixers(Character character)
        {
            if (character == null)
                return "none";

            var found = new System.Collections.Generic.List<string>();
            for (int i = 0; i < SepCharacterComponentNames.Length; i++)
            {
                try
                {
                    if (character.GetComponent(SepCharacterComponentNames[i]) != null)
                        found.Add(SepCharacterComponentNames[i]);
                }
                catch (System.Exception ex)
                {
                    // Component-name lookup must never break the host mod; report, don't swallow.
                    LogService.LogException(ex, "HasSepCharacterFixers component lookup failed");
                }
            }

            return found.Count == 0 ? "none" : string.Join(",", found);
        }
#endif

        public static bool ShouldApplyOgsAnimationFix(Character character)
        {
            // SEP owns structure, root-motion, equipment-visual and animation stabilization for
            // SL characters. If it is installed, OGS must not run a second, uncoordinated pass.
            return !IsSepInstalled && !HasSepCharacterFixers(character);
        }
    }
}
