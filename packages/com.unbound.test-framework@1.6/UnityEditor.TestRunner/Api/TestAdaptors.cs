// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine.TestRunner.NUnitExtensions;
using NUnitRunState = NUnit.Framework.Interfaces.RunState;
using NUnitTestStatus = NUnit.Framework.Interfaces.TestStatus;

namespace UnityEditor.TestTools.TestRunner.Api
{
    internal sealed class TestAdaptorCache
    {
        private readonly Dictionary<string, ITestAdaptor> m_ById = new Dictionary<string, ITestAdaptor>(StringComparer.Ordinal);
        private readonly TestMode m_DefaultMode;

        public ITestAdaptor Root { get; }

        public TestAdaptorCache(ITest root, TestMode defaultMode)
        {
            m_DefaultMode = defaultMode;
            if (root != null)
            {
                Root = new TestAdaptor(root, defaultMode, null, m_ById);
            }
        }

        public ITestAdaptor Resolve(ITest test)
        {
            if (test == null)
                return null;
            if (!string.IsNullOrEmpty(test.Id) && m_ById.TryGetValue(test.Id, out var cached))
                return cached;
            return new TestAdaptor(test, m_DefaultMode);
        }

        public ITestResultAdaptor WrapResult(ITestResult result)
        {
            return result != null ? new TestResultAdaptor(result, m_DefaultMode, this) : null;
        }
    }

    internal sealed class TestAdaptor : ITestAdaptor
    {
        private readonly ITestAdaptor[] m_Children;

        public string Id { get; }
        public string Name { get; }
        public string FullName { get; }
        public int TestCaseCount { get; }
        public bool HasChildren { get; }
        public bool IsSuite { get; }
        public IEnumerable<ITestAdaptor> Children => m_Children;
        public int TestCaseTimeout { get; }
        public ITypeInfo TypeInfo { get; }
        public IMethodInfo Method { get; }
        public string[] Categories { get; }
        public bool IsTestAssembly { get; }
        public RunState RunState { get; }
        public string Description { get; }
        public string SkipReason { get; }
        public string ParentId { get; }
        public string ParentFullName { get; }
        public string UniqueName { get; }
        public string ParentUniqueName { get; }
        public int ChildIndex { get; }
        public TestMode TestMode { get; }
        public object[] Arguments { get; }
        public ITestAdaptor Parent { get; }

        internal TestAdaptor(ITest test, TestMode testMode, ITestAdaptor parent = null, Dictionary<string, ITestAdaptor> indexById = null)
        {
            if (test == null)
                throw new ArgumentNullException(nameof(test));

            TestMode effectiveMode = ResolveNodeTestMode(test, testMode);

            Id = test.Id;
            Name = test.Name;
            FullName = test.FullName;
            TestCaseCount = test.TestCaseCount;
            HasChildren = test.HasChildren;
            IsSuite = test.IsSuite;
            TestCaseTimeout = ResolveTimeout(test);
            TypeInfo = test.TypeInfo;
            Method = test.Method;
            Categories = test.GetAllCategoriesFromTest().ToArray();
            IsTestAssembly = test is TestAssembly;
            RunState = ConvertRunState(test.RunState);
            Description = test.Properties?.Get(PropertyNames.Description) as string;
            SkipReason = test.GetSkipReason();
            ParentId = test.GetParentId();
            ParentFullName = test.GetParentFullName();
            UniqueName = test.GetUniqueName();
            ParentUniqueName = test.GetParentUniqueName();
            ChildIndex = test.GetChildIndex();
            TestMode = effectiveMode;
            Arguments = (test as TestMethod)?.parms?.Arguments
                ?? (test as TestSuite)?.Arguments
                ?? Array.Empty<object>();
            Parent = parent;

            if (indexById != null && !string.IsNullOrEmpty(Id))
            {
                indexById[Id] = this;
            }

            if (test.HasChildren && test.Tests != null && test.Tests.Count > 0)
            {
                m_Children = new ITestAdaptor[test.Tests.Count];
                for (int i = 0; i < test.Tests.Count; i++)
                {
                    m_Children[i] = new TestAdaptor(test.Tests[i], effectiveMode, this, indexById);
                }
            }
            else
            {
                m_Children = Array.Empty<ITestAdaptor>();
            }
        }

