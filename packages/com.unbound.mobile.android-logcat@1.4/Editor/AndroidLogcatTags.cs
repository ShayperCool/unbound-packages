// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal enum AndroidLogcatTagType
    {
        AllTags = 0,
        NoFilter = 1,
        TagControl = 3,
        FirstValidTag = 5
    }

    [Serializable]
    internal class AndroidLogcatTags
    {
        [SerializeField]
        private List<TagInformation> m_Entries;

        internal event Action TagSelectionChanged;

        internal IReadOnlyList<TagInformation> Entries
        {
            get
            {
                EnsureDefaults();
                return m_Entries;
            }
        }

        internal AndroidLogcatTags()
        {
            ResetToDefaults();
        }

        private void EnsureDefaults()
        {
            if (m_Entries == null || m_Entries.Count < (int)AndroidLogcatTagType.FirstValidTag)
                ResetToDefaults();
        }

        internal void ResetToDefaults()
        {
            m_Entries = new List<TagInformation>
            {
                new TagInformation("Filter by all listed tags", false),
                new TagInformation("No Filter", true),
                new TagInformation(string.Empty, false),
                new TagInformation("Tag Control...", false),
                new TagInformation(string.Empty, false),
                new TagInformation("Unity", false),
                new TagInformation("CRASH", false)
            };
        }

        internal bool Add(string tag, bool isSelected = false)
        {
            EnsureDefaults();
            if (string.IsNullOrEmpty(tag))
                return false;

            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
            {
                if (string.Equals(m_Entries[i].Name, tag, StringComparison.Ordinal))
                    return false;
            }

            m_Entries.Add(new TagInformation(tag, false));
            if (isSelected)
            {
                TagSelected(null, null, m_Entries.Count - 1);
            }

            return true;
        }

        internal bool Remove(string tag)
        {
            EnsureDefaults();
            if (string.IsNullOrEmpty(tag))
                return false;

            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
            {
                if (string.Equals(m_Entries[i].Name, tag, StringComparison.Ordinal))
                    return Remove(i);
            }

            return false;
        }

        internal bool Remove(int tagIndex)
        {
            EnsureDefaults();
            if (tagIndex < (int)AndroidLogcatTagType.FirstValidTag || tagIndex >= m_Entries.Count)
                return false;

            bool wasSelected = m_Entries[tagIndex].Selected;
            if (wasSelected)
            {
                TagSelected(null, null, tagIndex);
            }

            m_Entries.RemoveAt(tagIndex);
            return true;
        }

        internal string[] GetSelectedTags(bool skipNoFilterIndex = false)
        {
            EnsureDefaults();
            if (!skipNoFilterIndex && m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected)
                return null;

            int count = 0;
            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
            {
                if (m_Entries[i].Selected)
                    count++;
            }

            if (count == 0)
                return Array.Empty<string>();

            var selected = new string[count];
            int idx = 0;
            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
            {
                if (m_Entries[i].Selected)
                    selected[idx++] = m_Entries[i].Name;
            }

            return selected;
        }

        internal void TagSelected(object userData, string[] options, int selectedIndex)
        {
            EnsureDefaults();
            if (selectedIndex < 0 || selectedIndex >= m_Entries.Count)
                return;

            if (selectedIndex == (int)AndroidLogcatTagType.AllTags)
            {
                m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected = false;
                for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
                    m_Entries[i].Selected = true;

                if (GetSelectedTags(true).Length == 0)
                    m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected = true;

                TagSelectionChanged?.Invoke();
                return;
            }

            if (selectedIndex == (int)AndroidLogcatTagType.NoFilter)
            {
                bool selectNoFilter = !m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected;
                m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected = selectNoFilter;
                for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
                    m_Entries[i].Selected = !selectNoFilter;

                if (GetSelectedTags(true).Length == 0)
                    m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected = true;

                TagSelectionChanged?.Invoke();
                return;
            }

            if (selectedIndex == (int)AndroidLogcatTagType.TagControl)
            {
                var rect = userData is Rect r ? r : new Rect(0, 0, 220, 20);
                PopupWindow.Show(rect, new AndroidLogcatTagListPopup(this));
                return;
            }

            if (selectedIndex >= (int)AndroidLogcatTagType.FirstValidTag)
            {
                m_Entries[selectedIndex].Selected = !m_Entries[selectedIndex].Selected;
                m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected = GetSelectedTags(true).Length == 0;
                TagSelectionChanged?.Invoke();
            }
        }

        internal void ShowPopupMenu(Rect activatorRect)
        {
            EnsureDefaults();
            var menu = new GenericMenu();
            for (int i = 0; i < m_Entries.Count; i++)
            {
                var entry = m_Entries[i];
                if (string.IsNullOrEmpty(entry.Name))
                {
                    menu.AddSeparator(string.Empty);
                    continue;
                }

                int index = i;
                var displayName = AndroidLogcatUtilities.FixSlashesForIMGUI(entry.Name);
                menu.AddItem(new GUIContent(displayName), entry.Selected, () => TagSelected(activatorRect, null, index));
            }

            menu.DropDown(activatorRect);
        }

        public override string ToString()
        {
            EnsureDefaults();
            if (m_Entries[(int)AndroidLogcatTagType.NoFilter].Selected)
                return string.Empty;

            var sb = new StringBuilder();
            int shown = 0;
            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < m_Entries.Count; i++)
            {
                if (!m_Entries[i].Selected)
                    continue;

                if (shown > 0)
                    sb.Append(", ");

                if (shown == 3)
                {
                    sb.Append("...");
                    break;
                }

                sb.Append(m_Entries[i].Name);
                shown++;
            }

            return sb.ToString();
        }
    }

    internal class AndroidLogcatTagListPopup : PopupWindowContent
    {
        private readonly AndroidLogcatTags m_Tags;
        private string m_NewTagName = string.Empty;
        private Vector2 m_ScrollPos;

        internal AndroidLogcatTagListPopup(AndroidLogcatTags tags)
        {
            m_Tags = tags ?? throw new ArgumentNullException(nameof(tags));
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(280f, 300f);
        }

        public override void OnGUI(Rect rect)
        {
            GUILayout.Label("Manage Logcat Tags", EditorStyles.boldLabel);
            GUILayout.BeginHorizontal();
            m_NewTagName = EditorGUILayout.TextField(m_NewTagName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(m_NewTagName)))
            {
                if (GUILayout.Button("Add", GUILayout.Width(50f)))
                {
                    if (m_Tags.Add(m_NewTagName.Trim(), isSelected: true))
                        m_NewTagName = string.Empty;
                }
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);

            m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);
            int removeIndex = -1;
            var entries = m_Tags.Entries;
            for (int i = (int)AndroidLogcatTagType.FirstValidTag; i < entries.Count; i++)
            {
                var entry = entries[i];
                GUILayout.BeginHorizontal();
                bool nextSelected = EditorGUILayout.ToggleLeft(entry.Name, entry.Selected);
                if (nextSelected != entry.Selected)
                    m_Tags.TagSelected(null, null, i);

                if (GUILayout.Button("-", GUILayout.Width(24f)))
                    removeIndex = i;
                GUILayout.EndHorizontal();
            }

            if (removeIndex >= 0)
                m_Tags.Remove(removeIndex);

            EditorGUILayout.EndScrollView();
        }
    }
}
