// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// IMGUI helpers for searchable settings controls, scope filtering, indentation, and context-menu resets.
    /// </summary>
    public static class SettingsGUILayout
    {
        const int k_IndentPadding = 16;
        const float k_LabelWidthAdjustment = k_IndentPadding - 4f;

        static GUIStyle s_IndentedStyle;
        static readonly GUIContent s_TempContent = new GUIContent();
        static HashSet<string> s_CapturedKeywords;

        static GUIStyle IndentedStyle
        {
            get
            {
                if (s_IndentedStyle == null)
                {
                    s_IndentedStyle = new GUIStyle
                    {
                        padding = new RectOffset(k_IndentPadding, 0, 0, 0)
                    };
                }

                return s_IndentedStyle;
            }
        }

        /// <summary>
        /// Disposable vertical IMGUI group that indents its contents by 16 px and adjusts <see cref="EditorGUIUtility.labelWidth"/>.
        /// </summary>
        public class IndentedGroup : IDisposable
        {
            bool m_Disposed;

            public IndentedGroup()
            {
                BeginGroup();
            }

            public IndentedGroup(string label)
            {
                GUILayout.Label(label ?? string.Empty);
                BeginGroup();
            }

            void BeginGroup()
            {
                EditorGUIUtility.labelWidth -= k_LabelWidthAdjustment;
                GUILayout.BeginVertical(IndentedStyle);
            }

            public void Dispose()
            {
                if (m_Disposed)
                    return;

                m_Disposed = true;
                GUILayout.EndVertical();
                EditorGUIUtility.labelWidth += k_LabelWidthAdjustment;
            }
        }

        internal static void BeginKeywordCapture(HashSet<string> target)
        {
            s_CapturedKeywords = target;
        }

        internal static void EndKeywordCapture()
        {
            s_CapturedKeywords = null;
        }

        internal static bool MatchesSearch(string labelText, string searchContext)
        {
            if (s_CapturedKeywords != null)
            {
                UserSettings.AddKeywordsFromText(labelText, s_CapturedKeywords);
                return false;
            }

            if (string.IsNullOrWhiteSpace(searchContext))
                return true;

            if (string.IsNullOrEmpty(labelText))
                return false;

            ReadOnlySpan<char> haystack = labelText.AsSpan();
            ReadOnlySpan<char> query = searchContext.AsSpan();

            int i = 0;
            int len = query.Length;
            while (i < len)
            {
                while (i < len && query[i] == ' ')
                    i++;

                int start = i;
                while (i < len && query[i] != ' ')
                    i++;

                if (i > start)
                {
                    ReadOnlySpan<char> token = query.Slice(start, i - start);
                    if (haystack.IndexOf(token, StringComparison.InvariantCultureIgnoreCase) >= 0)
                        return true;
                }
            }

            return false;
        }

        static GUIContent TempContent(string text)
        {
            s_TempContent.text = text;
            s_TempContent.image = null;
            s_TempContent.tooltip = string.Empty;
            return s_TempContent;
        }

        static bool ShouldDrawSetting(IUserSetting setting, string labelText, string searchContext)
        {
            if (!MatchesSearch(labelText, searchContext))
                return false;

            return UserSettings.ShouldDisplaySetting(setting);
        }

        public static float SearchableSlider(string label, float value, float min, float max, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.Slider(TempContent(label), value, min, max);
        }

        public static float SearchableSlider(GUIContent label, float value, float min, float max, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.Slider(label, value, min, max);
        }

        public static float SearchableFloatField(string label, float value, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.FloatField(TempContent(label), value);
        }

        public static float SearchableFloatField(GUIContent label, float value, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.FloatField(label, value);
        }

        public static int SearchableIntField(string label, int value, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.IntField(TempContent(label), value);
        }

        public static int SearchableIntField(GUIContent label, int value, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.IntField(label, value);
        }

        public static bool SearchableToggle(string label, bool value, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.Toggle(TempContent(label), value);
        }

        public static bool SearchableToggle(GUIContent label, bool value, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.Toggle(label, value);
        }

        public static string SearchableTextField(string label, string value, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.TextField(TempContent(label), value);
        }

        public static string SearchableTextField(GUIContent label, string value, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.TextField(label, value);
        }

        public static Color SearchableColorField(string label, Color value, string searchContext)
        {
            if (!MatchesSearch(label, searchContext))
                return value;

            return EditorGUILayout.ColorField(TempContent(label), value);
        }

        public static Color SearchableColorField(GUIContent label, Color value, string searchContext)
        {
            if (!MatchesSearch(label != null ? label.text : null, searchContext))
                return value;

            return EditorGUILayout.ColorField(label, value);
        }

        public static float SettingsSlider(string label, UserSetting<float> value, float min, float max, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            float result = EditorGUILayout.Slider(TempContent(label), value, min, max);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static float SettingsSlider(GUIContent label, UserSetting<float> value, float min, float max, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            float result = EditorGUILayout.Slider(label, value, min, max);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static int SettingsSlider(string label, UserSetting<int> value, int min, int max, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            int result = EditorGUILayout.IntSlider(TempContent(label), value, min, max);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static int SettingsSlider(GUIContent label, UserSetting<int> value, int min, int max, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            int result = EditorGUILayout.IntSlider(label, value, min, max);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static float SettingsFloatField(string label, UserSetting<float> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            float result = EditorGUILayout.FloatField(TempContent(label), value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static float SettingsFloatField(GUIContent label, UserSetting<float> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            float result = EditorGUILayout.FloatField(label, value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static int SettingsIntField(string label, UserSetting<int> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            int result = EditorGUILayout.IntField(TempContent(label), value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static int SettingsIntField(GUIContent label, UserSetting<int> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            int result = EditorGUILayout.IntField(label, value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static bool SettingsToggle(string label, UserSetting<bool> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            bool result = EditorGUILayout.Toggle(TempContent(label), value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static bool SettingsToggle(GUIContent label, UserSetting<bool> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            bool result = EditorGUILayout.Toggle(label, value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static string SettingsTextField(string label, UserSetting<string> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            string result = EditorGUILayout.TextField(TempContent(label), value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static string SettingsTextField(GUIContent label, UserSetting<string> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            string result = EditorGUILayout.TextField(label, value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static Color SettingsColorField(string label, UserSetting<Color> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label, searchContext))
                return value;

            Color result = EditorGUILayout.ColorField(TempContent(label), value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static Color SettingsColorField(GUIContent label, UserSetting<Color> value, string searchContext)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ShouldDrawSetting(value, label != null ? label.text : null, searchContext))
                return value;

            Color result = EditorGUILayout.ColorField(label, value);
            DoResetContextMenuForLastRect(value);
            return result;
        }

        public static void DoResetContextMenuForLastRect(IUserSetting setting)
        {
            if (setting == null)
                return;

            Event evt = Event.current;
            if (evt == null || evt.type != EventType.ContextClick)
                return;

            Rect lastRect = GUILayoutUtility.GetLastRect();
            if (!lastRect.Contains(evt.mousePosition))
                return;

            var menu = new GenericMenu();
            menu.AddItem(
                new GUIContent($"Reset [{setting.scope}] {setting.key}"),
                false,
                () => setting.Reset(true));
            menu.ShowAsContext();
            evt.Use();
        }
    }
}