        private static TestMode ResolveNodeTestMode(ITest test, TestMode inheritedMode)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(TestExtensions.PlatformProperty))
            {
                var val = test.Properties.Get(TestExtensions.PlatformProperty) as string;
                if (!string.IsNullOrEmpty(val))
                {
                    if (string.Equals(val, "EditMode", StringComparison.OrdinalIgnoreCase))
                        return TestMode.EditMode;
                    if (string.Equals(val, "PlayMode", StringComparison.OrdinalIgnoreCase))
                        return TestMode.PlayMode;
                }
            }
            return inheritedMode;
        }

        private static int ResolveTimeout(ITest test)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(PropertyNames.Timeout))
            {
                var val = test.Properties.Get(PropertyNames.Timeout);
                if (val is int ms && ms > 0)
                    return ms;
            }
            return 180000;
        }

        internal static RunState ConvertRunState(NUnitRunState state)
        {
            switch (state)
            {
                case NUnitRunState.NotRunnable: return RunState.NotRunnable;
                case NUnitRunState.Runnable: return RunState.Runnable;
                case NUnitRunState.Explicit: return RunState.Explicit;
                case NUnitRunState.Skipped: return RunState.Skipped;
                case NUnitRunState.Ignored: return RunState.Ignored;
                default: return RunState.NotRunnable;
            }
        }
    }

    internal sealed class TestResultAdaptor : ITestResultAdaptor
    {
        private readonly ITestResult m_Result;
        private readonly ITestResultAdaptor[] m_Children;

        public ITestAdaptor Test { get; }
        public string Name { get; }
        public string FullName { get; }
        public string ResultState { get; }
        public TestStatus TestStatus { get; }
        public double Duration { get; }
        public DateTime StartTime { get; }
        public DateTime EndTime { get; }
        public string Message { get; }
        public string StackTrace { get; }
        public int AssertCount { get; }
        public int FailCount { get; }
        public int PassCount { get; }
        public int SkipCount { get; }
        public int InconclusiveCount { get; }
        public bool HasChildren { get; }
        public IEnumerable<ITestResultAdaptor> Children => m_Children;
        public string Output { get; }

        internal TestResultAdaptor(ITestResult result, TestMode testMode, TestAdaptorCache cache = null, ITestAdaptor parentTest = null)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            m_Result = result;
            if (cache != null)
            {
                Test = cache.Resolve(result.Test);
            }
            else
            {
                Test = result.Test != null ? new TestAdaptor(result.Test, testMode, parentTest) : null;
            }

            Name = result.Name;
            FullName = result.FullName;
            ResultState = result.ResultState != null ? result.ResultState.ToString() : string.Empty;
            TestStatus = ConvertTestStatus(result.ResultState != null ? result.ResultState.Status : NUnitTestStatus.Inconclusive);
            Duration = result.Duration;
            StartTime = result.StartTime;
            EndTime = result.EndTime;
            Message = result.Message;
            StackTrace = result.StackTrace;
            AssertCount = result.AssertCount;
            FailCount = result.FailCount;
            PassCount = result.PassCount;
            SkipCount = result.SkipCount;
            InconclusiveCount = result.InconclusiveCount;
            HasChildren = result.HasChildren;
            Output = result.Output;

            if (result.HasChildren && result.Children != null)
            {
                var list = new List<ITestResultAdaptor>();
                foreach (var child in result.Children)
                {
                    if (child != null)
                        list.Add(new TestResultAdaptor(child, testMode, cache, Test));
                }
                m_Children = list.ToArray();
            }
            else
            {
                m_Children = Array.Empty<ITestResultAdaptor>();
            }
        }

        public TNode ToXml()
        {
            return m_Result.ToXml(true);
        }

        internal static TestStatus ConvertTestStatus(NUnitTestStatus status)
        {
            switch (status)
            {
                case NUnitTestStatus.Inconclusive: return TestStatus.Inconclusive;
                case NUnitTestStatus.Skipped: return TestStatus.Skipped;
                case NUnitTestStatus.Passed: return TestStatus.Passed;
                case NUnitTestStatus.Failed: return TestStatus.Failed;
                default: return TestStatus.Inconclusive;
            }
        }
    }
}
