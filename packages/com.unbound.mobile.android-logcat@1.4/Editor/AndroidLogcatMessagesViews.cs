// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal partial class AndroidLogcatConsoleWindow
    {
        private static readonly string[] kColumnNames =
        {
            "",
            "Time",
            "Pid",
            "Tid",
            "Priority",
            "Tag",
            "Message"
        };

        private const float kColumnHeaderHeight = 20f;
        private const float kMinColumnWidth = 24f;
        private const float kColumnSplitterWidth = 5f;

        private Vector2 m_MessagesScroll;
        private int m_LastClickedRow = -1;

        private void DrawMessagesView(Rect area)
        {
            var settings = m_Runtime.Settings;
            var columns = settings.ColumnData;
            EnsureColumnLabels(columns);

            var headerRect = new Rect(area.x, area.y, area.width, kColumnHeaderHeight);
            DrawColumnHeaders(headerRect, columns);

            var bodyRect = new Rect(area.x, headerRect.yMax, area.width, Mathf.Max(0f, area.height - kColumnHeaderHeight));
            DrawEntriesList(bodyRect, settings, columns);
        }

        private static void EnsureColumnLabels(ColumnData[] columns)
        {
            for (int i = 0; i < columns.Length && i < kColumnNames.Length; i++)
            {
                if (columns[i].content == null)
                    columns[i].content = new GUIContent(kColumnNames[i]);
            }
        }

        private void DrawColumnHeaders(Rect headerRect, ColumnData[] columns)
        {
            var evt = Event.current;
            float x = headerRect.x - m_MessagesScroll.x;

            for (int i = 0; i < columns.Length; i++)
            {
                var col = columns[i];
                if (!col.enabled)
                    continue;

                bool isMessageCol = i == (int)Column.Message;
                float colWidth = isMessageCol
                    ? Mathf.Max(160f, headerRect.xMax - x)
                    : Mathf.Max(kMinColumnWidth, col.width);

                var colRect = new Rect(x, headerRect.y, colWidth, headerRect.height);
                col.itemSize = colRect;

                if (GUI.Button(colRect, col.content, AndroidLogcatStyles.ColumnHeaderStyle) && evt.button == 1)
                {
                    ShowColumnsContextMenu(columns);
                }

                if (!isMessageCol)
                {
                    var splitRect = new Rect(colRect.xMax - kColumnSplitterWidth * 0.5f, headerRect.y, kColumnSplitterWidth, headerRect.height);
                    EditorGUIUtility.AddCursorRect(splitRect, MouseCursor.ResizeHorizontal);

                    if (evt.type == EventType.MouseDown && evt.button == 0 && splitRect.Contains(evt.mousePosition))
                    {
                        col.splitterDragging = true;
                        col.splitterDragStartMouseValue = evt.mousePosition.x;
                        col.splitterDragStartWidthValue = col.width;
                        evt.Use();
                    }
                    else if (evt.type == EventType.MouseDrag && col.splitterDragging)
                    {
                        col.width = Mathf.Max(kMinColumnWidth, col.splitterDragStartWidthValue + (evt.mousePosition.x - col.splitterDragStartMouseValue));
                        evt.Use();
                        Repaint();
                    }
                    else if (evt.type == EventType.MouseUp && col.splitterDragging)
                    {
                        col.splitterDragging = false;
                        evt.Use();
                    }
                }

                x += colWidth;
            }

            if (evt.type == EventType.ContextClick && headerRect.Contains(evt.mousePosition))
            {
                ShowColumnsContextMenu(columns);
                evt.Use();
            }
        }

        private void ShowColumnsContextMenu(ColumnData[] columns)
        {
            var menu = new GenericMenu();
            for (int i = 0; i < columns.Length && i < kColumnNames.Length; i++)
            {
                if (i == (int)Column.Message)
                    continue;

                int idx = i;
                var label = string.IsNullOrEmpty(kColumnNames[i]) ? "Icon" : kColumnNames[i];
                menu.AddItem(new GUIContent(label), columns[i].enabled, () =>
                {
                    columns[idx].enabled = !columns[idx].enabled;
                    m_Runtime.Settings.NotifyChanged();
                    Repaint();
                });
            }
            menu.ShowAsContext();
        }

        private void DrawEntriesList(Rect bodyRect, AndroidLogcatSettings settings, ColumnData[] columns)
        {
            var style = AndroidLogcatStyles.GetMessageStyle(settings);
            float rowHeight = Mathf.Max(16f, settings.MessageFontSize + 6f);
            var entries = m_Logcat != null ? m_Logcat.FilteredEntries : null;
            int totalRows = entries != null ? entries.Count : 0;

            float fixedColumnsWidth = 0f;
            for (int i = 0; i < columns.Length; i++)
            {
                if (columns[i].enabled && i != (int)Column.Message)
                    fixedColumnsWidth += Mathf.Max(kMinColumnWidth, columns[i].width);
            }

            float contentWidth = Mathf.Max(bodyRect.width - 16f, fixedColumnsWidth + 600f);
            float contentHeight = Math.Max(bodyRect.height, totalRows * rowHeight);

            if (m_NeedsScrollToEnd && totalRows > 0)
            {
                m_MessagesScroll.y = Mathf.Max(0f, contentHeight - bodyRect.height);
                m_NeedsScrollToEnd = false;
            }

            var prevScrollY = m_MessagesScroll.y;
            m_MessagesScroll = GUI.BeginScrollView(bodyRect, m_MessagesScroll, new Rect(0f, 0f, contentWidth, contentHeight));

            // In Auto mode, scrolling upward disables sticking until scrolled back to bottom.
            if (m_Runtime.UserSettings.AutoScroll == AutoScroll.Auto && m_MessagesScroll.y < prevScrollY - rowHeight)
            {
                m_Runtime.UserSettings.AutoScroll = AutoScroll.Disabled;
            }

            int firstRow = Math.Max(0, (int)(m_MessagesScroll.y / rowHeight));
            int visibleRows = (int)(bodyRect.height / rowHeight) + 2;
            int lastRow = Math.Min(totalRows, firstRow + visibleRows);

            var evt = Event.current;
            var prevContentColor = GUI.contentColor;

            for (int r = firstRow; r < lastRow; r++)
            {
                var entry = entries[r];
                var rowRect = new Rect(0f, r * rowHeight, contentWidth, rowHeight);

                if (evt.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(rowRect, AndroidLogcatStyles.GetAlternatingRowColor(r, entry.Selected));
                }

                if (evt.type == EventType.MouseDown && rowRect.Contains(evt.mousePosition))
                {
                    HandleRowMouseDown(evt, entries, r);
                }

                GUI.contentColor = settings.GetMessageColor(entry.priority);
                float x = 0f;
                for (int c = 0; c < columns.Length; c++)
                {
                    var col = columns[c];
                    if (!col.enabled)
                        continue;

                    bool isMessage = c == (int)Column.Message;
                    float w = isMessage ? Mathf.Max(160f, contentWidth - x) : Mathf.Max(kMinColumnWidth, col.width);
                    var cellRect = new Rect(x, rowRect.y, w, rowHeight);

                    if (evt.type == EventType.Repaint)
                    {
                        var text = GetColumnCellText(entry, (Column)c);
                        GUI.Label(cellRect, text, style);
                    }

                    x += w;
                }
            }

            GUI.contentColor = prevContentColor;
            GUI.EndScrollView();

            HandleMessagesKeyboardShortcuts(evt, entries);
        }

        private static string GetColumnCellText(LogcatEntry entry, Column col)
        {
            switch (col)
            {
                case Column.Icon:
                    switch (entry.priority)
                    {
                        case Priority.Warn: return "!";
                        case Priority.Error:
                        case Priority.Fatal: return "×";
                        default: return "·";
                    }
                case Column.Time:
                    return entry.dateTime.ToString(LogcatEntry.TimeFormat, CultureInfo.InvariantCulture);
                case Column.Pid:
                    return entry.processId.ToString(CultureInfo.InvariantCulture);
                case Column.Tid:
                    return entry.threadId.ToString(CultureInfo.InvariantCulture);
                case Column.Priority:
                    return entry.priority.ToString();
                case Column.Tag:
                    return entry.tag;
                case Column.Message:
                    return entry.message;
                default:
                    return string.Empty;
            }
        }

        private void HandleRowMouseDown(Event evt, System.Collections.Generic.IReadOnlyList<LogcatEntry> entries, int rowIndex)
        {
            if (evt.button == 0)
            {
                if (evt.shift && m_LastClickedRow >= 0 && m_LastClickedRow < entries.Count)
                {
                    int start = Math.Min(m_LastClickedRow, rowIndex);
                    int end = Math.Max(m_LastClickedRow, rowIndex);
                    if (!evt.control && !evt.command)
                        m_Logcat.ClearSelectedEntries();
                    for (int i = start; i <= end; i++)
                        entries[i].Selected = true;
                }
                else if (evt.control || evt.command)
                {
                    entries[rowIndex].Selected = !entries[rowIndex].Selected;
                    m_LastClickedRow = rowIndex;
                }
                else
                {
                    m_Logcat.ClearSelectedEntries();
                    entries[rowIndex].Selected = true;
                    m_LastClickedRow = rowIndex;
                }

                evt.Use();
                Repaint();
            }
            else if (evt.button == 1)
            {
                if (!entries[rowIndex].Selected)
                {
                    m_Logcat.ClearSelectedEntries();
                    entries[rowIndex].Selected = true;
                    m_LastClickedRow = rowIndex;
                }

                ShowEntryContextMenu(entries[rowIndex]);
                evt.Use();
            }
        }

        private void HandleMessagesKeyboardShortcuts(Event evt, System.Collections.Generic.IReadOnlyList<LogcatEntry> entries)
        {
            if (m_Logcat == null || entries == null || evt.type != EventType.KeyDown)
                return;

            if ((evt.control || evt.command) && evt.keyCode == KeyCode.A)
            {
                m_Logcat.SelectAllFilteredEntries();
                evt.Use();
                Repaint();
            }
            else if ((evt.control || evt.command) && evt.keyCode == KeyCode.C)
            {
                CopySelectedEntriesToClipboard();
                evt.Use();
            }
        }

        private void ShowEntryContextMenu(LogcatEntry clickedEntry)
        {
            var menu = new AndroidContextMenu<string>();
            menu.Add("Copy", "copy");
            menu.Add("Select All", "select_all");
            menu.AddSeparator();
            menu.Add("Open in Stacktrace Utility", "stacktrace");
            if (clickedEntry != null && !string.IsNullOrEmpty(clickedEntry.tag))
                menu.Add($"Add Tag '{clickedEntry.tag}'", "add_tag");

            menu.Show(action =>
            {
                switch (action)
                {
                    case "copy":
                        CopySelectedEntriesToClipboard();
                        break;
                    case "select_all":
                        m_Logcat?.SelectAllFilteredEntries();
                        Repaint();
                        break;
                    case "stacktrace":
                        var selectedText = BuildSelectedEntriesText();
                        AndroidLogcatStacktraceWindow.ShowWindow(m_Runtime, selectedText);
                        break;
                    case "add_tag":
                        if (clickedEntry != null && !string.IsNullOrEmpty(clickedEntry.tag))
                            m_Runtime.UserSettings.Tags.Add(clickedEntry.tag, isSelected: true);
                        break;
                }
            });
        }

        private void CopySelectedEntriesToClipboard()
        {
            var text = BuildSelectedEntriesText();
            if (!string.IsNullOrEmpty(text))
                EditorGUIUtility.systemCopyBuffer = text;
        }

        private string BuildSelectedEntriesText()
        {
            if (m_Logcat == null)
                return string.Empty;

            var selected = m_Logcat.GetSelectedFilteredEntries(out _, out _);
            if (selected.Count == 0)
                return string.Empty;

            var sb = new StringBuilder(selected.Count * 96);
            for (int i = 0; i < selected.Count; i++)
            {
                if (i > 0)
                    sb.AppendLine();
                sb.Append(selected[i].ToString());
            }

            return sb.ToString();
        }
    }
}
