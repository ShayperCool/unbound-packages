// MIT License - Copyright (c) 2026 Unbound Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.TestRun
{
    internal class TestJobDataHolder : ScriptableSingleton<TestJobDataHolder>
    {
        [SerializeField]
        public List<TestJobData> TestRuns = new List<TestJobData>();

        internal void RegisterRun(TestJobData run)
        {
            if (run != null && !TestRuns.Contains(run))
                TestRuns.Add(run);
        }

        internal void UnregisterRun(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return;
            for (int i = TestRuns.Count - 1; i >= 0; i--)
            {
                if (TestRuns[i] != null && TestRuns[i].guid == guid)
                    TestRuns.RemoveAt(i);
            }
        }
    }
}
