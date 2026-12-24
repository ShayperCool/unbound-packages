// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Text;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.TestRunner.GUI;

namespace UnityEditor.TestTools.TestRunner.Api
{
    [Serializable]
    public class Filter
    {
        [SerializeField]
        public TestMode testMode;

        [SerializeField]
        public string[] testNames;

        [SerializeField]
        public string[] groupNames;

        [SerializeField]
        public string[] categoryNames;

        [SerializeField]
        public string[] assemblyNames;

        [NonSerialized]
        public BuildTarget? targetPlatform;

        public Filter()
        {
        }

        internal RuntimeTestRunnerFilter ToRuntimeTestRunnerFilter(bool synchronousOnly = false)
        {
            TestPlatform platform = 0;
            if ((testMode & TestMode.EditMode) != 0)
                platform |= TestPlatform.EditMode;
            if ((testMode & TestMode.PlayMode) != 0)
                platform |= TestPlatform.PlayMode;

            return new RuntimeTestRunnerFilter
            {
                testMode = platform,
                testNames = testNames,
                groupNames = groupNames,
                categoryNames = categoryNames,
                assemblyNames = assemblyNames,
                synchronousOnly = synchronousOnly
            };
        }

        public override string ToString()
        {
            var sb = new StringBuilder(160);
            sb.Append("Filter with settings:\n");
            sb.Append("testMode = ").Append(testMode).Append('\n');
            sb.Append("targetPlatform = ").Append(targetPlatform.HasValue ? targetPlatform.Value.ToString() : "null").Append('\n');
            sb.Append("testNames = ").Append(FormatArray(testNames)).Append('\n');
            sb.Append("groupNames = ").Append(FormatArray(groupNames)).Append('\n');
            sb.Append("categoryNames = ").Append(FormatArray(categoryNames)).Append('\n');
            sb.Append("assemblyNames = ").Append(FormatArray(assemblyNames)).Append('\n');
            return sb.ToString();
        }

        private static string FormatArray(string[] arr)
        {
            if (arr == null)
                return "null";
            return string.Join(", ", arr);
        }
    }
}
