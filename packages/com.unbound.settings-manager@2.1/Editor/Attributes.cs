// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Marks a static <see cref="IUserSetting"/> field for discovery by <see cref="UserSettingsProvider"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class UserSettingAttribute : Attribute
    {
        public string category { get; }
        public GUIContent title { get; }
        public bool visibleInSettingsProvider { get; }

        public UserSettingAttribute()
        {
            visibleInSettingsProvider = false;
            category = null;
            title = null;
        }

        public UserSettingAttribute(string category, string title, string tooltip = null)
        {
            visibleInSettingsProvider = true;
            this.category = category;
            this.title = new GUIContent(title, tooltip);
        }
    }

    /// <summary>
    /// Marks a field as an unlisted settings key tracked for reset and Developer Mode inspection.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SettingsKeyAttribute : Attribute
    {
        public string key { get; }
        public SettingsScope scope { get; }

        public SettingsKeyAttribute(string key, SettingsScope scope = SettingsScope.Project)
        {
            this.key = key;
            this.scope = scope;
        }
    }

    /// <summary>
    /// Marks a static method with signature <c>void Method(string searchContext)</c> to render a custom IMGUI block
    /// under a category in <see cref="UserSettingsProvider"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UserSettingBlockAttribute : Attribute
    {
        public string category { get; }

        public UserSettingBlockAttribute(string category)
        {
            this.category = category;
        }
    }
}
