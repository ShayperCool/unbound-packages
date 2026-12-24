// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatReordableListWithReset : AndroidLogcatReordableList
    {
        private readonly Func<List<ReordableListItem>> m_ResetFactory;

        internal AndroidLogcatReordableListWithReset(
            List<ReordableListItem> items,
            string headerTitle,
            Func<List<ReordableListItem>> resetFactory,
            Action onChanged = null)
            : base(items, headerTitle, onChanged)
        {
            m_ResetFactory = resetFactory;
        }

        protected override void DrawHeader(Rect rect)
        {
            const float resetBtnWidth = 60f;
            var labelRect = new Rect(rect.x, rect.y, Mathf.Max(40f, rect.width - resetBtnWidth - 4f), rect.height);
            var btnRect = new Rect(rect.xMax - resetBtnWidth, rect.y + 1f, resetBtnWidth, rect.height - 2f);

            EditorGUI.LabelField(labelRect, m_HeaderTitle);
            if (m_ResetFactory != null && GUI.Button(btnRect, "Reset", EditorStyles.miniButton))
            {
                var defaults = m_ResetFactory();
                m_Items.Clear();
                if (defaults != null)
                    m_Items.AddRange(defaults);
                m_OnChanged?.Invoke();
            }
        }
    }
}
