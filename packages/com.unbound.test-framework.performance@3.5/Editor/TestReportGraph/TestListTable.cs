// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.PerformanceTesting.Data;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    internal class TestListTable : TreeView
    {
        internal enum SortColumn
        {
            Index = 0,
            Name = 1,
            MaxDeviation = 2,
            MaxStdDev = 3
        }

        internal sealed class TestTreeItem : TreeViewItem
        {
            public readonly int ResultIndex;
            public readonly PerformanceTestResult Result;
            public readonly bool IsGroupHeader;
            public readonly double MaxDeviation;
            public readonly double MaxStdDev;

            public TestTreeItem(int id, int depth, string displayName)
                : base(id, depth, displayName)
            {
                ResultIndex = -1;
                IsGroupHeader = true;
            }

            public TestTreeItem(
                int id,
                int depth,
                int resultIndex,
                PerformanceTestResult result,
                double maxDeviation,
                double maxStdDev)
                : base(id, depth, result != null ? result.MethodName : string.Empty)
            {
                ResultIndex = resultIndex;
                Result = result;
                IsGroupHeader = false;
                MaxDeviation = maxDeviation;
                MaxStdDev = maxStdDev;
            }
        }

        private readonly Action<PerformanceTestResult> m_OnSelectionChanged;
        private List<PerformanceTestResult> m_Results = new List<PerformanceTestResult>();
        private string m_SearchFilter = string.Empty;

        public TestListTable(
            TreeViewState state,
            MultiColumnHeader header,
            Action<PerformanceTestResult> onSelectionChanged)
            : base(state, header)
        {
            m_OnSelectionChanged = onSelectionChanged;
            rowHeight = 20f;
            showAlternatingRowBackgrounds = true;
            showBorder = true;

            if (multiColumnHeader != null)
            {
                multiColumnHeader.sortingChanged += OnSortingChanged;
                multiColumnHeader.ResizeToFit();
            }

            Reload();
        }

        public static MultiColumnHeader CreateHeader()
        {
            var columns = new[]
            {
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("#", "Execution index"),
                    headerTextAlignment = TextAlignment.Left,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 45f,
                    minWidth = 35f,
                    maxWidth = 70f,
                    autoResize = false
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Test Name", "Class and test method name"),
                    headerTextAlignment = TextAlignment.Left,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 320f,
                    minWidth = 140f,
                    autoResize = true
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Max Dev (%)", "Maximum StdDev / Median across sample groups"),
                    headerTextAlignment = TextAlignment.Right,
                    sortedAscending = false,
                    sortingArrowAlignment = TextAlignment.Left,
                    width = 100f,
                    minWidth = 80f,
                    autoResize = false
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Max StdDev", "Maximum standard deviation across sample groups"),
                    headerTextAlignment = TextAlignment.Right,
                    sortedAscending = false,
                    sortingArrowAlignment = TextAlignment.Left,
                    width = 100f,
                    minWidth = 80f,
                    autoResize = false
                }
            };

            return new MultiColumnHeader(new MultiColumnHeaderState(columns));
        }

        public void SetData(List<PerformanceTestResult> results, string searchFilter)
        {
            m_Results = results ?? new List<PerformanceTestResult>();
            m_SearchFilter = searchFilter ?? string.Empty;
            Reload();
            ExpandAll();
        }

        public void SetSearchFilter(string searchFilter)
        {
            string normalized = searchFilter ?? string.Empty;
            if (string.Equals(m_SearchFilter, normalized, StringComparison.Ordinal))
                return;

            m_SearchFilter = normalized;
            Reload();
            ExpandAll();
        }

        protected override TreeViewItem BuildRoot()
        {
            var root = new TreeViewItem(0, -1, "Root");
            var classGroups = new Dictionary<string, List<TestTreeItem>>(StringComparer.Ordinal);
            var classOrder = new List<string>();

            int nextId = 1;
            for (int i = 0; i < m_Results.Count; i++)
            {
                var res = m_Results[i];
                if (res == null)
                    continue;

                if (!MatchesFilter(res, m_SearchFilter))
                    continue;

                ComputeResultMetrics(res, out double maxDev, out double maxStdDev);
                string classKey = string.IsNullOrEmpty(res.ClassName) ? "(Global)" : res.ClassName;

                if (!classGroups.TryGetValue(classKey, out var list))
                {
                    list = new List<TestTreeItem>();
                    classGroups[classKey] = list;
                    classOrder.Add(classKey);
                }

                list.Add(new TestTreeItem(nextId++, 1, i, res, maxDev, maxStdDev));
            }

            SortColumn sortCol = SortColumn.Index;
            bool ascending = true;
            if (multiColumnHeader != null && multiColumnHeader.sortedColumnIndex >= 0)
            {
                sortCol = (SortColumn)multiColumnHeader.sortedColumnIndex;
                ascending = multiColumnHeader.IsSortedAscending(multiColumnHeader.sortedColumnIndex);
            }

            for (int c = 0; c < classOrder.Count; c++)
            {
                string className = classOrder[c];
                var children = classGroups[className];
                SortItems(children, sortCol, ascending);

                var groupItem = new TestTreeItem(nextId++, 0, className);
                for (int j = 0; j < children.Count; j++)
                    groupItem.AddChild(children[j]);

                root.AddChild(groupItem);
            }

            if (!root.hasChildren)
                root.children = new List<TreeViewItem>();

            SetupDepthsFromParentsAndChildren(root);
            return root;
        }

        protected override void RowGUI(RowGUIArgs args)
        {
            var item = args.item as TestTreeItem;
            if (item == null)
            {
                base.RowGUI(args);
                return;
            }

            if (item.IsGroupHeader)
            {
                Rect labelRect = args.rowRect;
                labelRect.x += GetContentIndent(item);
                EditorGUI.LabelField(labelRect, item.displayName, EditorStyles.boldLabel);
                return;
            }

            int visibleCount = args.GetNumVisibleColumns();
            for (int i = 0; i < visibleCount; i++)
            {
                Rect cellRect = args.GetCellRect(i);
                CenterRectUsingSingleLineHeight(ref cellRect);
                var col = (SortColumn)args.GetColumn(i);

                switch (col)
                {
                    case SortColumn.Index:
                        EditorGUI.LabelField(cellRect, (item.ResultIndex + 1).ToString(CultureInfo.InvariantCulture));
                        break;

                    case SortColumn.Name:
                        cellRect.x += GetContentIndent(item);
                        cellRect.width -= GetContentIndent(item);
                        string label = !string.IsNullOrEmpty(item.Result.MethodName)
                            ? item.Result.MethodName
                            : item.Result.Name;
                        EditorGUI.LabelField(cellRect, label);
                        break;

                    case SortColumn.MaxDeviation:
                        EditorGUI.LabelField(
                            cellRect,
                            (item.MaxDeviation * 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "%",
                            EditorStyles.label);
                        break;

                    case SortColumn.MaxStdDev:
                        EditorGUI.LabelField(
                            cellRect,
                            item.MaxStdDev.ToString("0.000", CultureInfo.InvariantCulture),
                            EditorStyles.label);
                        break;
                }
            }
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            if (selectedIds == null || selectedIds.Count == 0)
            {
                m_OnSelectionChanged?.Invoke(null);
                return;
            }

            var item = FindItem(selectedIds[0], rootItem) as TestTreeItem;
            if (item != null && !item.IsGroupHeader)
                m_OnSelectionChanged?.Invoke(item.Result);
            else
                m_OnSelectionChanged?.Invoke(null);
        }

        private void OnSortingChanged(MultiColumnHeader header)
        {
            Reload();
            ExpandAll();
        }

        private static bool MatchesFilter(PerformanceTestResult res, string filter)
        {
            if (string.IsNullOrEmpty(filter))
                return true;

            if (!string.IsNullOrEmpty(res.Name) && res.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (!string.IsNullOrEmpty(res.ClassName) && res.ClassName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (!string.IsNullOrEmpty(res.MethodName) && res.MethodName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            return false;
        }

        private static void ComputeResultMetrics(
            PerformanceTestResult res,
            out double maxDeviation,
            out double maxStdDev)
        {
            maxDeviation = 0.0;
            maxStdDev = 0.0;
            if (res.SampleGroups == null)
                return;

            for (int i = 0; i < res.SampleGroups.Count; i++)
            {
                var sg = res.SampleGroups[i];
                if (sg == null)
                    continue;

                if (sg.StandardDeviation > maxStdDev)
                    maxStdDev = sg.StandardDeviation;

                double absMedian = Math.Abs(sg.Median);
                if (absMedian > 1e-12)
                {
                    double dev = sg.StandardDeviation / absMedian;
                    if (dev > maxDeviation)
                        maxDeviation = dev;
                }
            }
        }

        private static void SortItems(List<TestTreeItem> items, SortColumn column, bool ascending)
        {
            items.Sort((a, b) =>
            {
                int cmp;
                switch (column)
                {
                    case SortColumn.Name:
                        cmp = string.Compare(a.displayName, b.displayName, StringComparison.OrdinalIgnoreCase);
                        break;
                    case SortColumn.MaxDeviation:
                        cmp = a.MaxDeviation.CompareTo(b.MaxDeviation);
                        break;
                    case SortColumn.MaxStdDev:
                        cmp = a.MaxStdDev.CompareTo(b.MaxStdDev);
                        break;
                    default:
                        cmp = a.ResultIndex.CompareTo(b.ResultIndex);
                        break;
                }
                return ascending ? cmp : -cmp;
            });
        }
    }
}
