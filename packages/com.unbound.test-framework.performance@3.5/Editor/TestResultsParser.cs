// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Unity.PerformanceTesting.Data;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor
{
    internal static class TestResultsParser
    {
        private const string RunInfoPrefix = "##performancetestruninfo2:";
        private const string TestResultPrefix = "##performancetestresult2:";

        public static Run ParseTestResultAdaptor(ITestResultAdaptor root)
        {
            if (root == null)
                return null;

            var outputs = new List<string>();
            CollectLeafOutputs(root, outputs);
            return ParseOutputs(outputs);
        }

        public static Run ParseOutputs(IEnumerable<string> outputs)
        {
            if (outputs == null)
                return null;

            Run run = null;
            var results = new List<PerformanceTestResult>();

            foreach (string output in outputs)
            {
                if (string.IsNullOrEmpty(output))
                    continue;

                int pos = 0;
                int len = output.Length;
                while (pos < len)
                {
                    int lineEnd = output.IndexOf('\n', pos);
                    if (lineEnd < 0)
                        lineEnd = len;

                    int trimmedEnd = lineEnd;
                    if (trimmedEnd > pos && output[trimmedEnd - 1] == '\r')
                        trimmedEnd--;

                    int lineLen = trimmedEnd - pos;
                    if (lineLen > 0)
                    {
                        if (run == null && StartsWithAt(output, pos, lineLen, RunInfoPrefix))
                        {
                            string json = output.Substring(pos + RunInfoPrefix.Length, lineLen - RunInfoPrefix.Length).Trim();
                            if (!string.IsNullOrEmpty(json))
                            {
                                try
                                {
                                    run = JsonUtility.FromJson<Run>(json);
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogError($"Failed to parse performance test run info JSON: {ex.Message}");
                                    return null;
                                }
                            }
                        }
                        else if (StartsWithAt(output, pos, lineLen, TestResultPrefix))
                        {
                            string json = output.Substring(pos + TestResultPrefix.Length, lineLen - TestResultPrefix.Length).Trim();
                            if (!string.IsNullOrEmpty(json))
                            {
                                try
                                {
                                    var result = JsonUtility.FromJson<PerformanceTestResult>(json);
                                    if (result != null)
                                        results.Add(result);
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogError($"Failed to parse performance test result JSON: {ex.Message}");
                                    return null;
                                }
                            }
                        }
                    }

                    pos = lineEnd + 1;
                }
            }

            if (run == null)
                return null;

            run.Results = results;
            return run;
        }

        private static void CollectLeafOutputs(ITestResultAdaptor node, List<string> outputs)
        {
            if (node == null)
                return;

            if (node.HasChildren && node.Children != null)
            {
                foreach (var child in node.Children)
                    CollectLeafOutputs(child, outputs);
            }
            else if (!string.IsNullOrEmpty(node.Output))
            {
                outputs.Add(node.Output);
            }
        }

        private static bool StartsWithAt(string source, int offset, int length, string prefix)
        {
            if (length < prefix.Length)
                return false;

            return string.CompareOrdinal(source, offset, prefix, 0, prefix.Length) == 0;
        }
    }
}
