using BepInEx;
using BepInEx.Configuration;
using System;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class MaintenanceConfigs
    {
        public static ConfigEntry<string> ResetAllConfigsToDefaults;
        private static bool _isResetting;

        public static void Init(BaseUnityPlugin plugin)
        {
            ResetAllConfigsToDefaults = plugin.Config.Bind(
                "Maintenance",
                "ResetAllConfigsToDefaults",
                "No",
                new ConfigDescription(
                    "BepInEx has no button action. Set to ResetToDefaults to reset ALL mod config values to defaults. The value switches back to No automatically.",
                    new AcceptableValueList<string>("No", "ResetToDefaults"))
            );

            ResetAllConfigsToDefaults.SettingChanged += (_, __) => TryReset(plugin);
        }

        private static void TryReset(BaseUnityPlugin plugin)
        {
            if (_isResetting)
                return;
            if (!string.Equals(ResetAllConfigsToDefaults?.Value, "ResetToDefaults", StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                _isResetting = true;
                int resetCount = 0;

                foreach (ConfigDefinition key in plugin.Config.Keys)
                {
                    if (key.Section == "Maintenance" && key.Key == "ResetAllConfigsToDefaults")
                        continue;

                    ConfigEntryBase entry = plugin.Config[key];
                    if (entry == null)
                        continue;

                    object current = entry.BoxedValue;
                    object def = entry.DefaultValue;
                    if ((current == null && def == null) || (current != null && current.Equals(def)))
                        continue;

                    entry.BoxedValue = def;
                    resetCount++;
                }

                OutwardGameSettings.LogMessage($"MaintenanceConfigs: reset {resetCount} config value(s) to defaults.");
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"MaintenanceConfigs reset failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
            finally
            {
                _isResetting = false;
                if (ResetAllConfigsToDefaults != null)
                    ResetAllConfigsToDefaults.Value = "No";
            }
        }
    }
}
