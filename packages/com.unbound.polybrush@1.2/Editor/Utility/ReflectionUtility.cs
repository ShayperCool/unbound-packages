// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Reflection;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class ReflectionUtility
    {
        internal const BindingFlags AllFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        internal static Type GetType(string typeName, string assemblyName = null)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            Type direct = Type.GetType(typeName);
            if (direct != null)
                return direct;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var asm = assemblies[i];
                if (!string.IsNullOrEmpty(assemblyName) &&
                    !string.Equals(asm.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Type found = asm.GetType(typeName);
                if (found != null)
                    return found;
            }

            return null;
        }

        internal static Component GetComponent(GameObject go, string typeName)
        {
            if (go == null || string.IsNullOrEmpty(typeName))
                return null;

            Type t = GetType(typeName);
            return t != null ? go.GetComponent(t) : null;
        }

        internal static bool HasComponent(GameObject go, string typeName)
        {
            return GetComponent(go, typeName) != null;
        }

        internal static object Invoke(object target, Type type, string methodName, BindingFlags flags, params object[] args)
        {
            if (type == null || string.IsNullOrEmpty(methodName))
                return null;

            MethodInfo mi = type.GetMethod(methodName, flags);
            return mi != null ? mi.Invoke(target, args) : null;
        }

        internal static object GetValue(object target, Type type, string memberName, BindingFlags flags = AllFlags)
        {
            if (type == null || string.IsNullOrEmpty(memberName))
                return null;

            PropertyInfo pi = type.GetProperty(memberName, flags);
            if (pi != null)
                return pi.GetValue(target, null);

            FieldInfo fi = type.GetField(memberName, flags);
            if (fi != null)
                return fi.GetValue(target);

            return null;
        }

        internal static bool SetValue(object target, Type type, string memberName, object value, BindingFlags flags = AllFlags)
        {
            if (type == null || string.IsNullOrEmpty(memberName))
                return false;

            PropertyInfo pi = type.GetProperty(memberName, flags);
            if (pi != null && pi.CanWrite)
            {
                pi.SetValue(target, value, null);
                return true;
            }

            FieldInfo fi = type.GetField(memberName, flags);
            if (fi != null)
            {
                fi.SetValue(target, value);
                return true;
            }

            return false;
        }
    }
}
