// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.GUI
{
    [Serializable]
    internal class TestRunnerResult
    {
        public enum ResultStatus
        {
            NotRun = 0,
            Passed = 1,
            Failed = 2,
            Inconclusive = 3,
            Skipped = 4
        }

        public string id;
        public string uniqueId;
        public string name;
        public string fullName;
        public ResultStatus resultStatus;
        public float duration;
        public string messages;
        public string output;
        public string stacktrace;
        public bool notRunnable;
        public bool ignoredOrSkipped;
        public string description;
        public bool isSuite;
        public List<string> categories = new List<string>();
        public string parentId;
        public string parentUniqueId;

        [NonSerialized]
        public bool notOutdated;

        public static TestRunnerResult FromResultAdaptor(ITestResultAdaptor adaptor)
        {
            var r = new TestRunnerResult
            {
                id = adaptor.Test?.Id,
                uniqueId = adaptor.Test?.UniqueName,
                name = adaptor.Name,
                fullName = adaptor.FullName,
                duration = (float)adaptor.Duration,
                messages = adaptor.Message,
                output = adaptor.Output,
                stacktrace = adaptor.StackTrace,
                notRunnable = adaptor.Test != null && adaptor.Test.RunState == RunState.NotRunnable,
                ignoredOrSkipped = adaptor.TestStatus == TestStatus.Skipped,
                description = adaptor.Test?.Description,
                isSuite = adaptor.Test != null && adaptor.Test.IsSuite,
                parentId = adaptor.Test?.ParentId,
                parentUniqueId = adaptor.Test?.ParentUniqueName,
                notOutdated = true
            };

            if (adaptor.Test?.Categories != null)
                r.categories.AddRange(adaptor.Test.Categories);

            switch (adaptor.TestStatus)
            {
                case TestStatus.Passed: r.resultStatus = ResultStatus.Passed; break;
                case TestStatus.Failed: r.resultStatus = ResultStatus.Failed; break;
                case TestStatus.Skipped: r.resultStatus = ResultStatus.Skipped; break;
                default: r.resultStatus = ResultStatus.Inconclusive; break;
            }
            return r;
        }
    }

    [Serializable]
    internal class TestRunnerUIFilter
    {
        [SerializeField]
        public bool PassedHidden;

        [SerializeField]
        public bool FailedHidden;

        [SerializeField]
        public bool NotRunHidden;

        [SerializeField]
        private string m_SearchString = string.Empty;

        [SerializeField]
        public string[] selectedCategories = Array.Empty<string>();

        public string[] availableCategories = Array.Empty<string>();

        [NonSerialized]
        public Action RebuildTestList;

        [NonSerialized]
        public Action UpdateTestTreeRoots;

        [NonSerialized]
        public Action<string> SearchStringChanged;

        [NonSerialized]
        public Action SearchStringCleared;

        public string SearchString
        {
            get => m_SearchString;
            set
            {
                if (m_SearchString == value)
                    return;
                m_SearchString = value ?? string.Empty;
                if (string.IsNullOrEmpty(m_SearchString))
                    SearchStringCleared?.Invoke();
                else
                    SearchStringChanged?.Invoke(m_SearchString);
            }
        }

        public bool Matches(TestRunnerResult item)
        {
            if (item == null)
                return false;

            if (PassedHidden && item.resultStatus == TestRunnerResult.ResultStatus.Passed)
                return false;
            if (FailedHidden && item.resultStatus == TestRunnerResult.ResultStatus.Failed)
                return false;
            if (NotRunHidden && item.resultStatus == TestRunnerResult.ResultStatus.NotRun)
                return false;

            if (!string.IsNullOrEmpty(m_SearchString))
            {
                if (item.fullName == null || item.fullName.IndexOf(m_SearchString, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            if (selectedCategories != null && selectedCategories.Length > 0)
            {
                bool matchedCategory = false;
                if (item.categories != null && item.categories.Count > 0)
                {
                    for (int i = 0; i < selectedCategories.Length && !matchedCategory; i++)
                    {
                        var sel = selectedCategories[i];
                        if (string.IsNullOrEmpty(sel))
                            continue;
                        for (int j = 0; j < item.categories.Count; j++)
                        {
                            if (string.Equals(item.categories[j], sel, StringComparison.OrdinalIgnoreCase))
                            {
                                matchedCategory = true;
                                break;
                            }
                        }
                    }
                }
                if (!matchedCategory)
                    return false;
            }

            return true;
        }
    }

    [Serializable]
    internal class UITestRunnerFilter
    {
        public string[] assemblyNames;
        public string[] groupNames;
        public string[] categoryNames;
        public string[] testNames;
        public bool synchronousOnly;
    }

    [Serializable]
    internal class TestListGUI
    {
        [SerializeField]
        private TestRunnerWindow m_Window;

        [SerializeField]
        public TestRunProgress runProgress = new TestRunProgress();

        [SerializeField]
        private List<TestRunnerResult> m_NewResultList = new List<TestRunnerResult>();

        [SerializeField]
        private string m_ResultText = string.Empty;

        [SerializeField]
        private string m_ResultStacktrace = string.Empty;

        [SerializeField]
        private TestRunnerUIFilter m_TestRunnerUIFilter = new TestRunnerUIFilter();

        [SerializeField]
        private int m_SelectedOption = -1;

        private Vector2 m_ListScroll;
        private Vector2 m_DetailScroll;
        [NonSerialized]
        private Dictionary<string, int> m_ResultIndexByUniqueId;

        private void EnsureIndex()
        {
            if (m_ResultIndexByUniqueId != null && m_ResultIndexByUniqueId.Count == m_NewResultList.Count)
                return;

            m_ResultIndexByUniqueId = new Dictionary<string, int>(m_NewResultList.Count, StringComparer.Ordinal);
            for (int i = 0; i < m_NewResultList.Count; i++)
            {
                var uid = m_NewResultList[i]?.uniqueId;
                if (!string.IsNullOrEmpty(uid))
                    m_ResultIndexByUniqueId[uid] = i;
            }
        }

        public TestListGUI()
        {
        }

        public TestListGUI(TestRunnerWindow window)
        {
            m_Window = window;
        }

        internal TestMode TestMode { get; set; } = TestMode.EditMode;
        internal List<TestRunnerResult> Results => m_NewResultList;

        internal void PopulateFromTestTree(ITestAdaptor root)
        {
            m_NewResultList.Clear();
            m_ResultIndexByUniqueId?.Clear();
            CollectAdaptors(root);
            EnsureIndex();
            m_Window?.Repaint();
        }

        private void CollectAdaptors(ITestAdaptor node)
        {
            if (node == null)
                return;

            if (!node.IsSuite)
            {
                var r = new TestRunnerResult
                {
                    id = node.Id,
                    uniqueId = node.UniqueName,
                    name = node.Name,
                    fullName = node.FullName,
                    resultStatus = TestRunnerResult.ResultStatus.NotRun,
                    notRunnable = node.RunState == RunState.NotRunnable,
                    ignoredOrSkipped = node.RunState == RunState.Ignored || node.RunState == RunState.Skipped,
                    description = node.Description,
                    isSuite = false,
                    parentId = node.ParentId,
                    parentUniqueId = node.ParentUniqueName
                };
                if (node.Categories != null)
                    r.categories.AddRange(node.Categories);
                m_NewResultList.Add(r);
            }

            if (node.HasChildren && node.Children != null)
            {
                foreach (var child in node.Children)
                    CollectAdaptors(child);
            }
        }

        internal void UpdateResult(ITestResultAdaptor result)
        {
            if (result == null || result.Test == null || result.Test.IsSuite)
                return;

            var updated = TestRunnerResult.FromResultAdaptor(result);
            EnsureIndex();
            if (!string.IsNullOrEmpty(updated.uniqueId) && m_ResultIndexByUniqueId.TryGetValue(updated.uniqueId, out int existingIdx))
            {
                m_NewResultList[existingIdx] = updated;
                if (existingIdx == m_SelectedOption)
                {
                    m_ResultText = updated.messages ?? updated.output ?? string.Empty;
                    m_ResultStacktrace = updated.stacktrace ?? string.Empty;
                }
                m_Window?.Repaint();
                return;
            }

            int newIdx = m_NewResultList.Count;
            m_NewResultList.Add(updated);
            if (!string.IsNullOrEmpty(updated.uniqueId))
                m_ResultIndexByUniqueId[updated.uniqueId] = newIdx;
            m_Window?.Repaint();
        }

        internal void RenderGUI(Action onRunAll, Action<string> onRunSelected)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Run All", GUILayout.Width(90)))
                onRunAll?.Invoke();

            bool hasSelection = m_SelectedOption >= 0 && m_SelectedOption < m_NewResultList.Count;
            UnityEngine.GUI.enabled = hasSelection;
            if (GUILayout.Button("Run Selected", GUILayout.Width(100)) && hasSelection)
                onRunSelected?.Invoke(m_NewResultList[m_SelectedOption].fullName);
            UnityEngine.GUI.enabled = true;

            GUILayout.FlexibleSpace();
            m_TestRunnerUIFilter.SearchString = EditorGUILayout.TextField(m_TestRunnerUIFilter.SearchString ?? string.Empty, GUILayout.Width(180));
            m_TestRunnerUIFilter.PassedHidden = !GUILayout.Toggle(!m_TestRunnerUIFilter.PassedHidden, "Passed", GUILayout.Width(65));
            m_TestRunnerUIFilter.FailedHidden = !GUILayout.Toggle(!m_TestRunnerUIFilter.FailedHidden, "Failed", GUILayout.Width(60));
            m_TestRunnerUIFilter.NotRunHidden = !GUILayout.Toggle(!m_TestRunnerUIFilter.NotRunHidden, "Not Run", GUILayout.Width(70));
            GUILayout.EndHorizontal();

            m_ListScroll = GUILayout.BeginScrollView(m_ListScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < m_NewResultList.Count; i++)
            {
                var item = m_NewResultList[i];
                if (!m_TestRunnerUIFilter.Matches(item))
                    continue;

                string badge = item.resultStatus == TestRunnerResult.ResultStatus.Passed ? "[PASS] "
                    : item.resultStatus == TestRunnerResult.ResultStatus.Failed ? "[FAIL] "
                    : item.resultStatus == TestRunnerResult.ResultStatus.Skipped ? "[SKIP] "
                    : "[ -- ] ";

                if (GUILayout.Button(badge + item.fullName, EditorStyles.label))
                {
                    m_SelectedOption = i;
                    m_ResultText = string.IsNullOrEmpty(item.messages) ? (item.output ?? string.Empty) : item.messages;
                    m_ResultStacktrace = item.stacktrace ?? string.Empty;
                }
            }
            GUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(m_ResultText) || !string.IsNullOrEmpty(m_ResultStacktrace))
            {
                m_DetailScroll = GUILayout.BeginScrollView(m_DetailScroll, GUILayout.Height(100));
                if (!string.IsNullOrEmpty(m_ResultText))
                    GUILayout.Label(m_ResultText, EditorStyles.wordWrappedLabel);
                if (!string.IsNullOrEmpty(m_ResultStacktrace))
                    GUILayout.Label(m_ResultStacktrace, EditorStyles.wordWrappedMiniLabel);
                GUILayout.EndScrollView();
            }
        }
    }
}
