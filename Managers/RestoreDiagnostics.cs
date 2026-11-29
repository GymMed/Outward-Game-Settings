using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace OutwardGameSettings.Managers
{
    internal static class RestoreDiagnostics
    {
        private static readonly object Sync = new object();
        private static string _path;

        public static void Breadcrumb(string phase, string uid, string detail = null)
        {
#if DEBUG
            try
            {
                string path = EnsurePath();
                if (string.IsNullOrEmpty(path))
                    return;

                string line = $"{DateTime.UtcNow:O} | {phase} | uid='{uid ?? ""}' | {detail ?? ""}{Environment.NewLine}";
                lock (Sync)
                {
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch
            {
                // Never let diagnostics break restore.
            }
#else
            _ = phase;
            _ = uid;
            _ = detail;
#endif
        }

        public static void ResetSession(string reason)
        {
#if DEBUG
            try
            {
                string path = EnsurePath();
                if (string.IsNullOrEmpty(path))
                    return;

                string line = $"{DateTime.UtcNow:O} | session-reset | uid='' | {reason ?? ""}{Environment.NewLine}";
                lock (Sync)
                {
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch
            {
                // ignore
            }
#else
            _ = reason;
#endif
        }

        private static string EnsurePath()
        {
            try
            {
                if (!string.IsNullOrEmpty(_path))
                    return _path;

                string root = PathsManager.SavesPath;
                if (string.IsNullOrEmpty(root))
                    root = Application.persistentDataPath;

                string dir = Path.Combine(root, "_Diagnostics");
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, "EnemyRestoreBreadcrumb.log");
                return _path;
            }
            catch
            {
                return null;
            }
        }
    }
}
