// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder.Timeline
{
    internal class RecorderSelector
    {
        private readonly List<RecorderInfo> m_Recorders = new List<RecorderInfo>();
        private readonly List<GUIContent> m_Labels = new List<GUIContent>();

        public RecorderSelector()
        {
            foreach (var info in RecordersInventory.BuiltInRecorderInfos)
            {
                m_Recorders.Add(info);
                m_Labels.Add(new GUIContent(info.displayName));
            }
        }

        public Type OnGui(Type currentSettingsType)
        {
            if (m_Recorders.Count == 0)
                return currentSettingsType;

            int currentIndex = 0;
            for (int i = 0; i < m_Recorders.Count; i++)
            {
                if (m_Recorders[i].settingsType == currentSettingsType)
                {
                    currentIndex = i;
                    break;
                }
            }

            int selected = EditorGUILayout.Popup(new GUIContent("Selected Recorder"), currentIndex, m_Labels.ToArray());
            if (selected >= 0 && selected < m_Recorders.Count)
                return m_Recorders[selected].settingsType;
            return currentSettingsType;
        }
    }
}
