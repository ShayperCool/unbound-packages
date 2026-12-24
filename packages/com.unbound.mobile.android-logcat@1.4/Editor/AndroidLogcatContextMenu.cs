// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidContextMenu<T>
    {
        private struct MenuItemEntry
        {
            internal string Label;
            internal bool Checked;
            internal bool Disabled;
            internal bool IsSeparator;
            internal T Data;
        }

        private readonly List<MenuItemEntry> m_Items = new List<MenuItemEntry>();

        internal void Add(string label, T data, bool isChecked = false, bool disabled = false)
        {
            m_Items.Add(new MenuItemEntry
            {
                Label = label ?? string.Empty,
                Data = data,
                Checked = isChecked,
                Disabled = disabled,
                IsSeparator = false
            });
        }

        internal void AddSeparator()
        {
            m_Items.Add(new MenuItemEntry { IsSeparator = true });
        }

        internal void Show(Action<T> onSelected)
        {
            var menu = new GenericMenu();
            for (int i = 0; i < m_Items.Count; i++)
            {
                var entry = m_Items[i];
                if (entry.IsSeparator)
                {
                    menu.AddSeparator(string.Empty);
                    continue;
                }

                var content = new GUIContent(AndroidLogcatUtilities.FixSlashesForIMGUI(entry.Label));
                if (entry.Disabled)
                {
                    menu.AddDisabledItem(content, entry.Checked);
                }
                else
                {
                    var captured = entry.Data;
                    menu.AddItem(content, entry.Checked, () => onSelected?.Invoke(captured));
                }
            }

            menu.ShowAsContext();
        }
    }
}
