// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Internal discovery, keyword extraction, Developer Mode filter state, and reset helpers
    /// shared by <see cref="UserSettingsProvider"/> and <see cref="SettingsGUILayout"/>.
    /// </summary>
    internal static class UserSettings
    {
        internal const string k_DeveloperModePrefKey = "DeveloperMode";
        internal const string k_Uncategorized = "Uncategorized";

        internal readonly struct FieldEntry
        {
            public readonly GUIContent title;
            public readonly IUserSetting setting;

            public FieldEntry(GUIContent title, IUserSetting setting)
            {
                this.title = title;
                this.setting = setting;
            }
        }

        internal readonly struct UnlistedKeyEntry
        {
            public readonly string key;
            public readonly SettingsScope scope;
            public readonly Type valueType;
            public readonly IUserSetting setting;

            public UnlistedKeyEntry(string key, SettingsScope scope, Type valueType, IUserSetting setting)
            {
                this.key = key;
                this.scope = scope;
                this.valueType = valueType;
                this.setting = setting;
            }
        }

        internal sealed class DiscoveryResult
        {
            public readonly List<string> sortedCategories = new List<string>();
            public readonly Dictionary<string, List<FieldEntry>> visibleFieldsByCategory =
                new Dictionary<string, List<FieldEntry>>(StringComparer.Ordinal);
            public readonly Dictionary<string, List<Action<string>>> blocksByCategory =
                new Dictionary<string, List<Action<string>>>(StringComparer.Ordinal);
            public readonly List<IUserSetting> allRegisteredSettings = new List<IUserSetting>();
            public readonly List<IUserSetting> hiddenSettings = new List<IUserSetting>();
            public readonly List<UnlistedKeyEntry> unlistedKeys = new List<UnlistedKeyEntry>();
            public readonly HashSet<string> keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            public void Clear()
            {
                sortedCategories.Clear();
                visibleFieldsByCategory.Clear();
                blocksByCategory.Clear();
                allRegisteredSettings.Clear();
                hiddenSettings.Clear();
                unlistedKeys.Clear();
                keywords.Clear();
            }
        }

        static MethodInfo s_DeleteKeyGenericMethod;

        internal static bool showProjectScopeInDevMode = true;
        internal static bool showUserScopeInDevMode = true;
        internal static bool showHiddenInDevMode = false;

        internal static bool IsDeveloperModeEnabled()
        {
            return EditorPrefs.GetBool(k_DeveloperModePrefKey, false);
        }

        internal static bool ShouldDisplaySetting(IUserSetting setting)
        {
            if (setting == null)
                return false;

            if (!IsDeveloperModeEnabled())
                return true;

            return setting.scope == SettingsScope.Project ? showProjectScopeInDevMode : showUserScopeInDevMode;
        }

        internal static void AddKeywordsFromText(string text, HashSet<string> destination)
        {
            if (string.IsNullOrEmpty(text) || destination == null)
                return;

            int i = 0;
            int len = text.Length;
            while (i < len)
            {
                while (i < len && text[i] == ' ')
                    i++;

                int start = i;
                while (i < len && text[i] != ' ')
                    i++;

                if (i > start)
                    destination.Add(text.Substring(start, i - start));
            }
        }

        internal static void CollectEntries(Assembly[] assemblies, DiscoveryResult result)
        {
            result.Clear();
            if (assemblies == null)
                return;

            bool devMode = IsDeveloperModeEnabled();
            var categorySet = new HashSet<string>(StringComparer.Ordinal);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Static | BindingFlags.Instance |
                                       BindingFlags.DeclaredOnly;

            for (int a = 0; a < assemblies.Length; a++)
            {
                var asm = assemblies[a];
                if (asm == null)
                    continue;

                Type[] types;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }

                if (types == null)
                    continue;

                for (int t = 0; t < types.Length; t++)
                {
                    var type = types[t];
                    if (type == null || type.ContainsGenericParameters)
                        continue;

                    CollectFields(type, flags, devMode, categorySet, result);
                    CollectBlocks(type, flags, devMode, categorySet, result);
                }
            }

            result.sortedCategories.AddRange(categorySet);
            result.sortedCategories.Sort(StringComparer.Ordinal);
        }

        static void CollectFields(
            Type type,
            BindingFlags flags,
            bool devMode,
            HashSet<string> categorySet,
            DiscoveryResult result)
        {
            FieldInfo[] fields = type.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];

                var userSettingAttr = (UserSettingAttribute)Attribute.GetCustomAttribute(field, typeof(UserSettingAttribute));
                if (userSettingAttr != null)
                {
                    if (!field.IsStatic)
                    {
                        Debug.LogWarning(
                            $"[UserSetting] attribute is not supported on instance fields ({type.FullName}.{field.Name}). Declare the field as static.");
                        continue;
                    }

                    object rawVal = field.GetValue(null);
                    if (!(rawVal is IUserSetting setting))
                    {
                        Debug.LogWarning(
                            $"[UserSetting] field {type.FullName}.{field.Name} must be initialized to a non-null IUserSetting instance.");
                        continue;
                    }

                    result.allRegisteredSettings.Add(setting);

                    if (!userSettingAttr.visibleInSettingsProvider)
                    {
                        result.hiddenSettings.Add(setting);
                        continue;
                    }

                    string category = string.IsNullOrEmpty(userSettingAttr.category)
                        ? k_Uncategorized
                        : userSettingAttr.category;

                    if (string.Equals(category, UserSettingsProvider.developerModeCategory, StringComparison.Ordinal) && !devMode)
                        continue;

                    categorySet.Add(category);
                    if (!result.visibleFieldsByCategory.TryGetValue(category, out var list))
                    {
                        list = new List<FieldEntry>();
                        result.visibleFieldsByCategory[category] = list;
                    }

                    GUIContent title = userSettingAttr.title ?? new GUIContent(field.Name);
                    list.Add(new FieldEntry(title, setting));
                    AddKeywordsFromText(title.text, result.keywords);
                }

                var keyAttr = (SettingsKeyAttribute)Attribute.GetCustomAttribute(field, typeof(SettingsKeyAttribute));
                if (keyAttr != null)
                {
                    IUserSetting staticSetting = field.IsStatic ? field.GetValue(null) as IUserSetting : null;
                    Type valueType = staticSetting != null ? staticSetting.type : UnwrapSettingValueType(field.FieldType);
                    result.unlistedKeys.Add(new UnlistedKeyEntry(keyAttr.key, keyAttr.scope, valueType, staticSetting));
                }
            }
        }

        static Type UnwrapSettingValueType(Type fieldType)
        {
            for (Type cur = fieldType; cur != null && cur != typeof(object); cur = cur.BaseType)
            {
                if (cur.IsGenericType && cur.GetGenericTypeDefinition() == typeof(UserSetting<>))
                    return cur.GetGenericArguments()[0];
            }

            return fieldType;
        }

        static void CollectBlocks(
            Type type,
            BindingFlags flags,
            bool devMode,
            HashSet<string> categorySet,
            DiscoveryResult result)
        {
            MethodInfo[] methods = type.GetMethods(flags);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                var blockAttr = (UserSettingBlockAttribute)Attribute.GetCustomAttribute(method, typeof(UserSettingBlockAttribute));
                if (blockAttr == null)
                    continue;

                if (!method.IsStatic)
                {
                    Debug.LogWarning(
                        $"UserSettingBlockAttribute can only be applied to static methods ({type.FullName}.{method.Name}).");
                    continue;
                }

                if (method.ContainsGenericParameters)
                {
                    Debug.LogWarning(
                        $"UserSettingBlockAttribute cannot be applied to generic methods ({type.FullName}.{method.Name}).");
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length < 1 || parameters[0].ParameterType != typeof(string))
                {
                    Debug.LogWarning(
                        $"UserSettingBlockAttribute method {type.FullName}.{method.Name} must take a string searchContext parameter.");
                    continue;
                }

                string category = string.IsNullOrEmpty(blockAttr.category)
                    ? k_Uncategorized
                    : blockAttr.category;

                if (string.Equals(category, UserSettingsProvider.developerModeCategory, StringComparison.Ordinal) && !devMode)
                    continue;

                Action<string> callback = CreateBlockDelegate(method, parameters.Length);
                categorySet.Add(category);
                if (!result.blocksByCategory.TryGetValue(category, out var list))
                {
                    list = new List<Action<string>>();
                    result.blocksByCategory[category] = list;
                }

                list.Add(callback);
            }
        }

        static Action<string> CreateBlockDelegate(MethodInfo method, int parameterCount)
        {
            if (parameterCount == 1 && method.ReturnType == typeof(void) && !method.IsGenericMethod)
                return (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), method);

            object[] args = new object[parameterCount];
            ParameterInfo[] parameters = method.GetParameters();
            for (int i = 1; i < parameterCount; i++)
                args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;

            return searchContext =>
            {
                args[0] = searchContext;
                method.Invoke(null, args);
            };
        }

        internal static void ResetAll(Settings settings, DiscoveryResult discovery)
        {
            if (discovery == null)
                return;

            for (int i = 0; i < discovery.allRegisteredSettings.Count; i++)
                discovery.allRegisteredSettings[i]?.Reset(false);

            for (int i = 0; i < discovery.unlistedKeys.Count; i++)
            {
                var entry = discovery.unlistedKeys[i];
                if (entry.setting != null)
                {
                    entry.setting.Reset(false);
                }
                else if (settings != null && !string.IsNullOrEmpty(entry.key) && entry.valueType != null)
                {
                    DeleteKeyByType(settings, entry.valueType, entry.key, entry.scope);
                }
            }

            settings?.Save();
        }

        static void DeleteKeyByType(Settings settings, Type valueType, string key, SettingsScope scope)
        {
            if (s_DeleteKeyGenericMethod == null)
            {
                MethodInfo[] methods = typeof(Settings).GetMethods(BindingFlags.Public | BindingFlags.Instance);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != nameof(Settings.DeleteKey) || !m.IsGenericMethodDefinition)
                        continue;

                    if (m.GetGenericArguments().Length != 1)
                        continue;

                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 2 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(SettingsScope))
                    {
                        s_DeleteKeyGenericMethod = m;
                        break;
                    }
                }
            }

            if (s_DeleteKeyGenericMethod == null)
                return;

            try
            {
                MethodInfo closed = s_DeleteKeyGenericMethod.MakeGenericMethod(valueType);
                closed.Invoke(settings, new object[] { key, scope });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to clear unlisted settings key \"{key}\": {ex.Message}");
            }
        }
    }
}
