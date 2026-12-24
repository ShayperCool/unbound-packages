// MIT License - Copyright (c) 2026 Unbound Contributors

using NUnit.Framework.Interfaces;

namespace UnityEngine.TestTools.TestRunner.Callbacks
{
    [AddComponentMenu("")]
    internal class PlayerQuitHandler : MonoBehaviour
    {
        public void RunStarted(ITest testsToRun)
        {
        }

        public void RunFinished(ITestResult testResults)
        {
#if !UNITY_EDITOR
            int exitCode = testResults != null && testResults.FailCount > 0 ? 2 : 0;
            Application.Quit(exitCode);
#endif
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
        }
    }
}
