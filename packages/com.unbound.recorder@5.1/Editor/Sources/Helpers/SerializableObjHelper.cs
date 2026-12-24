// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Reflection;

namespace UnityEditor.Recorder
{
    internal static class SerializableObjHelper
    {
        public static object GetTargetObjectOfProperty(SerializedProperty prop)
        {
            if (prop == null || prop.serializedObject == null)
                return null;

            object obj = prop.serializedObject.targetObject;
            string path = prop.propertyPath.Replace(".Array.data[", "[");
            string[] elements = path.Split('.');
            for (int i = 0; i < elements.Length && obj != null; i++)
            {
                string element = elements[i];
                int bracketIdx = element.IndexOf('[');
                if (bracketIdx >= 0)
                {
                    string fieldName = element.Substring(0, bracketIdx);
                    int endBracket = element.IndexOf(']', bracketIdx + 1);
                    if (endBracket > bracketIdx + 1 && int.TryParse(element.Substring(bracketIdx + 1, endBracket - bracketIdx - 1), out int index))
                    {
                        obj = GetFieldValue(obj, fieldName);
                        if (obj is System.Collections.IList list && index >= 0 && index < list.Count)
                            obj = list[index];
                        else
                            return null;
                    }
                }
                else
                {
                    obj = GetFieldValue(obj, element);
                }
            }
            return obj;
        }

        private static object GetFieldValue(object source, string name)
        {
            if (source == null)
                return null;
            Type type = source.GetType();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            while (type != null)
            {
                var field = type.GetField(name, flags);
                if (field != null)
                    return field.GetValue(source);
                type = type.BaseType;
            }
            return null;
        }
    }
}
