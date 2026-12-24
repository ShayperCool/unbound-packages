// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;

namespace UnityEditor.TestRunner.UnityTestProtocol
{
    [Serializable]
    public class TestRunData
    {
        public string SuiteName;
        public string[] TestsInFixture;
        public long OneTimeSetUpDuration;
        public long OneTimeTearDownDuration;

        public TestRunData()
        {
        }
    }

    [Obsolete("No longer in use")]
    public interface ITestRunDataHolder
    {
        IList<TestRunData> TestRunDataList { get; }
    }
}
