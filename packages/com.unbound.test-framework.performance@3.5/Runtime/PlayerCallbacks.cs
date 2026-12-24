// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using NUnit.Framework.Interfaces;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(Unity.PerformanceTesting.PlayerCallbacks))]

namespace Unity.PerformanceTesting
{
    internal class PlayerCallbacks : ITestRunCallback
    {
        internal static bool Saved;

        public void RunStarted(ITest testsToRun)
        {
            Saved = false;
        }

        public void RunFinished(ITestResult testResults)
        {
            Saved = false;
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
        }
    }
}
