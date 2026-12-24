// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    [InitializeOnLoad]
    internal static class TestRunnerInitializer
    {
        static TestRunnerInitializer()
        {
            RegisterCallbacks();
        }

        private static void RegisterCallbacks()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool hasRunTestsArg = false;
            string perfResultsPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "-runTests", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(arg, "-runEditorTests", StringComparison.OrdinalIgnoreCase))
                {
                    hasRunTestsArg = true;
                }
                else if (string.Equals(arg, "-perfTestResults", StringComparison.OrdinalIgnoreCase)
                    && i + 1 < args.Length)
                {
                    perfResultsPath = args[++i];
                }
            }

            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            if (hasRunTestsArg && !string.IsNullOrEmpty(perfResultsPath))
            {
                api.RegisterCallbacks(new CmdLineResultsSavingCallbacks(perfResultsPath));
            }
            else
            {
                api.RegisterCallbacks(new PerformanceTestRunSaver());
            }
        }
    }
}
