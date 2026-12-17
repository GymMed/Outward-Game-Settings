using BepInEx;
using BepInEx.Configuration;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Graphics.Fog;
using OutwardGameSettings.Utility.Helpers.Config;
using UnityEngine;

namespace OutwardGameSettings.BepInEx.Configs.FogQuality
{
    internal static class FogQualityConfigApplier
    {
        private static ConfigApplyDebouncer _applyDebouncer;

        public static void Register(BaseUnityPlugin plugin)
        {
            plugin.Config.SettingChanged += (_, args) =>
            {
                if (args?.ChangedSetting?.Definition?.Section == null)
                    return;
                if (!args.ChangedSetting.Definition.Section.StartsWith("Fog Quality", System.StringComparison.Ordinal))
                    return;

                FogQualityService.InvalidateContextCache();
                if (args.ChangedSetting.Definition.Key == "ApplyFogSettingsNow")
                {
                    if (FogQualityConfigs.ApplyFogSettingsNow != null && string.Equals(FogQualityConfigs.ApplyFogSettingsNow.Value, "Apply", System.StringComparison.OrdinalIgnoreCase))
                    {
                        ApplyNow();
                        FogQualityConfigs.ApplyFogSettingsNow.Value = "No";
                    }
                    return;
                }
#if DEBUG
                OutwardGameSettings.LogMessage($"[FogQuality][Config] changed {args.ChangedSetting.Definition.Section}.{args.ChangedSetting.Definition.Key}={args.ChangedSetting.BoxedValue}");
#endif
                RequestApply();
            };
        }

        public static void RequestApply()
        {
            EnsureDebouncer();
            if (_applyDebouncer != null)
            {
                _applyDebouncer.Request();
                return;
            }

            ApplyNow();
        }

        private static void EnsureDebouncer()
        {
            if (_applyDebouncer != null)
                return;

            MonoBehaviour runner = EnemyWaveManager.Instance;
            if (runner == null)
                return;

            _applyDebouncer = new ConfigApplyDebouncer(runner, ApplyNow, 0.25f);
        }

        public static void ApplyNow()
        {
#if DEBUG
            OutwardGameSettings.LogMessage("[FogQuality][Config] ApplyNow requested");
#endif
            FogQualityService.ForceApplyNow();
        }
    }
}
