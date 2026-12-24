// MIT License - Copyright (c) 2026 Unbound Contributors

using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.CommandLineTest
{
    internal class LogSavingCallbacks : ScriptableObject, IErrorCallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun)
        {
        }

        public void RunFinished(ITestResultAdaptor result)
        {
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (result != null && result.Test != null && !result.Test.IsSuite && result.TestStatus == TestStatus.Failed)
            {
                Debug.LogError($"Test Failed: {result.FullName}\n{result.Message}\n{result.StackTrace}");
            }
        }

        public void OnError(string message)
        {
            Debug.LogError(message);
        }
    }
}
