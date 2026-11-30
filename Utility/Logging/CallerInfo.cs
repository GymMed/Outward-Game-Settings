using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace OutwardGameSettings.Utility.Logging
{
    /// <summary>
    /// Resolves the calling site ("Class@Method") for log prefixes, both at compile time
    /// (via <see cref="CallerMemberNameAttribute"/>/<see cref="CallerFilePathAttribute"/>/
    /// <see cref="CallerLineNumberAttribute"/>) and dynamically at runtime
    /// (via <see cref="System.Diagnostics.StackTrace"/>).
    ///
    /// Reusable single source for caller naming; replaces hand-typed "Class@Method" strings.
    /// NOTE: the JIT can inline methods, so runtime stack walking is best-effort; the
    /// compile-time caller attributes are authoritative for the immediate caller.
    /// </summary>
    public static class CallerInfo
    {
        public const string UnknownName = "unknown";

        /// <summary>
        /// Prefix for the immediate caller. Intended to be called directly by user code.
        /// </summary>
        public static string Current(
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0)
        {
            string declaringType = DeclaringTypeName(2) ?? FileNameToType(filePath);
            return Format(declaringType, memberName, filePath, lineNumber);
        }

        /// <summary>
        /// Returns "DeclaringType@MethodName" for a caller further up the stack.
        /// <paramref name="skipFrames"/> counts frames above this method (1 = direct caller).
        /// </summary>
        public static string Caller(int skipFrames = 1)
        {
            return ClassAtMethod(skipFrames);
        }

        /// <summary>
        /// Returns "DeclaringType@MethodName" for the frame <paramref name="skipFrames"/>
        /// above this method (1 = direct caller).
        /// </summary>
        public static string ClassAtMethod(int skipFrames = 1)
        {
            MethodBase method = GetCallerMethod(skipFrames);
            if (method == null)
                return UnknownName;

            string declaringType = method.DeclaringType?.Name ?? UnknownName;
            string methodName = method.Name ?? UnknownName;
            return declaringType + "@" + methodName;
        }

        public static string DeclaringTypeName(int skipFrames = 1)
        {
            return GetCallerMethod(skipFrames)?.DeclaringType?.Name;
        }

        public static string MethodName(int skipFrames = 1)
        {
            return GetCallerMethod(skipFrames)?.Name;
        }

        public static string Format(string declaringType, string memberName, string filePath, int lineNumber)
        {
            string type = string.IsNullOrEmpty(declaringType) ? UnknownName : declaringType;
            string member = string.IsNullOrEmpty(memberName) ? UnknownName : memberName;

            string prefix = type + "@" + member;

            string file = SafeFileName(filePath);
            if (!string.IsNullOrEmpty(file))
                prefix += " (" + file + ":" + lineNumber + ")";

            return prefix;
        }

        private static MethodBase GetCallerMethod(int skipFrames)
        {
            try
            {
                // +1 to skip this frame; callers express skip relative to their own frame.
                int skip = (skipFrames < 1 ? 1 : skipFrames) + 1;
                var trace = new StackTrace(skip, false);
                StackFrame frame = trace.GetFrame(0);
                return frame?.GetMethod();
            }
            catch (Exception ex)
            {
                // Caller resolution must never break logging itself; report, don't swallow.
                SafeWriteLine("CallerInfo@GetCallerMethod failed: " + ex);
                return null;
            }
        }

        private static string FileNameToType(string filePath)
        {
            string fileName = SafeFileName(filePath);
            return string.IsNullOrEmpty(fileName) ? null : StripExtension(fileName);
        }

        private static string StripExtension(string fileName)
        {
            int dot = fileName.LastIndexOf('.');
            return dot > 0 ? fileName.Substring(0, dot) : fileName;
        }

        private static string SafeFileName(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return null;

            try
            {
                return Path.GetFileName(filePath);
            }
            catch (Exception ex)
            {
                SafeWriteLine("CallerInfo@SafeFileName failed for '" + filePath + "': " + ex);
                return filePath;
            }
        }

        private static void SafeWriteLine(string message)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine(message);
            }
            catch (Exception ex)
            {
                try
                {
                    Console.Error.WriteLine(message + " (and Debug.WriteLine failed: " + ex + ")");
                }
                catch
                {
                    // No logging sink is available at all; nothing further can be reported.
                }
            }
        }
    }
}
