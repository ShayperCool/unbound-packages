// MIT License - Copyright (c) 2026 Unbound Contributors

using NUnit.Framework.Interfaces;

namespace UnityEngine.TestTools.TestRunner.Callbacks
{
    [AddComponentMenu("")]
    internal class PlayModeRunnerCallback : MonoBehaviour
    {
        private ITestResult m_Result;

        internal ITestResult Result => m_Result;

        public void RunFinished(ITestResult testResults)
        {
            m_Result = testResults;
            Application.logMessageReceived -= LogCallback;
        }

        public void TestFinished(ITestResult result)
        {
            if (result != null && result.Test != null && !result.Test.IsSuite && result.ResultState.Status == TestStatus.Failed)
            {
                Debug.LogError($"Test failed: {result.FullName}\n{result.Message}\n{result.StackTrace}");
            }
        }

        private int m_ErrorLogCount;

        internal int ErrorLogCount => m_ErrorLogCount;

        public void OnRunStarted(ITest testsToRun)
        {
            m_ErrorLogCount = 0;
            Application.logMessageReceived -= LogCallback;
            Application.logMessageReceived += LogCallback;
        }

        public void TestStarted(ITest test)
        {
        }

        private void LogCallback(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                m_ErrorLogCount++;
            }
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= LogCallback;
        }
    }
}
