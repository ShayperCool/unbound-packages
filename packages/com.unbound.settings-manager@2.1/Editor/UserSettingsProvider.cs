// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Automatic <see cref="SettingsProvider"/> that discovers <see cref="UserSettingAttribute"/>,
    /// <see cref="SettingsKeyAttribute"/>, and <see cref="UserSettingBlockAttribute"/> declarations
    /// across specified assemblies and renders a searchable IMGUI interface.
    /// </summary>
    public sealed class UserSettingsProvider : SettingsProvider
    {
        public const string developerModeCategory = "Developer Mode";

        const string k_UnboundIconPath = "Packages/com.unbound.settings-manager/Content/Options.png";
        const string k_CompatIconPath = "Packages/com.unity.settings-manager/Content/Options.png";
        const string k_IconGuid = "9eff477e4332346818c96745043dae9e";
        const string k_OptionsTooltip = "Options specific to this category of settings.";
        const string k_ResetAllTooltip = "Reset all settings in this category.";

        static Texture2D s_OptionsIcon;
        static bool s_OptionsIconLoaded;
        static GUIStyle s_OptionsButtonStyle;
        static GUIContent s_OptionsButtonContent;

        readonly Settings m_Settings;
        readonly Assembly[] m_Assemblies;
        readonly UserSettings.DiscoveryResult m_Discovery = new UserSettings.DiscoveryResult();

        bool m_BlockKeywordsCollected;
        bool m_CollectingBlockKeywordsInPass;

        public UserSettingsProvider(
            string path,
            Settings settings,
            Assembly[] assemblies,
            SettingsScope scopes = SettingsScope.User)
            : base(path, scopes)
        {
            m_Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            m_Assemblies = assemblies ?? throw new ArgumentNullException(nameof(assemblies));
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            base.OnActivate(searchContext, rootElement);

            UserSettings.CollectEntries(m_Assemblies, m_Discovery);
            keywords = new HashSet<string>(m_Discovery.keywords, StringComparer.OrdinalIgnoreCase);

            m_BlockKeywordsCollected = m_Discovery.blocksByCategory.Count == 0;
            m_CollectingBlockKeywordsInPass = false;
        }

        public override void OnGUI(string searchContext)
        {
            if (!m_BlockKeywordsCollected)
            {
                Event evt = Event.current;
                if (evt == null)
                {
                    RunBlockKeywordCapture();
                    m_BlockKeywordsCollected = true;
                    keywords = new HashSet<string>(m_Discovery.keywords, StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    if (evt.type == EventType.Layout)
                        m_CollectingBlockKeywordsInPass = true;

                    if (!m_CollectingBlockKeywordsInPass)
                        return;

                    RunBlockKeywordCapture();
                    if (evt.type == EventType.Repaint)
                    {
                        m_BlockKeywordsCollected = true;
                        m_CollectingBlockKeywordsInPass = false;
                        keywords = new HashSet<string>(m_Discovery.keywords, StringComparer.OrdinalIgnoreCase);
                        if (EditorWindow.focusedWindow != null)
                            EditorWindow.focusedWindow.Repaint();
                    }

                    return;
                }
            }

            EditorGUI.BeginChangeCheck();

            if (!string.IsNullOrWhiteSpace(searchContext))
            {
                DrawFilteredSettings(searchContext);
            }
            else
            {
                DrawCategorizedSettings(searchContext);
            }

            if (UserSettings.IsDeveloperModeEnabled() && UserSettings.showHiddenInDevMode)
                DrawDeveloperHiddenAndUnlistedSection();

            if (EditorGUI.EndChangeCheck())
                m_Settings.Save();
        }

        public override void OnTitleBarGUI()
        {
            EnsureOptionsButtonResources();

            if (GUILayout.Button(s_OptionsButtonContent, s_OptionsButtonStyle, GUILayout.Width(14f), GUILayout.Height(14f)))
                ShowOptionsMenu();
        }

        void RunBlockKeywordCapture()
        {
            SettingsGUILayout.BeginKeywordCapture(m_Discovery.keywords);
            try
            {
                foreach (var pair in m_Discovery.blocksByCategory)
                {
                    var blocks = pair.Value;
                    for (int i = 0; i < blocks.Count; i++)
                        blocks[i]?.Invoke("Search");
                }
            }
            finally
            {
                SettingsGUILayout.EndKeywordCapture();
            }
        }

        void DrawFilteredSettings(string searchContext)
        {
            for (int c = 0; c < m_Discovery.sortedCategories.Count; c++)
            {
                string category = m_Discovery.sortedCategories[c];

                if (m_Discovery.visibleFieldsByCategory.TryGetValue(category, out var fields))
                {
                    for (int i = 0; i < fields.Count; i++)
                    {
                        var entry = fields[i];
                        if (!UserSettings.ShouldDisplaySetting(entry.setting))
                            continue;

                        if (SettingsGUILayout.MatchesSearch(entry.title.text, searchContext))
                            DrawSettingField(entry.title, entry.setting);
                    }
                }

                if (m_Discovery.blocksByCategory.TryGetValue(category, out var blocks))
                {
                    for (int i = 0; i < blocks.Count; i++)
                        blocks[i]?.Invoke(searchContext);
                }
            }
        }

        void DrawCategorizedSettings(string searchContext)
        {
            for (int c = 0; c < m_Discovery.sortedCategories.Count; c++)
            {
                string category = m_Discovery.sortedCategories[c];
                GUILayout.Label(category, EditorStyles.boldLabel);

                if (m_Discovery.visibleFieldsByCategory.TryGetValue(category, out var fields))
                {
                    for (int i = 0; i < fields.Count; i++)
                    {
                        var entry = fields[i];
                        if (!UserSettings.ShouldDisplaySetting(entry.setting))
                            continue;

                        DrawSettingField(entry.title, entry.setting);
                    }
                }

                if (m_Discovery.blocksByCategory.TryGetValue(category, out var blocks))
                {
                    for (int i = 0; i < blocks.Count; i++)
                        blocks[i]?.Invoke(searchContext);
                }

                GUILayout.Space(8f);
            }
        }

        void DrawDeveloperHiddenAndUnlistedSection()
        {
            if (m_Discovery.hiddenSettings.Count > 0)
            {
                GUILayout.Label("Hidden Settings", EditorStyles.boldLabel);
                for (int i = 0; i < m_Discovery.hiddenSettings.Count; i++)
                {
                    var setting = m_Discovery.hiddenSettings[i];
                    if (UserSettings.ShouldDisplaySetting(setting))
                        DrawSettingField(new GUIContent($"[{setting.scope}] {setting.key}"), setting);
                }

                GUILayout.Space(8f);
            }

            if (m_Discovery.unlistedKeys.Count > 0)
            {
                GUILayout.Label("Unlisted Settings Keys", EditorStyles.boldLabel);
                for (int i = 0; i < m_Discovery.unlistedKeys.Count; i++)
                {
                    var entry = m_Discovery.unlistedKeys[i];
                    if (entry.setting != null && UserSettings.ShouldDisplaySetting(entry.setting))
                        DrawSettingField(new GUIContent($"[{entry.scope}] {entry.key}"), entry.setting);
                    else
                        EditorGUILayout.LabelField($"[{entry.scope}] {entry.key}", entry.valueType != null ? entry.valueType.Name : "Unknown");
                }

                GUILayout.Space(8f);
            }
        }

        static void DrawSettingField(GUIContent label, IUserSetting setting)
        {
            if (setting == null)
                return;

            object current = setting.GetValue();
            Type valueType = setting.type;
            object updated = current;
            bool editable = true;

            EditorGUI.BeginChangeCheck();

            if (valueType == typeof(float))
            {
                updated = EditorGUILayout.FloatField(label, current is float f ? f : 0f);
            }
            else if (valueType == typeof(int))
            {
                updated = EditorGUILayout.IntField(label, current is int iv ? iv : 0);
            }
            else if (valueType == typeof(bool))
            {
                updated = EditorGUILayout.Toggle(label, current is bool b && b);
            }
            else if (valueType == typeof(string))
            {
                updated = EditorGUILayout.TextField(label, current as string ?? string.Empty);
            }
            else if (valueType == typeof(Color))
            {
                updated = EditorGUILayout.ColorField(label, current is Color c ? c : Color.white);
            }
            else if (valueType == typeof(Gradient))
            {
                updated = EditorGUILayout.GradientField(label, current as Gradient ?? new Gradient());
            }
            else if (valueType == typeof(Vector2))
            {
                updated = EditorGUILayout.Vector2Field(label, current is Vector2 v2 ? v2 : Vector2.zero);
            }
            else if (valueType == typeof(Vector3))
            {
                updated = EditorGUILayout.Vector3Field(label, current is Vector3 v3 ? v3 : Vector3.zero);
            }
            else if (valueType == typeof(Vector4))
            {
                updated = EditorGUILayout.Vector4Field(label, current is Vector4 v4 ? v4 : Vector4.zero);
            }
            else if (valueType.IsEnum)
            {
                Enum enumVal = current as Enum ?? (Enum)Activator.CreateInstance(valueType);
                if (valueType.IsDefined(typeof(FlagsAttribute), false))
                    updated = EditorGUILayout.EnumFlagsField(label, enumVal);
                else
                    updated = EditorGUILayout.EnumPopup(label, enumVal);
            }
            else if (typeof(UnityEngine.Object).IsAssignableFrom(valueType))
            {
                updated = EditorGUILayout.ObjectField(label, current as UnityEngine.Object, valueType, false);
            }
            else
            {
                editable = false;
                EditorGUILayout.LabelField(label, new GUIContent(current == null ? "null" : current.ToString()));
            }

            if (editable && EditorGUI.EndChangeCheck())
                setting.SetValue(updated, false);
            else if (!editable)
                EditorGUI.EndChangeCheck();

            SettingsGUILayout.DoResetContextMenuForLastRect(setting);
        }

        static void EnsureOptionsButtonResources()
        {
            if (!s_OptionsIconLoaded)
            {
                s_OptionsIconLoaded = true;
                s_OptionsIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(k_UnboundIconPath);
                if (s_OptionsIcon == null)
                    s_OptionsIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(k_CompatIconPath);
                if (s_OptionsIcon == null)
                {
                    string guidPath = AssetDatabase.GUIDToAssetPath(k_IconGuid);
                    if (!string.IsNullOrEmpty(guidPath))
                        s_OptionsIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(guidPath);
                }
            }

            if (s_OptionsButtonStyle == null)
            {
                s_OptionsButtonStyle = new GUIStyle(GUIStyle.none)
                {
                    fixedWidth = 14f,
                    fixedHeight = 14f,
                    margin = new RectOffset(2, 4, 4, 2)
                };
            }

            if (s_OptionsButtonContent == null)
            {
                s_OptionsButtonContent = s_OptionsIcon != null
                    ? new GUIContent(s_OptionsIcon, k_OptionsTooltip)
                    : new GUIContent("*", k_OptionsTooltip);
            }
        }

        void ShowOptionsMenu()
        {
            var menu = new GenericMenu();
            menu.AddItem(
                new GUIContent("Reset All", k_ResetAllTooltip),
                false,
                ConfirmAndResetAll);

            if (UserSettings.IsDeveloperModeEnabled())
            {
                menu.AddSeparator(string.Empty);
                menu.AddItem(
                    new GUIContent("Show Project Settings"),
                    UserSettings.showProjectScopeInDevMode,
                    () => UserSettings.showProjectScopeInDevMode = !UserSettings.showProjectScopeInDevMode);
                menu.AddItem(
                    new GUIContent("Show User Settings"),
                    UserSettings.showUserScopeInDevMode,
                    () => UserSettings.showUserScopeInDevMode = !UserSettings.showUserScopeInDevMode);
                menu.AddItem(
                    new GUIContent("Show Hidden & Unlisted Settings"),
                    UserSettings.showHiddenInDevMode,
                    () => UserSettings.showHiddenInDevMode = !UserSettings.showHiddenInDevMode);
            }

            menu.ShowAsContext();
        }

        void ConfirmAndResetAll()
        {
            if (EditorUtility.DisplayDialog(
                "Reset All Settings",
                "Are you sure you want to reset all settings in this category to their default values?",
                "Reset",
                "Cancel"))
            {
                UserSettings.ResetAll(m_Settings, m_Discovery);
            }
        }
    }
}
