using BepInEx.Logging;
using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace OutwardGameSettings.Utility.Logging
{
    /// <summary>
    /// Reusable logging + exception-guarding service (SRP). Wraps the plugin's BepInEx
    /// <see cref="ManualLogSource"/>, prefixes every line with the dynamic caller
    /// "Class@Method" (see <see cref="CallerInfo"/>), and — critically — never swallows a
    /// caught exception: it always prints what it caught (<see cref="Exception.ToString"/>).
    ///
    /// Use <see cref="Guard(Action,string,string,string,int)"/> /
    /// <see cref="Guard{T}(Func{T},T,string,string,string,int)"/> instead of hand-writing
    /// try/catch that ignores the exception. The mod's global <c>OutwardGameSettings.LogMessage</c>
    /// keeps working for backward compatibility.
    /// </summary>
    public static class LogService
    {
        /// <summary>Optional override; defaults to <see cref="OutwardGameSettings.Log"/>.</summary>
        public static ManualLogSource LogSource { get; set; }

        private static ManualLogSource Source
            => LogSource ?? TryGetPluginLog();

        // ----- plain logging -------------------------------------------------

        public static void LogInfo(
            string message,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
            => Emit(LogLevel.Info, message, memberName, filePath, lineNumber);

        public static void LogWarning(
            string message,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
            => Emit(LogLevel.Warning, message, memberName, filePath, lineNumber);

        public static void LogError(
            string message,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
            => Emit(LogLevel.Error, message, memberName, filePath, lineNumber);

        /// <summary>
        /// Logs an exception as an error with caller prefix; prints full <c>ex.ToString()</c>.
        /// </summary>
        public static void LogException(
            Exception ex,
            string message = null,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
        {
            string prefix = BuildPrefix(memberName, filePath, lineNumber, skipFrames: 0);
            string body = string.IsNullOrEmpty(message) ? string.Empty : message + " ";
            string detail = ex == null ? "<null exception>" : ex.ToString();
            SafeEmit(LogLevel.Error, $"{prefix} {body}{detail}");
        }

        // ----- exception guarding (DRY try/catch) ---------------------------

        /// <summary>
        /// Runs <paramref name="action"/>; on exception logs (never swallows) and returns
        /// <paramref name="fallback"/>.
        /// </summary>
        public static T Guard<T>(
            Func<T> action,
            T fallback = default,
            string context = null,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                string prefix = BuildPrefix(memberName, filePath, lineNumber, skipFrames: 0);
                string where = string.IsNullOrEmpty(context) ? string.Empty : $" ({context})";
                SafeEmit(LogLevel.Error, $"{prefix} guarded operation failed{where}: {ex}");
                return fallback;
            }
        }

        /// <summary>Runs <paramref name="action"/>; on exception logs (never swallows).</summary>
        public static void Guard(
            Action action,
            string context = null,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception ex)
            {
                string prefix = BuildPrefix(memberName, filePath, lineNumber, skipFrames: 0);
                string where = string.IsNullOrEmpty(context) ? string.Empty : $" ({context})";
                SafeEmit(LogLevel.Error, $"{prefix} guarded operation failed{where}: {ex}");
            }
        }

        /// <summary>
        /// Runs <paramref name="action"/> returning success; on exception logs (never swallows)
        /// and returns <c>false</c>. <paramref name="onError"/> may run extra cleanup.
        /// </summary>
        public static bool Try(
            Action action,
            string context = null,
            Action<Exception> onError = null,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
        {
            try
            {
                action?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                string prefix = BuildPrefix(memberName, filePath, lineNumber, skipFrames: 0);
                string where = string.IsNullOrEmpty(context) ? string.Empty : $" ({context})";
                SafeEmit(LogLevel.Error, $"{prefix} guarded operation failed{where}: {ex}");
                try { onError?.Invoke(ex); }
                catch (Exception cleanupEx)
                {
                    SafeEmit(LogLevel.Error, $"{prefix} error-cleanup failed: {cleanupEx}");
                }
                return false;
            }
        }

        // ----- internals ----------------------------------------------------

        private static void Emit(LogLevel level, string message, string memberName, string filePath, int lineNumber)
        {
            string prefix = BuildPrefix(memberName, filePath, lineNumber, skipFrames: 0);
            SafeEmit(level, $"{prefix} {message ?? string.Empty}");
        }

        private static string BuildPrefix(string memberName, string filePath, int lineNumber, int skipFrames)
        {
            // memberName + filePath are compile-time reliable caller info supplied by the compiler;
            // fall back to dynamic stack inspection, then to "unknown". Class name is derived from
            // the caller's file (class==file convention) or resolved dynamically.
            string member = !string.IsNullOrEmpty(memberName)
                ? memberName
                : (CallerInfo.MethodName(3 + skipFrames) ?? CallerInfo.UnknownName);

            string declaringType =
                FileNameToType(filePath)
                ?? CallerInfo.DeclaringTypeName(3 + skipFrames)
                ?? CallerInfo.UnknownName;

            string prefix = declaringType + "@" + member;

            string file = SafeFileName(filePath);
            if (!string.IsNullOrEmpty(file))
                prefix += " (" + file + ":" + lineNumber + ")";

            return prefix;
        }

        private static string FileNameToType(string filePath)
        {
            string file = SafeFileName(filePath);
            if (string.IsNullOrEmpty(file)) return null;
            int dot = file.LastIndexOf('.');
            return dot > 0 ? file.Substring(0, dot) : file;
        }

        private static string SafeFileName(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return null;
            try { return Path.GetFileName(filePath); }
            catch (Exception ex)
            {
                SafeEmit(LogLevel.Warning, "LogService@SafeFileName failed for '" + filePath + "': " + ex);
                return filePath;
            }
        }

        private static void SafeEmit(LogLevel level, string message)
        {
            string pluginPrefix = TryGetPluginPrefix();
            string line = string.IsNullOrEmpty(pluginPrefix) ? message : $"{pluginPrefix} {message}";

            ManualLogSource source = Source;
            try
            {
                if (source == null)
                {
                    // Fall back to Unity/system sinks; still print, never swallow.
                    WriteFallback(level, line);
                    return;
                }

                switch (level)
                {
                    case LogLevel.Warning: source.LogWarning(line); break;
                    case LogLevel.Error: source.LogError(line); break;
                    default: source.LogMessage(line); break;
                }
            }
            catch (Exception ex)
            {
                WriteFallback(level, line + " (and BepInEx logging failed: " + ex + ")");
            }
        }

        private static void WriteFallback(LogLevel level, string line)
        {
            try { UnityEngine.Debug.Log(line); }
            catch
            {
                try { Console.Error.WriteLine(line); }
                catch
                {
                    // No sink available; message text above was still constructed, nothing more we can do.
                }
            }
        }

        private static ManualLogSource TryGetPluginLog()
        {
            try { return OutwardGameSettings.Log; }
            catch (Exception ex)
            {
                WriteFallback(LogLevel.Warning, "LogService@TryGetPluginLog failed: " + ex);
                return null;
            }
        }

        private static string TryGetPluginPrefix()
        {
            try { return OutwardGameSettings.prefix; }
            catch (Exception ex)
            {
                WriteFallback(LogLevel.Warning, "LogService@TryGetPluginPrefix failed: " + ex);
                return null;
            }
        }
    }
}
