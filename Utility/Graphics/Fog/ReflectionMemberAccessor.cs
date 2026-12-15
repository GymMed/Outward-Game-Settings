using System;
using System.Collections.Generic;
using System.Reflection;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class ReflectionMemberAccessor
    {
        private static readonly Dictionary<string, MemberInfo> Cache = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);
        private static readonly object CacheLock = new object();

        public static bool TrySetFloat(object target, string memberName, float value)
        {
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            MemberInfo member = GetMember(target.GetType(), memberName);
            if (member is FieldInfo field && field.FieldType == typeof(float))
            {
                field.SetValue(target, value);
                return true;
            }

            if (member is PropertyInfo property && property.PropertyType == typeof(float) && property.CanWrite)
            {
                property.SetValue(target, value, null);
                return true;
            }

            return false;
        }

        public static bool TryGetFloat(object target, string memberName, out float value)
        {
            value = 0f;
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            MemberInfo member = GetMember(target.GetType(), memberName);
            if (member is FieldInfo field && field.FieldType == typeof(float))
            {
                value = (float)field.GetValue(target);
                return true;
            }

            if (member is PropertyInfo property && property.PropertyType == typeof(float) && property.CanRead)
            {
                value = (float)property.GetValue(target, null);
                return true;
            }

            return false;
        }

        public static bool TryGetBool(object target, string memberName, out bool value)
        {
            value = false;
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            MemberInfo member = GetMember(target.GetType(), memberName);
            if (member is FieldInfo field && field.FieldType == typeof(bool))
            {
                value = (bool)field.GetValue(target);
                return true;
            }

            if (member is PropertyInfo property && property.PropertyType == typeof(bool) && property.CanRead)
            {
                value = (bool)property.GetValue(target, null);
                return true;
            }

            return false;
        }

        public static bool TrySetBool(object target, string memberName, bool value)
        {
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            MemberInfo member = GetMember(target.GetType(), memberName);
            if (member is FieldInfo field && field.FieldType == typeof(bool))
            {
                field.SetValue(target, value);
                return true;
            }

            if (member is PropertyInfo property && property.PropertyType == typeof(bool) && property.CanWrite)
            {
                property.SetValue(target, value, null);
                return true;
            }

            return false;
        }

        private static MemberInfo GetMember(Type type, string memberName)
        {
            string key = type.FullName + "|" + memberName;
            lock (CacheLock)
            {
                MemberInfo cached;
                if (Cache.TryGetValue(key, out cached))
                    return cached;

                MemberInfo member = (MemberInfo)type.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                Cache[key] = member;
                return member;
            }
        }
    }
}
