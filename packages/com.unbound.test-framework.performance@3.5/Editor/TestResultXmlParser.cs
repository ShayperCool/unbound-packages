// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Unity.PerformanceTesting.Data;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    public class TestResultXmlParser
    {
        public Run GetPerformanceTestRunFromXml(string resultXmlFileName)
        {
            if (string.IsNullOrEmpty(resultXmlFileName) || !File.Exists(resultXmlFileName))
            {
                Debug.LogWarning($"Failed to load performance test results from XML file '{resultXmlFileName}': file does not exist.");
                return null;
            }

            try
            {
                var doc = XDocument.Load(resultXmlFileName);
                var outputs = new List<string>();
                foreach (var elem in doc.Descendants("output"))
                {
                    if (!string.IsNullOrEmpty(elem.Value))
                        outputs.Add(elem.Value);
                }

                var run = TestResultsParser.ParseOutputs(outputs);
                if (run == null)
                {
                    Debug.LogWarning($"Failed to load performance test results from XML file '{resultXmlFileName}': no valid run info found.");
                    return null;
                }

                return run;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to load performance test results from XML file '{resultXmlFileName}': {ex.Message}");
                return null;
            }
        }
    }
}
