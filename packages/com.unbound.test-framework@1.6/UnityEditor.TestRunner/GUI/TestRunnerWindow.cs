// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEditor.TestTools.TestRunner.GUI;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner
{
    [Serializable]
    public class TestRunnerWindow : EditorWindow, IHasCustomMenu
    {
        internal enum TestRunnerMenuLabels
        {
            PlayMode = 0,
            EditMode = 1
        }

        [SerializeField]
        private TestRunnerMenuLabels m_TestTypeToolbarIndex = TestRunnerMenuLabels.EditMode;

        [SerializeField]
        private TestListGUI[] m_TestListGUIs;

        private TestRunnerApi m_Api;
        private WindowCallbacks m_Callbacks;

        public TestRunnerWindow()
        {
        }

        [MenuItem("Window/General/Test Runner")]
        public static void ShowWindow()
        {
            var window = GetWindow<TestRunnerWindow>("Test Runner");
            window.Show();
        }

        public void AddItemsToMenu(GenericMenu menu)
        {
            if (menu == null)
                return;

            menu.AddItem(new GUIContent("Refresh Tests"), false, RefreshCurrentTestList);
            menu.AddItem(new GUIContent("Run All Tests"), false, RunAllCurrentMode);
        }

        private void OnEnable()
        {
            EnsureInitialized();
            RefreshCurrentTestList();
        }

        private void OnDisable()
        {
            if (m_Api != null && m_Callbacks != null)
            {
                m_Api.UnregisterCallbacks(m_Callbacks);
            }
            if (m_Api != null)
            {
                DestroyImmediate(m_Api);
                m_Api = null;
            }
        }

        private void EnsureInitialized()
        {
            if (m_TestListGUIs == null || m_TestListGUIs.Length != 2)
            {
                m_TestListGUIs = new[]
                {
                    new TestListGUI(this) { TestMode = TestMode.PlayMode },
                    new TestListGUI(this) { TestMode = TestMode.EditMode }
                };
            }
            else
            {
                m_TestListGUIs[0].TestMode = TestMode.PlayMode;
                m_TestListGUIs[1].TestMode = TestMode.EditMode;
            }

            if (m_Api == null)
            {
                m_Api = CreateInstance<TestRunnerApi>();
                m_Callbacks = new WindowCallbacks(this);
                m_Api.RegisterCallbacks(m_Callbacks);
            }
        }

        private TestListGUI ActiveList => m_TestListGUIs[(int)m_TestTypeToolbarIndex];

        private void RefreshCurrentTestList()
        {
            EnsureInitialized();
            var mode = m_TestTypeToolbarIndex == TestRunnerMenuLabels.PlayMode ? TestMode.PlayMode : TestMode.EditMode;
            var targetList = ActiveList;
            m_Api.RetrieveTestList(mode, root => targetList.PopulateFromTestTree(root));
        }

        private void RunAllCurrentMode()
        {
            EnsureInitialized();
            var mode = m_TestTypeToolbarIndex == TestRunnerMenuLabels.PlayMode ? TestMode.PlayMode : TestMode.EditMode;
            m_Api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
        }

        private void RunSingleTest(string fullName)
        {
            EnsureInitialized();
            var mode = m_TestTypeToolbarIndex == TestRunnerMenuLabels.PlayMode ? TestMode.PlayMode : TestMode.EditMode;
            m_Api.Execute(new ExecutionSettings(new Filter
            {
                testMode = mode,
                testNames = new[] { fullName }
            }));
        }

        private void OnGUI()
        {
            EnsureInitialized();

            var prevIndex = m_TestTypeToolbarIndex;
            m_TestTypeToolbarIndex = (TestRunnerMenuLabels)GUILayout.Toolbar(
                (int)m_TestTypeToolbarIndex,
                new[] { "PlayMode", "EditMode" });

            if (m_TestTypeToolbarIndex != prevIndex)
            {
                RefreshCurrentTestList();
            }

            ActiveList.RenderGUI(RunAllCurrentMode, RunSingleTest);
        }

        private sealed class WindowCallbacks : ICallbacks
        {
            private readonly TestRunnerWindow m_Window;

            public WindowCallbacks(TestRunnerWindow window)
            {
                m_Window = window;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                if (m_Window != null)
                    m_Window.Repaint();
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (m_Window == null || result?.Test == null)
                    return;

                int idx = result.Test.TestMode == TestMode.PlayMode ? 0 : 1;
                if (m_Window.m_TestListGUIs != null && idx < m_Window.m_TestListGUIs.Length)
                {
                    m_Window.m_TestListGUIs[idx].UpdateResult(result);
                }
            }
        }
    }
}
