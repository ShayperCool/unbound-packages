// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.Text;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    [Serializable]
    internal class CmdLineResultsSavingCallbacks : ICallbacks
    {
        [SerializeField]
        private string resultsLocation;

        public CmdLineResultsSavingCallbacks()
        {
        }

        public CmdLineResultsSavingCallbacks(string resultsLocation)
        {
            this.resultsLocation = resultsLocation;
        }

        public void RunStarted(ITestAdaptor testsToRun)
        {
            PerformanceTest.Active = null;
            PlayerCallbacks.Saved = false;
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            PlayerCallbacks.Saved = false;

            if (string.IsNullOrEmpty(resultsLocation))
                return;

            var run = TestResultsParser.ParseTestResultAdaptor(result);
            if (run == null)
                return;

            try
            {
                string directory = Path.GetDirectoryName(resultsLocation);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(run, true);
                File.WriteAllText(resultsLocation, json, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to write performance test results to '{resultsLocation}': {ex.Message}");
            }
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
        }
    }
}
