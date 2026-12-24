// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Analytics;

namespace UnityEditor.Analytics
{
    public class CustomEnumPopup
    {
        private const int k_MaxCacheEntries = 2048;

        private static readonly ConcurrentDictionary<object, string> s_EnumValueCache =
            new ConcurrentDictionary<object, string>();

        private static readonly ConcurrentDictionary<Type, EnumCase.Styles> s_EnumStyleCache =
            new ConcurrentDictionary<Type, EnumCase.Styles>();

        private static readonly ConcurrentDictionary<(Type, string), string> s_TypeNameCache =
            new ConcurrentDictionary<(Type, string), string>();

        private static readonly ConcurrentDictionary<string, Type> s_EnumTypeCache =
            new ConcurrentDictionary<string, Type>(StringComparer.Ordinal);

        public CustomEnumPopup()
        {
        }

        public static string EnumToString(object enumValue)
        {
            if (enumValue == null)
                return string.Empty;

            if (s_EnumValueCache.TryGetValue(enumValue, out string cached))
                return cached;

            string formatted = EnumTypeToString(enumValue.GetType(), enumValue.ToString());
            if (s_EnumValueCache.Count < k_MaxCacheEntries)
                s_EnumValueCache.TryAdd(enumValue, formatted);

            return formatted;
        }

        public static string EnumTypeToString(Type t, string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            if (t == null)
                return name;

            var key = (t, name);
            if (s_TypeNameCache.TryGetValue(key, out string cached))
                return cached;

            EnumCase.Styles style = GetEnumCaseStyle(t);
            string formatted = FormatByStyle(name, style);
            if (s_TypeNameCache.Count < k_MaxCacheEntries)
                s_TypeNameCache.TryAdd(key, formatted);

            return formatted;
        }

        public static Type GetEnumType(string enumName)
        {
            if (string.IsNullOrEmpty(enumName))
                return null;

            if (s_EnumTypeCache.TryGetValue(enumName, out Type cached))
                return cached;

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Assembly asm = assemblies[i];
                Type direct = asm.GetType(enumName, false);
                if (direct != null && string.Equals(direct.FullName, enumName, StringComparison.Ordinal))
                {
                    if (s_EnumTypeCache.Count < k_MaxCacheEntries)
                        s_EnumTypeCache.TryAdd(enumName, direct);
                    return direct;
                }
            }

            return null;
        }

        public static string Popup(Rect rect, SerializedProperty property, bool canCustomize = false)
        {
            if (property == null)
                return string.Empty;

            SerializedProperty enumTypeProp = property.FindPropertyRelative("m_EnumType");
            SerializedProperty valueProp = property.FindPropertyRelative("m_Value");
            SerializedProperty popupIndexProp = property.FindPropertyRelative("m_PopupIndex");
            SerializedProperty editingCustomProp = property.FindPropertyRelative("m_EditingCustomValue");
            SerializedProperty customValueProp = property.FindPropertyRelative("m_CustomValue");

            string currentValue = valueProp != null ? valueProp.stringValue : string.Empty;
            Type enumType = enumTypeProp != null ? GetEnumType(enumTypeProp.stringValue) : null;
            if (enumType == null || !enumType.IsEnum)
            {
                if (valueProp != null)
                {
                    currentValue = EditorGUI.TextField(rect, currentValue);
                    valueProp.stringValue = currentValue;
                }
                return currentValue;
            }

            if (canCustomize && editingCustomProp != null && editingCustomProp.boolValue)
            {
                string customText = customValueProp != null ? customValueProp.stringValue : currentValue;
                customText = EditorGUI.TextField(rect, customText ?? string.Empty);
                if (customValueProp != null)
                    customValueProp.stringValue = customText;
                if (valueProp != null)
                    valueProp.stringValue = customText;
                return customText;
            }

            string[] rawNames = Enum.GetNames(enumType);
            int optionCount = canCustomize ? rawNames.Length + 1 : rawNames.Length;
            string[] options = new string[optionCount];
            int selected = popupIndexProp != null ? popupIndexProp.intValue : 0;

            for (int i = 0; i < rawNames.Length; i++)
            {
                string formatted = EnumTypeToString(enumType, rawNames[i]);
                options[i] = formatted;
                if (string.Equals(formatted, currentValue, StringComparison.Ordinal))
                    selected = i;
            }

            if (canCustomize)
                options[rawNames.Length] = "Custom...";

            if (selected < 0 || selected >= optionCount)
                selected = 0;

            int next = EditorGUI.Popup(rect, selected, options);
            if (popupIndexProp != null)
                popupIndexProp.intValue = next;

            if (canCustomize && next == rawNames.Length)
            {
                if (editingCustomProp != null)
                    editingCustomProp.boolValue = true;
                return currentValue;
            }

            if (next >= 0 && next < rawNames.Length)
            {
                currentValue = options[next];
                if (valueProp != null)
                    valueProp.stringValue = currentValue;
            }

            return currentValue;
        }

        private static EnumCase.Styles GetEnumCaseStyle(Type t)
        {
            if (s_EnumStyleCache.TryGetValue(t, out EnumCase.Styles style))
                return style;

            var attr = t.GetCustomAttribute<EnumCase>(false);
            style = attr != null ? attr.Style : EnumCase.Styles.None;

            if (s_EnumStyleCache.Count < k_MaxCacheEntries)
                s_EnumStyleCache.TryAdd(t, style);

            return style;
        }

        private static string FormatByStyle(string name, EnumCase.Styles style)
        {
            switch (style)
            {
                case EnumCase.Styles.Lower:
                    return name.ToLowerInvariant();
                case EnumCase.Styles.Snake:
                    return ToSnakeCase(name);
                default:
                    return name;
            }
        }

        private static string ToSnakeCase(string input)
        {
            var sb = new StringBuilder(input.Length + 4);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (char.IsUpper(c))
                {
                    if (i > 0 && input[i - 1] != '_')
                    {
                        bool prevUpper = char.IsUpper(input[i - 1]);
                        bool nextLower = (i + 1 < input.Length) && char.IsLower(input[i + 1]);
                        if (!prevUpper || nextLower)
                            sb.Append('_');
                    }
                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
