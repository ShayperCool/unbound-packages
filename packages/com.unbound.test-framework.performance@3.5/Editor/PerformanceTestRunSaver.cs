// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.Text;
using System.Xml;
using Unity.PerformanceTesting.Data;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    [Serializable]
    internal class PerformanceTestRunSaver : ICallbacks
    {
        internal static string DefaultResultsJsonPath =>
            Path.Combine(Application.persistentDataPath, "PerformanceTestResults.json");

        internal static string DefaultResultsXmlPath =>
            Path.Combine(Application.persistentDataPath, "TestResults.xml");

        public void RunStarted(ITestAdaptor testsToRun)
        {
            PerformanceTest.Active = null;
            PlayerCallbacks.Saved = false;
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            PlayerCallbacks.Saved = false;
            if (result == null)
                return;

            Run run = null;
            string xmlPath = DefaultResultsXmlPath;
            try
            {
                string dir = Path.GetDirectoryName(xmlPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var xmlNode = result.ToXml();
                if (xmlNode != null)
                {
                    using (var writer = XmlWriter.Create(xmlPath, new XmlWriterSettings
                    {
                        Indent = true,
                        Encoding = new UTF8Encoding(false)
                    }))
                    {
                        xmlNode.WriteTo(writer);
                    }

                    var parser = new TestResultXmlParser();
                    run = parser.GetPerformanceTestRunFromXml(xmlPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to serialize performance test XML results: {ex.Message}");
            }

            if (run == null)
                run = TestResultsParser.ParseTestResultAdaptor(result);

            if (run == null)
                return;

            try
            {
                string jsonPath = DefaultResultsJsonPath;
                string dir = Path.GetDirectoryName(jsonPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(jsonPath, JsonUtility.ToJson(run, true), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save performance test results JSON: {ex.Message}");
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
