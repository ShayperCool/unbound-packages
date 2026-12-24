// MIT License - Copyright (c) 2026 Unbound Contributors

using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.CommandLineTest
{
    internal class ResultsSavingCallbacks : ScriptableObject, IErrorCallbacks
    {
        [SerializeField]
        private string m_ResultFilePath;

        internal bool ExitOnCompletion { get; set; }

        internal string ResultFilePath
        {
            get => m_ResultFilePath;
            set => m_ResultFilePath = value;
        }

        public void RunStarted(ITestAdaptor testsToRun)
        {
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            try
            {
                if (!string.IsNullOrEmpty(m_ResultFilePath) && result != null)
                {
                    Debug.Log($"Saving results to: {m_ResultFilePath}");
                    TestRunnerApi.SaveResultToFile(result, m_ResultFilePath);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                if (ExitOnCompletion)
                {
                    EditorApplication.Exit(3);
                    return;
                }
            }

            if (ExitOnCompletion)
            {
                int exitCode = (result != null && result.FailCount > 0) ? 2 : 0;
                EditorApplication.Exit(exitCode);
            }
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
        }

        public void OnError(string message)
        {
            Debug.LogError(message);
            if (ExitOnCompletion)
            {
                EditorApplication.Exit(3);
            }
        }
    }
}
