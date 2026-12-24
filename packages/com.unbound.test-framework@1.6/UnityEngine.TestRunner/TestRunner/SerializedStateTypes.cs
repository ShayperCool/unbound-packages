// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine.TestRunner.NUnitExtensions;

namespace UnityEngine.TestTools
{
    [Serializable]
    internal class BeforeAfterTestCommandState
    {
        public int NextBeforeStepIndex;
        public int NextBeforeStepPc;
        public int NextAfterStepIndex;
        public int NextAfterStepPc;
        public bool TestHasRun;
        public TestStatus CurrentTestResultStatus;
        public string CurrentTestResultLabel;
        public FailureSite CurrentTestResultSite;
        public string CurrentTestMessage;
        public string CurrentTestStrackTrace;
        public bool TestAfterStarted;
        public string Output;
        public long StartTicks;
        public double StartTimeOA;
        public bool ShouldRestore;

        public void Reset()
        {
            NextBeforeStepIndex = 0;
            NextBeforeStepPc = 0;
            NextAfterStepIndex = 0;
            NextAfterStepPc = 0;
            TestHasRun = false;
            CurrentTestResultStatus = TestStatus.Inconclusive;
            CurrentTestResultLabel = null;
            CurrentTestResultSite = FailureSite.Test;
            CurrentTestMessage = null;
            CurrentTestStrackTrace = null;
            TestAfterStarted = false;
            Output = null;
            StartTicks = 0;
            StartTimeOA = 0;
            ShouldRestore = false;
        }
    }

    [Serializable]
    internal class EnumerableTestState
    {
        public int Repeat;
        public int Retry;
    }
}

namespace UnityEngine.TestRunner.TestLaunchers
{
    [Serializable]
    internal class RemoteTestData
    {
        public string id;
        public string name;
        public string fullName;
        public int testCaseCount;
        public int ChildIndex;
        public bool hasChildren;
        public bool isSuite;
        public string[] childrenIds;
        public int testCaseTimeout;
        public string[] Categories;
        public bool IsTestAssembly;
        public RunState RunState;
        public string Description;
        public string SkipReason;
        public string ParentId;
        public string UniqueName;
        public string ParentUniqueName;
        public string ParentFullName;

        public static RemoteTestData FromTest(ITest test)
        {
            var data = new RemoteTestData
            {
                id = test.Id,
                name = test.Name,
                fullName = test.FullName,
                testCaseCount = test.TestCaseCount,
                ChildIndex = test.GetChildIndex(),
                hasChildren = test.HasChildren,
                isSuite = test.IsSuite,
                testCaseTimeout = 180000,
                Categories = test.GetAllCategoriesFromTest().ToArray(),
                IsTestAssembly = test is TestAssembly,
                RunState = test.RunState,
                Description = test.Properties.Get(PropertyNames.Description) as string,
                SkipReason = test.GetSkipReason(),
                ParentId = test.GetParentId(),
                UniqueName = test.GetUniqueName(),
                ParentUniqueName = test.GetParentUniqueName(),
                ParentFullName = test.GetParentFullName()
            };

            if (test.HasChildren)
            {
                var ids = new string[test.Tests.Count];
                for (int i = 0; i < test.Tests.Count; i++)
                    ids[i] = test.Tests[i].Id;
                data.childrenIds = ids;
            }
            else
            {
                data.childrenIds = Array.Empty<string>();
            }

            return data;
        }
    }

    [Serializable]
    internal class RemoteTestResultData
    {
        public string testId;
        public string name;
        public string fullName;
        public string resultState;
        public TestStatus testStatus;
        public double duration;
        public string message;
        public string stackTrace;
        public int assertCount;
        public int failCount;
        public int passCount;
        public int skipCount;
        public int inconclusiveCount;
        public bool hasChildren;
        public string output;
        public string xml;
        public string[] childrenIds;

        [NonSerialized]
        public DateTime startTime;

        [NonSerialized]
        public DateTime endTime;

        public static RemoteTestResultData FromResult(ITestResult result)
        {
            var data = new RemoteTestResultData
            {
                testId = result.Test.Id,
                name = result.Name,
                fullName = result.FullName,
                resultState = result.ResultState.ToString(),
                testStatus = result.ResultState.Status,
                duration = result.Duration,
                startTime = result.StartTime,
                endTime = result.EndTime,
                message = result.Message,
                stackTrace = result.StackTrace,
                assertCount = result.AssertCount,
                failCount = result.FailCount,
                passCount = result.PassCount,
                skipCount = result.SkipCount,
                inconclusiveCount = result.InconclusiveCount,
                hasChildren = result.HasChildren,
                output = result.Output,
                xml = result.ToXml(false)?.OuterXml
            };

            if (result.HasChildren)
            {
                var ids = new List<string>();
                foreach (var child in result.Children)
                    ids.Add(child.Test.Id);
                data.childrenIds = ids.ToArray();
            }
            else
            {
                data.childrenIds = Array.Empty<string>();
            }

            return data;
        }
    }

    [Serializable]
    internal class RemoteTestResultDataWithTestData
    {
        public RemoteTestResultData[] results;
        public RemoteTestData[] tests;

        public static RemoteTestResultDataWithTestData FromResult(ITestResult root)
        {
            var resList = new List<RemoteTestResultData>();
            var testList = new List<RemoteTestData>();
            Collect(root, resList, testList);
            return new RemoteTestResultDataWithTestData
            {
                results = resList.ToArray(),
                tests = testList.ToArray()
            };
        }

        private static void Collect(ITestResult result, List<RemoteTestResultData> results, List<RemoteTestData> tests)
        {
            results.Add(RemoteTestResultData.FromResult(result));
            if (result.Test != null)
                tests.Add(RemoteTestData.FromTest(result.Test));
            if (result.HasChildren)
            {
                foreach (var child in result.Children)
                    Collect(child, results, tests);
            }
        }
    }
}

namespace UnityEngine.TestRunner.TestProtocol
{
    [Serializable]
    internal class MessageForRetryRepeat
    {
        public string type;
        public ulong time;
        public int version;
        public string phase;
        public int processId;
    }
}
