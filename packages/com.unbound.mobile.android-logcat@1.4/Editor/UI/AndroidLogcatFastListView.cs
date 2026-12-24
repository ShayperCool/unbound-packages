// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatFastListView
    {
        internal sealed class Entry
        {
            internal string Value { get; }
            internal bool Selected { get; set; }

            internal Entry(string value)
            {
                Value = value ?? string.Empty;
            }
        }

        private readonly Func<GUIStyle> m_StyleFactory;
        private readonly int m_MaxEntries;
        private readonly object m_Lock = new object();
        private readonly Entry[] m_RingBuffer;
        private readonly List<Entry> m_VisibleBuffer = new List<Entry>(64);

        private int m_Head;
        private int m_Count;
        private Vector2 m_ScrollPosition;
        private GUIStyle m_CachedStyle;

        internal AndroidLogcatFastListView(Func<GUIStyle> styleFactory, int maxEntries = 10000)
        {
            m_StyleFactory = styleFactory;
            m_MaxEntries = Math.Max(1, maxEntries);
            m_RingBuffer = new Entry[m_MaxEntries];
        }

        internal IReadOnlyList<Entry> Entries
        {
            get
            {
                lock (m_Lock)
                {
                    if (m_Count == 0)
                        return Array.Empty<Entry>();

                    var snapshot = new Entry[m_Count];
                    for (int i = 0; i < m_Count; i++)
                        snapshot[i] = m_RingBuffer[(m_Head + i) % m_MaxEntries];
                    return snapshot;
                }
            }
        }

        internal int Count
        {
            get
            {
                lock (m_Lock)
                    return m_Count;
            }
        }

        internal void AddEntry(string value)
        {
            lock (m_Lock)
            {
                AddEntryUnlocked(value);
            }
        }

        internal void AddEntries(IEnumerable<string> values)
        {
            if (values == null)
                return;

            lock (m_Lock)
            {
                foreach (var value in values)
                    AddEntryUnlocked(value);
            }
        }

        internal void ClearEntries()
        {
            lock (m_Lock)
            {
                if (m_Count > 0)
                    Array.Clear(m_RingBuffer, 0, m_RingBuffer.Length);
                m_Head = 0;
                m_Count = 0;
            }
        }

        private void AddEntryUnlocked(string value)
        {
            int tail = (m_Head + m_Count) % m_MaxEntries;
            m_RingBuffer[tail] = new Entry(value);
            if (m_Count < m_MaxEntries)
            {
                m_Count++;
            }
            else
            {
                m_Head = (m_Head + 1) % m_MaxEntries;
            }
        }

        internal void OnGUI(Rect viewRect)
        {
            if (m_CachedStyle == null)
                m_CachedStyle = m_StyleFactory != null ? m_StyleFactory() : EditorStyles.label;

            float rowHeight = Mathf.Max(16f, m_CachedStyle.lineHeight + 4f);
            int totalCount;
            int firstVisible;
            int visibleCount;

            m_VisibleBuffer.Clear();
            lock (m_Lock)
            {
                totalCount = m_Count;
                float contentHeight = totalCount * rowHeight;
                float clampedScrollY = Mathf.Clamp(m_ScrollPosition.y, 0f, Mathf.Max(0f, contentHeight - viewRect.height));
                firstVisible = Math.Max(0, (int)(clampedScrollY / rowHeight));
                int maxVisible = (int)(viewRect.height / rowHeight) + 2;
                int lastVisible = Math.Min(totalCount, firstVisible + maxVisible);
                visibleCount = Math.Max(0, lastVisible - firstVisible);

                for (int i = firstVisible; i < lastVisible; i++)
                    m_VisibleBuffer.Add(m_RingBuffer[(m_Head + i) % m_MaxEntries]);
            }

            float fullHeight = totalCount * rowHeight;
            var contentRect = new Rect(0f, 0f, Mathf.Max(viewRect.width - 16f, 200f), Math.Max(fullHeight, viewRect.height));
            m_ScrollPosition = GUI.BeginScrollView(viewRect, m_ScrollPosition, contentRect);

            bool isRepaint = Event.current.type == EventType.Repaint;
            for (int i = 0; i < visibleCount; i++)
            {
                int rowIndex = firstVisible + i;
                var rowRect = new Rect(0f, rowIndex * rowHeight, contentRect.width, rowHeight);
                if (isRepaint && (rowIndex & 1) == 1)
                    EditorGUI.DrawRect(rowRect, new Color(0f, 0f, 0f, 0.06f));
                GUI.Label(rowRect, m_VisibleBuffer[i].Value, m_CachedStyle);
            }

            m_VisibleBuffer.Clear();
            GUI.EndScrollView();
        }
    }
}
