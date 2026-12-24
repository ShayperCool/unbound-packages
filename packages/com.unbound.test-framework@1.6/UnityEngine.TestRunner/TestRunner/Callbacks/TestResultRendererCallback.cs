// MIT License - Copyright (c) 2026 Unbound Contributors

using System.Collections.Generic;
using NUnit.Framework.Interfaces;

namespace UnityEngine.TestTools.TestRunner.Callbacks
{
    [AddComponentMenu("")]
    internal class TestResultRendererCallback : MonoBehaviour
    {
        private readonly List<string> m_FailedTests = new List<string>();
        private bool m_RunFinished;
        private int m_PassCount;
        private int m_FailCount;
        private int m_SkipCount;
        private Vector2 m_ScrollPos;

        public void RunStarted(ITest testsToRun)
        {
            m_RunFinished = false;
            m_FailedTests.Clear();
            m_PassCount = 0;
            m_FailCount = 0;
            m_SkipCount = 0;
        }

        public void RunFinished(ITestResult testResults)
        {
            m_RunFinished = true;
            if (testResults != null)
            {
                m_PassCount = testResults.PassCount;
                m_FailCount = testResults.FailCount;
                m_SkipCount = testResults.SkipCount;
            }
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
            if (result != null && result.Test != null && !result.Test.IsSuite && result.ResultState != null && result.ResultState.Status == TestStatus.Failed)
            {
                m_FailedTests.Add($"{result.FullName}: {result.Message}");
            }
        }

        private void OnGUI()
        {
            if (!m_RunFinished)
                return;

            GUILayout.BeginArea(new Rect(10, 10, Screen.width - 20, Screen.height - 20));
            GUILayout.Label($"Tests finished — Passed: {m_PassCount}, Failed: {m_FailCount}, Skipped: {m_SkipCount}");
            if (m_FailedTests.Count > 0)
            {
                m_ScrollPos = GUILayout.BeginScrollView(m_ScrollPos);
                for (int i = 0; i < m_FailedTests.Count; i++)
                {
                    GUILayout.Label(m_FailedTests[i]);
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }
    }
}
