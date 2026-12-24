// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine.TestRunner;
using UnityEngine.TestRunner.NUnitExtensions;
using UnityEngine.TestTools.Logging;
using UnityEngine.TestTools.TestRunner.GUI;
using Debug = UnityEngine.Debug;

namespace UnityEngine.TestTools.TestRunner
{
    internal sealed class UnityTestExecutionEngine
    {
        private readonly bool m_IsPlayMode;
        private readonly int m_RetryCount;
        private readonly int m_RepeatCount;
        private readonly Action<ITest> m_OnRunStarted;
        private readonly Action<ITest> m_OnTestStarted;
        private readonly Action<ITestResult> m_OnTestFinished;
        private readonly Action<ITestResult> m_OnRunFinished;
        private readonly List<ITestRunCallback> m_AssemblyCallbacks = new List<ITestRunCallback>();

        private bool m_Cancelled;
        private LogScope m_ActiveLogScope;
        private TestExecutionContext m_PreRunContext;
        private bool m_ContextCaptured;

        public ITestResult RootResult { get; private set; }
        public bool IsCancelled => m_Cancelled;

        public UnityTestExecutionEngine(
            bool isPlayMode,
            int retryCount = 0,
            int repeatCount = 0,
            Action<ITest> onRunStarted = null,
            Action<ITest> onTestStarted = null,
            Action<ITestResult> onTestFinished = null,
            Action<ITestResult> onRunFinished = null)
        {
            m_IsPlayMode = isPlayMode;
            m_RetryCount = retryCount < 0 ? 0 : retryCount;
            m_RepeatCount = repeatCount < 0 ? 0 : repeatCount;
            m_OnRunStarted = onRunStarted;
            m_OnTestStarted = onTestStarted;
            m_OnTestFinished = onTestFinished;
            m_OnRunFinished = onRunFinished;
        }

        public void Cancel()
        {
            m_Cancelled = true;
            var scope = m_ActiveLogScope;
            if (scope != null)
            {
                m_ActiveLogScope = null;
                scope.Dispose();
            }
            RestorePreRunContext();
        }

        private void RestorePreRunContext()
        {
            if (!m_ContextCaptured)
                return;

            m_ContextCaptured = false;
            var prev = m_PreRunContext;
            m_PreRunContext = null;
            if (prev != null)
            {
                prev.EstablishExecutionEnvironment();
            }
            else
            {
                TestExecutionContext.ClearCurrentContext();
            }
        }

        internal static List<Assembly> ResolveAssembliesByName(IList<string> assemblyNames)
        {
            var result = new List<Assembly>();
            if (assemblyNames == null || assemblyNames.Count == 0)
                return result;

            var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < assemblyNames.Count; i++)
            {
                var name = assemblyNames[i];
                if (string.IsNullOrEmpty(name))
                    continue;
                if (name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(0, name.Length - 4);
                wanted.Add(name);
            }

            var loaded = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < loaded.Length; i++)
            {
                var asm = loaded[i];
                if (asm.IsDynamic)
                    continue;
                var asmName = asm.GetName().Name;
                if (!string.IsNullOrEmpty(asmName) && wanted.Contains(asmName))
                    result.Add(asm);
            }

            return result;
        }

        internal static TestSuite BuildTestTree(
            string rootName,
            IList<Assembly> assemblies,
            TestPlatform platform,
            bool isEditorOnly,
            RuntimeTestRunnerFilter[] filters = null,
            string[] orderedTestNames = null,
            int randomOrderSeed = 0)
        {
            var root = new TestSuite(string.IsNullOrEmpty(rootName) ? "Tests" : rootName);
            root.ApplyPlatformToPropertyBag(platform);

            var builder = new DefaultTestAssemblyBuilder();
            var buildSettings = new Dictionary<string, object>();

            if (assemblies != null)
            {
                for (int i = 0; i < assemblies.Count; i++)
                {
                    var asm = assemblies[i];
                    if (asm == null)
                        continue;

                    ITest built;
                    try
                    {
                        built = builder.Build(asm, buildSettings);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        continue;
                    }

                    if (built is TestSuite asmSuite)
                    {
                        asmSuite.Properties.Set("_PID", Process.GetCurrentProcess().Id.ToString());
                        asmSuite.Properties.Set("_APPDOMAIN", AppDomain.CurrentDomain.FriendlyName);
                        asmSuite.ApplyPlatformToPropertyBag(platform);
                        asmSuite.Properties.Set("EditorOnly", isEditorOnly ? "True" : "False");

                        if (asmSuite.TestCaseCount > 0)
                        {
                            root.Add(asmSuite);
                        }
                    }
                }
            }

            root.ParseForNameDuplicates();

            if (filters != null && filters.Length > 0)
            {
                var compiledFilters = new RuntimeTestRunnerFilter.CompiledFilter[filters.Length];
                for (int i = 0; i < filters.Length; i++)
                {
                    compiledFilters[i] = filters[i]?.Compile();
                }

                PruneByFilters(root, compiledFilters, null, platform);
            }

            Dictionary<string, int> orderMap = null;
            if (orderedTestNames != null && orderedTestNames.Length > 0)
            {
                orderMap = new Dictionary<string, int>(orderedTestNames.Length, StringComparer.Ordinal);
                for (int i = 0; i < orderedTestNames.Length; i++)
                {
                    var key = orderedTestNames[i];
                    if (!string.IsNullOrEmpty(key) && !orderMap.ContainsKey(key))
                        orderMap[key] = i;
                }
            }

            SortChildrenRecursive(root, orderMap, randomOrderSeed);
            return root;
        }

        private static bool PruneByFilters(TestSuite suite, RuntimeTestRunnerFilter.CompiledFilter[] filters, string currentAssemblyName, TestPlatform treePlatform)
        {
            string asmName = currentAssemblyName;
            if (suite is TestAssembly)
            {
                var n = suite.Name ?? suite.FullName ?? string.Empty;
                asmName = Path.GetFileNameWithoutExtension(n);
            }

            var tests = suite.Tests;
            for (int i = tests.Count - 1; i >= 0; i--)
            {
                var child = tests[i];
                if (child is TestSuite childSuite)
                {
                    if (!PruneByFilters(childSuite, filters, asmName, treePlatform))
                    {
                        tests.RemoveAt(i);
                    }
                }
                else
                {
                    bool matched = false;
                    for (int f = 0; f < filters.Length; f++)
                    {
                        var cf = filters[f];
                        if (cf == null || cf.MatchesLeaf(child, asmName, treePlatform))
                        {
                            matched = true;
                            break;
                        }
                    }
                    if (!matched)
                    {
                        tests.RemoveAt(i);
                    }
                }
            }

            return tests.Count > 0;
        }

        private static void SortChildrenRecursive(TestSuite suite, Dictionary<string, int> orderMap, int randomOrderSeed)
        {
            var tests = suite.Tests;
            if (tests == null || tests.Count == 0)
                return;

            for (int i = 0; i < tests.Count; i++)
            {
                if (tests[i] is TestSuite childSuite)
                {
                    SortChildrenRecursive(childSuite, orderMap, randomOrderSeed);
                }
            }

            if (tests.Count <= 1)
                return;

            var items = new List<(ITest Test, int ExplicitOrder, int CustomOrder, int OriginalIndex)>(tests.Count);
            for (int i = 0; i < tests.Count; i++)
            {
                var t = tests[i];
                int nunitOrder = GetTestOrder(t);
                int customOrder = int.MaxValue;
                if (orderMap != null)
                {
                    if (orderMap.TryGetValue(t.FullName ?? string.Empty, out int idx))
                        customOrder = idx;
                    else if (orderMap.TryGetValue(t.GetUniqueName(), out idx))
                        customOrder = idx;
                }
                items.Add((t, nunitOrder, customOrder, i));
            }

            items.Sort((a, b) =>
            {
                int cmp = a.CustomOrder.CompareTo(b.CustomOrder);
                if (cmp != 0) return cmp;
                cmp = a.ExplicitOrder.CompareTo(b.ExplicitOrder);
                if (cmp != 0) return cmp;
                return a.OriginalIndex.CompareTo(b.OriginalIndex);
            });

            tests.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                tests.Add(items[i].Test);
            }

            if (randomOrderSeed != 0 && orderMap == null)
            {
                bool anyExplicitOrder = false;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].ExplicitOrder != int.MaxValue)
                    {
                        anyExplicitOrder = true;
                        break;
                    }
                }

                if (!anyExplicitOrder)
                {
                    var rng = new System.Random(randomOrderSeed);
                    for (int i = tests.Count - 1; i > 0; i--)
                    {
                        int j = rng.Next(i + 1);
                        var tmp = tests[i];
                        tests[i] = tests[j];
                        tests[j] = tmp;
                    }
                }
            }
        }

        private static int GetTestOrder(ITest test)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(PropertyNames.Order))
            {
                var val = test.Properties.Get(PropertyNames.Order);
                if (val is int order)
                    return order;
            }

            // ParameterizedMethodSuite inherits Order from its first child method if present.
            if (test is ParameterizedMethodSuite pms && pms.Tests.Count > 0)
            {
                var first = pms.Tests[0];
                if (first?.Properties != null && first.Properties.ContainsKey(PropertyNames.Order))
                {
                    var val = first.Properties.Get(PropertyNames.Order);
                    if (val is int order)
                        return order;
                }
            }

            return int.MaxValue;
        }

        internal static void DisposeCoroutineStack(Stack<IEnumerator> stack)
        {
            if (stack == null)
                return;

            while (stack.Count > 0)
            {
                if (stack.Pop() is IDisposable disposable)
                {
                    try { disposable.Dispose(); }
                    catch (Exception ex) { Debug.LogException(ex); }
                }
            }
        }

        internal static IEnumerator FlattenCoroutine(IEnumerator root)
        {
            if (root == null)
                yield break;

            var stack = new Stack<IEnumerator>(8);
            stack.Push(root);

            try
            {
                while (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        var finished = stack.Pop();
                        if (finished is IDisposable d)
                            d.Dispose();
                        continue;
                    }

                    var yielded = top.Current;
                    if (yielded is IEnumerator nested && !(yielded is CustomYieldInstruction))
                    {
                        stack.Push(nested);
                        continue;
                    }

                    yield return yielded;
                }
            }
            finally
            {
                DisposeCoroutineStack(stack);
            }
        }

        internal static bool StepFlattenedOnce(Stack<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext())
                {
                    if (stack.Count > 0 && ReferenceEquals(stack.Peek(), top))
                        stack.Pop();
                    if (top is IDisposable finishedDisposable)
                    {
                        try { finishedDisposable.Dispose(); }
                        catch (Exception ex) { Debug.LogException(ex); }
                    }
                    continue;
                }

                var yielded = top.Current;

                // If the stack was cleared/cancelled re-entrantly during top.MoveNext(), dispose top and yielded cleanly.
                if (stack.Count == 0 || !ReferenceEquals(stack.Peek(), top))
                {
                    if (yielded is IEnumerator && yielded is IDisposable yieldedDisposable)
                    {
                        try { yieldedDisposable.Dispose(); }
                        catch (Exception ex) { Debug.LogException(ex); }
                    }
                    if (top is IDisposable topDisposable)
                    {
                        try { topDisposable.Dispose(); }
                        catch (Exception ex) { Debug.LogException(ex); }
                    }
                    return false;
                }

                if (yielded is CustomYieldInstruction customYield)
                {
                    if (customYield.keepWaiting)
                        return true;
                    continue;
                }
                if (yielded is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }

                return true;
            }
            return false;
        }

        internal static void DrainSynchronously(IEnumerator root)
        {
            if (root == null)
                return;

            var stack = new Stack<IEnumerator>(8);
            stack.Push(root);
            try
            {
                while (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        if (stack.Count > 0 && ReferenceEquals(stack.Peek(), top))
                            stack.Pop();
                        if (top is IDisposable finishedDisposable)
                        {
                            try { finishedDisposable.Dispose(); }
                            catch (Exception ex) { Debug.LogException(ex); }
                        }
                        continue;
                    }

                    var yielded = top.Current;
                    if (stack.Count == 0 || !ReferenceEquals(stack.Peek(), top))
                    {
                        if (yielded is IEnumerator && yielded is IDisposable yieldedDisposable)
                        {
                            try { yieldedDisposable.Dispose(); }
                            catch (Exception ex) { Debug.LogException(ex); }
                        }
                        if (top is IDisposable topDisposable)
                        {
                            try { topDisposable.Dispose(); }
                            catch (Exception ex) { Debug.LogException(ex); }
                        }
                        break;
                    }

                    if (yielded is CustomYieldInstruction customYield)
                    {
                        if (customYield.keepWaiting)
                        {
                            int guard = 0;
                            while (customYield.keepWaiting && guard++ < 10000) { }
                        }
                        continue;
                    }
                    if (yielded is IEnumerator nested)
                    {
                        stack.Push(nested);
                    }
                }
            }
            finally
            {
                DisposeCoroutineStack(stack);
            }
        }

        public IEnumerator ExecuteSuiteCoroutine(TestSuite rootSuite)
        {
            if (rootSuite == null)
                yield break;

            DiscoverAssemblyCallbacks();

            NotifyRunStarted(rootSuite);

            m_PreRunContext = TestExecutionContext.CurrentContext;
            m_ContextCaptured = true;
            TestResult rootResult = null;
            using (var logScope = new LogScope())
            {
                m_ActiveLogScope = logScope;
                try
                {
                    yield return ExecuteNodeCoroutine(rootSuite, null, null, logScope, r => rootResult = r);
                }
                finally
                {
                    m_ActiveLogScope = null;
                    RestorePreRunContext();
                }
            }

            RootResult = rootResult ?? rootSuite.MakeTestResult();
            NotifyRunFinished(RootResult);
        }

        private IEnumerator ExecuteNodeCoroutine(
            ITest node,
            object fixtureInstance,
            FixtureLifecycleHooks fixtureHooks,
            LogScope logScope,
            Action<TestResult> onResult)
        {
            if (m_Cancelled)
            {
                var cancelledResult = MakeCancelledResult(node);
                onResult?.Invoke(cancelledResult);
                yield break;
            }

            if (node is TestFixture fixtureSuite)
            {
                yield return ExecuteFixtureCoroutine(fixtureSuite, logScope, onResult);
                yield break;
            }

            if (node is SetUpFixture setupFixture)
            {
                yield return ExecuteSetUpFixtureCoroutine(setupFixture, logScope, onResult);
                yield break;
            }

            if (node is TestSuite suite)
            {
                var suiteResult = new TestSuiteResult(suite);
                var startTime = DateTime.UtcNow;
                var sw = Stopwatch.StartNew();
                suiteResult.StartTime = startTime;

                NotifyTestStarted(suite);

                if (suite.RunState == RunState.NotRunnable || suite.RunState == RunState.Skipped || suite.RunState == RunState.Ignored)
                {
                    ApplyNonRunnableState(suite, suiteResult);
                }
                else
                {
                    var children = suite.Tests;
                    for (int i = 0; i < children.Count; i++)
                    {
                        if (m_Cancelled)
                            break;

                        TestResult childResult = null;
                        yield return ExecuteNodeCoroutine(children[i], fixtureInstance, fixtureHooks, logScope, r => childResult = r);
                        if (childResult != null)
                        {
                            suiteResult.AddResult(childResult);
                        }
                    }

                    if (suiteResult.FailCount == 0 && suiteResult.ResultState.Status == TestStatus.Inconclusive && suiteResult.PassCount > 0)
                    {
                        suiteResult.SetResult(ResultState.Success);
                    }
                    else if (suiteResult.PassCount == 0 && suiteResult.FailCount == 0 && suiteResult.SkipCount == 0 && suiteResult.InconclusiveCount == 0)
                    {
                        suiteResult.SetResult(ResultState.Success);
                    }
                }

                sw.Stop();
                suiteResult.EndTime = DateTime.UtcNow;
                suiteResult.Duration = sw.Elapsed.TotalSeconds;

                NotifyTestFinished(suiteResult);
                onResult?.Invoke(suiteResult);
                yield break;
            }

            if (node is TestMethod testMethod)
            {
                yield return ExecuteTestMethodCoroutine(testMethod, fixtureInstance, fixtureHooks, logScope, onResult);
            }
        }

        private IEnumerator ExecuteSetUpFixtureCoroutine(
            SetUpFixture setupFixture,
            LogScope logScope,
            Action<TestResult> onResult)
        {
            var suiteResult = new TestSuiteResult(setupFixture);
            var startTime = DateTime.UtcNow;
            var sw = Stopwatch.StartNew();
            suiteResult.StartTime = startTime;

            NotifyTestStarted(setupFixture);

            if (setupFixture.RunState == RunState.NotRunnable || setupFixture.RunState == RunState.Skipped || setupFixture.RunState == RunState.Ignored)
            {
                ApplyNonRunnableState(setupFixture, suiteResult);
                sw.Stop();
                suiteResult.EndTime = DateTime.UtcNow;
                suiteResult.Duration = sw.Elapsed.TotalSeconds;
                NotifyTestFinished(suiteResult);
                onResult?.Invoke(suiteResult);
                yield break;
            }

            Type fixtureType = setupFixture.TypeInfo?.Type;
            object instance = setupFixture.Fixture;
            Exception constructionError = null;
            if (instance == null && fixtureType != null && !fixtureType.IsAbstract)
            {
                try
                {
                    instance = Activator.CreateInstance(fixtureType);
                    setupFixture.Fixture = instance;
                }
                catch (Exception ex)
                {
                    constructionError = UnwrapTargetInvocation(ex);
                }
            }

            if (constructionError != null)
            {
                suiteResult.RecordException(constructionError, FailureSite.SetUp);
                MarkChildTestsError(setupFixture, suiteResult, constructionError, FailureSite.SetUp);
                sw.Stop();
                suiteResult.EndTime = DateTime.UtcNow;
                suiteResult.Duration = sw.Elapsed.TotalSeconds;
                NotifyTestFinished(suiteResult);
                onResult?.Invoke(suiteResult);
                yield break;
            }

            var hooks = FixtureLifecycleHooks.ForType(fixtureType);
            var prevCtx = TestExecutionContext.CurrentContext;
            var ctx = new TestExecutionContext
            {
                CurrentTest = setupFixture,
                CurrentResult = suiteResult,
                TestObject = instance,
                StartTime = startTime,
                StartTicks = Stopwatch.GetTimestamp()
            };
            ctx.EstablishExecutionEnvironment();

            Exception setUpError = null;
            for (int i = 0; i < hooks.UnityOneTimeSetUps.Count && setUpError == null; i++)
            {
                yield return RunLifecycleCoroutine(hooks.UnityOneTimeSetUps[i], instance, ex => setUpError = ex);
            }
            for (int i = 0; i < hooks.OneTimeSetUps.Count && setUpError == null; i++)
            {
                try
                {
                    hooks.OneTimeSetUps[i].Invoke(hooks.OneTimeSetUps[i].IsStatic ? null : instance, null);
                }
                catch (Exception ex)
                {
                    setUpError = UnwrapTargetInvocation(ex);
                }
            }

            if (setUpError != null)
            {
                RecordLifecycleException(suiteResult, setUpError, FailureSite.SetUp);
                MarkChildTestsError(setupFixture, suiteResult, setUpError, FailureSite.SetUp);
            }
            else
            {
                var children = setupFixture.Tests;
                for (int i = 0; i < children.Count; i++)
                {
                    if (m_Cancelled)
                        break;

                    TestResult childResult = null;
                    yield return ExecuteNodeCoroutine(children[i], null, null, logScope, r => childResult = r);
                    if (childResult != null)
                        suiteResult.AddResult(childResult);
                }
            }

            ctx.EstablishExecutionEnvironment();
            for (int i = 0; i < hooks.OneTimeTearDowns.Count; i++)
            {
                try
                {
                    hooks.OneTimeTearDowns[i].Invoke(hooks.OneTimeTearDowns[i].IsStatic ? null : instance, null);
                }
                catch (Exception ex)
                {
                    RecordLifecycleException(suiteResult, UnwrapTargetInvocation(ex), FailureSite.TearDown);
                }
            }
            for (int i = 0; i < hooks.UnityOneTimeTearDowns.Count; i++)
            {
                Exception tdEx = null;
                yield return RunLifecycleCoroutine(hooks.UnityOneTimeTearDowns[i], instance, ex => tdEx = ex);
                if (tdEx != null)
                    RecordLifecycleException(suiteResult, tdEx, FailureSite.TearDown);
            }

            if (instance is IDisposable disposable)
            {
                try { disposable.Dispose(); }
                catch (Exception ex) { RecordLifecycleException(suiteResult, ex, FailureSite.TearDown); }
            }

            if (prevCtx != null)
                prevCtx.EstablishExecutionEnvironment();
            else
                TestExecutionContext.ClearCurrentContext();

            if (suiteResult.FailCount == 0 && suiteResult.ResultState.Status == TestStatus.Inconclusive)
                suiteResult.SetResult(ResultState.Success);

            sw.Stop();
            suiteResult.EndTime = DateTime.UtcNow;
            suiteResult.Duration = sw.Elapsed.TotalSeconds;

            NotifyTestFinished(suiteResult);
            onResult?.Invoke(suiteResult);
        }

        private IEnumerator ExecuteFixtureCoroutine(
            TestFixture fixture,
            LogScope logScope,
            Action<TestResult> onResult)
        {
            var suiteResult = new TestSuiteResult(fixture);
            var startTime = DateTime.UtcNow;
            var sw = Stopwatch.StartNew();
            suiteResult.StartTime = startTime;

            NotifyTestStarted(fixture);

            if (fixture.RunState == RunState.NotRunnable || fixture.RunState == RunState.Skipped || fixture.RunState == RunState.Ignored)
            {
                ApplyNonRunnableState(fixture, suiteResult);
                sw.Stop();
                suiteResult.EndTime = DateTime.UtcNow;
                suiteResult.Duration = sw.Elapsed.TotalSeconds;
                NotifyTestFinished(suiteResult);
                onResult?.Invoke(suiteResult);
                yield break;
            }

            Type fixtureType = fixture.TypeInfo?.Type;
            object instance = fixture.Fixture;
            Exception constructionError = null;
            if (instance == null && fixtureType != null && !fixtureType.IsAbstract)
            {
                try
                {
                    instance = fixture.Arguments != null && fixture.Arguments.Length > 0
                        ? Activator.CreateInstance(fixtureType, fixture.Arguments)
                        : Activator.CreateInstance(fixtureType);
                    fixture.Fixture = instance;
                }
                catch (Exception ex)
                {
                    constructionError = UnwrapTargetInvocation(ex);
                }
            }

            if (constructionError != null)
            {
                suiteResult.RecordException(constructionError, FailureSite.SetUp);
                MarkChildTestsError(fixture, suiteResult, constructionError, FailureSite.SetUp);
                sw.Stop();
                suiteResult.EndTime = DateTime.UtcNow;
                suiteResult.Duration = sw.Elapsed.TotalSeconds;
                NotifyTestFinished(suiteResult);
                onResult?.Invoke(suiteResult);
                yield break;
            }

            var hooks = FixtureLifecycleHooks.ForType(fixtureType);
            var prevCtx = TestExecutionContext.CurrentContext;
            var fixtureCtx = new TestExecutionContext
            {
                CurrentTest = fixture,
                CurrentResult = suiteResult,
                TestObject = instance,
                StartTime = startTime,
                StartTicks = Stopwatch.GetTimestamp()
            };
            fixtureCtx.EstablishExecutionEnvironment();

            Exception oneTimeSetUpException = null;

            // Step 1: [UnityOneTimeSetUp] (coroutine, base-first)
            for (int i = 0; i < hooks.UnityOneTimeSetUps.Count && oneTimeSetUpException == null; i++)
            {
                yield return RunLifecycleCoroutine(hooks.UnityOneTimeSetUps[i], instance, ex => oneTimeSetUpException = ex);
            }

            // Step 2: [OneTimeSetUp] (sync, base-first)
            for (int i = 0; i < hooks.OneTimeSetUps.Count && oneTimeSetUpException == null; i++)
            {
                try
                {
                    hooks.OneTimeSetUps[i].Invoke(hooks.OneTimeSetUps[i].IsStatic ? null : instance, null);
                }
                catch (Exception ex)
                {
                    oneTimeSetUpException = UnwrapTargetInvocation(ex);
                }
            }

            if (oneTimeSetUpException != null)
            {
                RecordLifecycleException(suiteResult, oneTimeSetUpException, FailureSite.SetUp);
                MarkChildTestsError(fixture, suiteResult, oneTimeSetUpException, FailureSite.SetUp);
            }
            else
            {
                var children = fixture.Tests;
                for (int i = 0; i < children.Count; i++)
                {
                    if (m_Cancelled)
                        break;

                    TestResult childResult = null;
                    yield return ExecuteNodeCoroutine(children[i], instance, hooks, logScope, r => childResult = r);
                    if (childResult != null)
                    {
                        suiteResult.AddResult(childResult);
                    }
                }
            }

            // Step 10: [OneTimeTearDown] (sync, derived-first) — always executes
            fixtureCtx.EstablishExecutionEnvironment();
            for (int i = 0; i < hooks.OneTimeTearDowns.Count; i++)
            {
                try
                {
                    hooks.OneTimeTearDowns[i].Invoke(hooks.OneTimeTearDowns[i].IsStatic ? null : instance, null);
                }
                catch (Exception ex)
                {
                    RecordLifecycleException(suiteResult, UnwrapTargetInvocation(ex), FailureSite.TearDown);
                }
            }

            // Step 11: [UnityOneTimeTearDown] (coroutine, derived-first) — always executes
            for (int i = 0; i < hooks.UnityOneTimeTearDowns.Count; i++)
            {
                Exception tdEx = null;
                yield return RunLifecycleCoroutine(hooks.UnityOneTimeTearDowns[i], instance, ex => tdEx = ex);
                if (tdEx != null)
                {
                    RecordLifecycleException(suiteResult, tdEx, FailureSite.TearDown);
                }
            }

            if (instance is IDisposable disposable)
            {
                try { disposable.Dispose(); }
                catch (Exception ex) { RecordLifecycleException(suiteResult, ex, FailureSite.TearDown); }
            }

            if (prevCtx != null)
                prevCtx.EstablishExecutionEnvironment();
            else
                TestExecutionContext.ClearCurrentContext();

            if (suiteResult.FailCount == 0 && suiteResult.ResultState.Status == TestStatus.Inconclusive && suiteResult.PassCount > 0)
            {
                suiteResult.SetResult(ResultState.Success);
            }
            else if (suiteResult.PassCount == 0 && suiteResult.FailCount == 0 && suiteResult.SkipCount == 0 && suiteResult.InconclusiveCount == 0 && suiteResult.ResultState.Status == TestStatus.Inconclusive)
            {
                suiteResult.SetResult(ResultState.Success);
            }

            sw.Stop();
            suiteResult.EndTime = DateTime.UtcNow;
            suiteResult.Duration = sw.Elapsed.TotalSeconds;

            NotifyTestFinished(suiteResult);
            onResult?.Invoke(suiteResult);
        }

        private IEnumerator ExecuteTestMethodCoroutine(
            TestMethod testMethod,
            object fixtureInstance,
            FixtureLifecycleHooks hooks,
            LogScope logScope,
            Action<TestResult> onResult)
        {
            int maxAttempts = 1 + m_RetryCount;
            int totalRepeats = 1 + m_RepeatCount;
            TestCaseResult finalResult = null;

            for (int repeat = 0; repeat < totalRepeats; repeat++)
            {
                for (int retry = 0; retry < maxAttempts; retry++)
                {
                    if (m_Cancelled)
                        break;

                    testMethod.Properties.Set(TestExtensions.RetryIterationProperty, retry);
                    testMethod.Properties.Set(TestExtensions.RepeatIterationProperty, repeat);

                    TestCaseResult attemptResult = null;
                    yield return ExecuteSingleTestAttemptCoroutine(testMethod, fixtureInstance, hooks, logScope, r => attemptResult = r);
                    finalResult = attemptResult;

                    if (finalResult != null && finalResult.ResultState.Status != TestStatus.Failed)
                        break;
                }

                if (finalResult != null && finalResult.ResultState.Status == TestStatus.Failed)
                    break;
            }

            onResult?.Invoke(finalResult);
        }

        private IEnumerator ExecuteSingleTestAttemptCoroutine(
            TestMethod testMethod,
            object fixtureInstance,
            FixtureLifecycleHooks hooks,
            LogScope logScope,
            Action<TestCaseResult> onResult)
        {
            var result = new TestCaseResult(testMethod);
            var startTime = DateTime.UtcNow;
            var sw = Stopwatch.StartNew();
            result.StartTime = startTime;

            // Reset LogAssert / LogScope BEFORE firing TestStarted or running test hooks
            logScope.ResetForTest();

            NotifyTestStarted(testMethod);

            if (testMethod.RunState == RunState.NotRunnable || testMethod.RunState == RunState.Skipped || testMethod.RunState == RunState.Ignored)
            {
                ApplyNonRunnableState(testMethod, result);
                sw.Stop();
                result.EndTime = DateTime.UtcNow;
                result.Duration = sw.Elapsed.TotalSeconds;
                NotifyTestFinished(result);
                onResult?.Invoke(result);
                yield break;
            }

            // Check [ParametrizedIgnore]
            var methodInfo = testMethod.Method?.MethodInfo;
            if (methodInfo != null)
            {
                var paramIgnores = methodInfo.GetCustomAttributes<ParametrizedIgnoreAttribute>(true);
                var testArgs = testMethod.parms?.Arguments;
                foreach (var pi in paramIgnores)
                {
                    if (pi.MatchesArguments(testArgs))
                    {
                        result.SetResult(ResultState.Ignored, pi.Reason ?? string.Empty);
                        sw.Stop();
                        result.EndTime = DateTime.UtcNow;
                        result.Duration = sw.Elapsed.TotalSeconds;
                        NotifyTestFinished(result);
                        onResult?.Invoke(result);
                        yield break;
                    }
                }
            }

            var prevCtx = TestExecutionContext.CurrentContext;
            var ctx = new TestExecutionContext
            {
                CurrentTest = testMethod,
                CurrentResult = result,
                TestObject = fixtureInstance,
                StartTime = startTime,
                StartTicks = Stopwatch.GetTimestamp()
            };
            ctx.EstablishExecutionEnvironment();

            var outerActions = CollectOuterUnityTestActions(testMethod);
            bool mustExpectAllLogs = ResolveMustExpectAllLogs(testMethod);

            Exception failure = null;
            FailureSite failureSite = FailureSite.Test;

            // Step 3: IOuterUnityTestAction.BeforeTest(test)
            for (int i = 0; i < outerActions.Count && failure == null; i++)
            {
                IEnumerator beforeEnum = null;
                try
                {
                    beforeEnum = outerActions[i].BeforeTest(testMethod);
                }
                catch (Exception ex)
                {
                    failure = UnwrapTargetInvocation(ex);
                    failureSite = FailureSite.SetUp;
                }

                if (beforeEnum != null && failure == null)
                {
                    yield return StepEnumeratorSafely(beforeEnum, ex =>
                    {
                        failure = ex;
                        failureSite = FailureSite.SetUp;
                    });
                }
            }

            // Step 4: [UnitySetUp] (coroutine, base-first)
            if (hooks != null)
            {
                for (int i = 0; i < hooks.UnitySetUps.Count && failure == null; i++)
                {
                    yield return RunLifecycleCoroutine(hooks.UnitySetUps[i], fixtureInstance, ex =>
                    {
                        failure = ex;
                        failureSite = FailureSite.SetUp;
                    });
                }

                // Step 5: [SetUp] (sync, base-first)
                for (int i = 0; i < hooks.SetUps.Count && failure == null; i++)
                {
                    try
                    {
                        hooks.SetUps[i].Invoke(hooks.SetUps[i].IsStatic ? null : fixtureInstance, null);
                    }
                    catch (Exception ex)
                    {
                        failure = UnwrapTargetInvocation(ex);
                        failureSite = FailureSite.SetUp;
                    }
                }
            }

            // Step 6: Test Body ([Test] or [UnityTest])
            if (failure == null && methodInfo != null)
            {
                object target = methodInfo.IsStatic ? null : fixtureInstance;
                object[] invokeArgs = PrepareMethodArguments(methodInfo, testMethod.parms?.Arguments);

                if (methodInfo.ReturnType == typeof(IEnumerator))
                {
                    IEnumerator bodyEnum = null;
                    try
                    {
                        bodyEnum = (IEnumerator)methodInfo.Invoke(target, invokeArgs);
                    }
                    catch (Exception ex)
                    {
                        failure = UnwrapTargetInvocation(ex);
                        failureSite = FailureSite.Test;
                    }

                    if (bodyEnum != null && failure == null)
                    {
                        yield return StepEnumeratorSafely(bodyEnum, ex =>
                        {
                            failure = ex;
                            failureSite = FailureSite.Test;
                        });
                    }
                }
                else
                {
                    try
                    {
                        object ret = methodInfo.Invoke(target, invokeArgs);
                        if (testMethod.parms != null && testMethod.parms.HasExpectedResult)
                        {
                            Assert.AreEqual(testMethod.parms.ExpectedResult, ret);
                        }
                    }
                    catch (Exception ex)
                    {
                        failure = UnwrapTargetInvocation(ex);
                        failureSite = FailureSite.Test;
                    }
                }
            }

            if (failure != null)
            {
                RecordLifecycleException(result, failure, failureSite);
            }

            // Step 7: [TearDown] (sync, derived-first) — ALWAYS executes
            if (hooks != null)
            {
                for (int i = 0; i < hooks.TearDowns.Count; i++)
                {
                    try
                    {
                        hooks.TearDowns[i].Invoke(hooks.TearDowns[i].IsStatic ? null : fixtureInstance, null);
                    }
                    catch (Exception ex)
                    {
                        RecordLifecycleException(result, UnwrapTargetInvocation(ex), FailureSite.TearDown);
                    }
                }

                // Step 8: [UnityTearDown] (coroutine, derived-first) — ALWAYS executes
                for (int i = 0; i < hooks.UnityTearDowns.Count; i++)
                {
                    Exception tdEx = null;
                    yield return RunLifecycleCoroutine(hooks.UnityTearDowns[i], fixtureInstance, ex => tdEx = ex);
                    if (tdEx != null)
                    {
                        RecordLifecycleException(result, tdEx, FailureSite.TearDown);
                    }
                }
            }

            // Step 9: IOuterUnityTestAction.AfterTest(test) (reverse order) — ALWAYS executes
            for (int i = outerActions.Count - 1; i >= 0; i--)
            {
                IEnumerator afterEnum = null;
                try
                {
                    afterEnum = outerActions[i].AfterTest(testMethod);
                }
                catch (Exception ex)
                {
                    RecordLifecycleException(result, UnwrapTargetInvocation(ex), FailureSite.TearDown);
                }

                if (afterEnum != null)
                {
                    Exception afterEx = null;
                    yield return StepEnumeratorSafely(afterEnum, ex => afterEx = ex);
                    if (afterEx != null)
                    {
                        RecordLifecycleException(result, afterEx, FailureSite.TearDown);
                    }
                }
            }

            // LogScope post-test verification
            if (result.ResultState.Status != TestStatus.Failed && result.ResultState.Status != TestStatus.Skipped)
            {
                if (logScope.TryGetFailingLog(out var failingLog))
                {
                    RecordLifecycleException(result, new UnhandledLogMessageException(failingLog.LogType, failingLog.Message), FailureSite.Test);
                }
                else if (mustExpectAllLogs && logScope.TryGetUnexpectedLog(out var unexpectedLog))
                {
                    RecordLifecycleException(result, new UnhandledLogMessageException(unexpectedLog.LogType, unexpectedLog.Message), FailureSite.Test);
                }
                else if (logScope.TryGetUnfulfilledExpectedLog(out var unfulfilled))
                {
                    result.SetResult(ResultState.Failure, $"Expected log message was not received: {unfulfilled}");
                }
            }

            if (result.ResultState.Status == TestStatus.Inconclusive && failure == null)
            {
                result.SetResult(ResultState.Success);
            }

            // Append captured logs to result.Output
            string logOut = logScope.GetCapturedOutput();
            if (!string.IsNullOrEmpty(logOut))
            {
                result.OutWriter.WriteLine(logOut);
            }

            if (prevCtx != null)
                prevCtx.EstablishExecutionEnvironment();
            else
                TestExecutionContext.ClearCurrentContext();

            sw.Stop();
            result.EndTime = DateTime.UtcNow;
            result.Duration = sw.Elapsed.TotalSeconds;

            NotifyTestFinished(result);
            onResult?.Invoke(result);
        }

        private IEnumerator RunLifecycleCoroutine(MethodInfo method, object target, Action<Exception> onError)
        {
            IEnumerator routine = null;
            try
            {
                routine = method.Invoke(method.IsStatic ? null : target, null) as IEnumerator;
            }
            catch (Exception ex)
            {
                onError?.Invoke(UnwrapTargetInvocation(ex));
                yield break;
            }

            if (routine != null)
            {
                yield return StepEnumeratorSafely(routine, onError);
            }
        }

        private IEnumerator StepEnumeratorSafely(IEnumerator root, Action<Exception> onError)
        {
            var stack = new Stack<IEnumerator>(4);
            stack.Push(root);

            try
            {
                while (stack.Count > 0)
                {
                    if (m_Cancelled)
                        yield break;

                    var top = stack.Peek();
                    bool moved;
                    try
                    {
                        moved = top.MoveNext();
                    }
                    catch (Exception ex)
                    {
                        onError?.Invoke(UnwrapTargetInvocation(ex));
                        yield break;
                    }

                    if (!moved)
                    {
                        var finished = stack.Pop();
                        if (finished is IDisposable finishedDisposable)
                        {
                            try { finishedDisposable.Dispose(); }
                            catch (Exception ex)
                            {
                                onError?.Invoke(UnwrapTargetInvocation(ex));
                                yield break;
                            }
                        }
                        continue;
                    }

                    object yielded;
                    try
                    {
                        yielded = top.Current;
                    }
                    catch (Exception ex)
                    {
                        onError?.Invoke(UnwrapTargetInvocation(ex));
                        yield break;
                    }

                    if (yielded == null)
                    {
                        yield return null;
                    }
                    else if (yielded is IEditModeTestYieldInstruction editYield)
                    {
                        IEnumerator performEnum = null;
                        try
                        {
                            performEnum = editYield.Perform();
                        }
                        catch (Exception ex)
                        {
                            onError?.Invoke(UnwrapTargetInvocation(ex));
                            yield break;
                        }

                        if (performEnum != null)
                            stack.Push(performEnum);
                    }
                    else if (yielded is CustomYieldInstruction customYield)
                    {
                        if (m_IsPlayMode)
                        {
                            yield return customYield;
                        }
                        else
                        {
                            while (true)
                            {
                                bool waiting;
                                try
                                {
                                    waiting = customYield.keepWaiting;
                                }
                                catch (Exception ex)
                                {
                                    onError?.Invoke(UnwrapTargetInvocation(ex));
                                    yield break;
                                }
                                if (!waiting || m_Cancelled)
                                    break;
                                yield return null;
                            }
                        }
                    }
                    else if (yielded is YieldInstruction yieldInstruction)
                    {
                        yield return yieldInstruction;
                    }
                    else if (yielded is IEnumerator nested)
                    {
                        stack.Push(nested);
                    }
                    else
                    {
                        yield return yielded;
                    }
                }
            }
            finally
            {
                while (stack.Count > 0)
                {
                    if (stack.Pop() is IDisposable d)
                    {
                        try { d.Dispose(); }
                        catch (Exception disposeEx) { Debug.LogException(disposeEx); }
                    }
                }
            }
        }

        private static object[] PrepareMethodArguments(MethodInfo method, object[] rawArgs)
        {
            var parameters = method.GetParameters();
            if (parameters.Length == 0)
                return null;

            if (rawArgs != null && rawArgs.Length == parameters.Length)
                return rawArgs;

            var args = new object[parameters.Length];
            int count = rawArgs != null ? Math.Min(rawArgs.Length, parameters.Length) : 0;
            for (int i = 0; i < count; i++)
                args[i] = rawArgs[i];
            for (int i = count; i < parameters.Length; i++)
                args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
            return args;
        }

        private static List<IOuterUnityTestAction> CollectOuterUnityTestActions(TestMethod testMethod)
        {
            var actions = new List<IOuterUnityTestAction>();
            var mi = testMethod.Method?.MethodInfo;
            var fixtureType = testMethod.TypeInfo?.Type ?? mi?.DeclaringType;
            var assembly = fixtureType?.Assembly ?? mi?.DeclaringType?.Assembly;

            if (assembly != null)
            {
                var asmAttrs = assembly.GetCustomAttributes(typeof(IOuterUnityTestAction), false);
                for (int i = 0; i < asmAttrs.Length; i++)
                {
                    if (asmAttrs[i] is IOuterUnityTestAction act)
                        actions.Add(act);
                }
            }

            if (fixtureType != null)
            {
                var typeAttrs = fixtureType.GetCustomAttributes(typeof(IOuterUnityTestAction), true);
                for (int i = 0; i < typeAttrs.Length; i++)
                {
                    if (typeAttrs[i] is IOuterUnityTestAction act)
                        actions.Add(act);
                }
            }

            if (mi != null)
            {
                var methodAttrs = mi.GetCustomAttributes(typeof(IOuterUnityTestAction), true);
                for (int i = 0; i < methodAttrs.Length; i++)
                {
                    if (methodAttrs[i] is IOuterUnityTestAction act)
                        actions.Add(act);
                }
            }

            return actions;
        }

        private static bool ResolveMustExpectAllLogs(TestMethod testMethod)
        {
            var mi = testMethod.Method?.MethodInfo;
            var fixtureType = testMethod.TypeInfo?.Type ?? mi?.DeclaringType;
            if (mi != null)
            {
                var methodAttr = mi.GetCustomAttribute<TestMustExpectAllLogsAttribute>(true);
                if (methodAttr != null)
                    return methodAttr.MustExpect;
            }

            if (fixtureType != null)
            {
                var typeAttr = fixtureType.GetCustomAttribute<TestMustExpectAllLogsAttribute>(true);
                if (typeAttr != null)
                    return typeAttr.MustExpect;

                var asmAttr = fixtureType.Assembly.GetCustomAttribute<TestMustExpectAllLogsAttribute>();
                if (asmAttr != null)
                    return asmAttr.MustExpect;
            }

            return false;
        }

        private static void RecordLifecycleException(TestResult result, Exception ex, FailureSite site)
        {
            if (ex is SuccessException successEx)
            {
                if (result.ResultState.Status != TestStatus.Failed)
                    result.SetResult(ResultState.Success, successEx.Message);
                return;
            }

            if (ex is IgnoreException ignoreEx)
            {
                if (result.ResultState.Status != TestStatus.Failed)
                    result.SetResult(ResultState.Ignored, ignoreEx.Message);
                return;
            }

            if (ex is InconclusiveException incEx)
            {
                if (result.ResultState.Status != TestStatus.Failed)
                    result.SetResult(ResultState.Inconclusive, incEx.Message);
                return;
            }

            if (site == FailureSite.TearDown && result.ResultState.Status == TestStatus.Failed)
            {
                string combinedMessage = string.IsNullOrEmpty(result.Message)
                    ? $"TearDown : {ex.Message}"
                    : $"{result.Message}\nTearDown : {ex.Message}";
                string combinedStack = string.IsNullOrEmpty(result.StackTrace)
                    ? ex.StackTrace
                    : string.IsNullOrEmpty(ex.StackTrace) ? result.StackTrace : $"{result.StackTrace}\n--TearDown\n{ex.StackTrace}";
                result.SetResult(result.ResultState, combinedMessage, combinedStack);
                return;
            }

            if (ex is ResultStateException rse)
            {
                result.SetResult(rse.ResultState.WithSite(site), rse.Message, rse.StackTrace);
                return;
            }

            result.RecordException(ex, site);
        }

        private static void ApplyNonRunnableState(ITest test, TestResult result)
        {
            string reason = test.GetSkipReason() ?? string.Empty;
            switch (test.RunState)
            {
                case RunState.Ignored:
                    result.SetResult(ResultState.Ignored, reason);
                    break;
                case RunState.Skipped:
                case RunState.Explicit:
                    result.SetResult(ResultState.Skipped, reason);
                    break;
                case RunState.NotRunnable:
                    result.SetResult(ResultState.NotRunnable, reason);
                    break;
            }
        }

        private static void MarkChildTestsError(TestSuite parent, TestSuiteResult parentResult, Exception ex, FailureSite site)
        {
            var children = parent.Tests;
            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child is TestSuite childSuite)
                {
                    var csr = new TestSuiteResult(childSuite);
                    csr.RecordException(ex, site);
                    MarkChildTestsError(childSuite, csr, ex, site);
                    parentResult.AddResult(csr);
                }
                else if (child is TestMethod tm)
                {
                    var tcr = new TestCaseResult(tm);
                    tcr.RecordException(ex, site);
                    parentResult.AddResult(tcr);
                }
            }
        }

        private static TestResult MakeCancelledResult(ITest node)
        {
            TestResult r = node is TestSuite s ? (TestResult)new TestSuiteResult(s) : new TestCaseResult((TestMethod)node);
            r.SetResult(ResultState.Cancelled, "Test run was cancelled.");
            return r;
        }

        private static Exception UnwrapTargetInvocation(Exception ex)
        {
            while (ex is TargetInvocationException tie && tie.InnerException != null)
            {
                ex = tie.InnerException;
            }
            return ex;
        }

        private void DiscoverAssemblyCallbacks()
        {
            m_AssemblyCallbacks.Clear();
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var asm = assemblies[i];
                if (asm.IsDynamic)
                    continue;

                object[] attrs;
                try
                {
                    attrs = asm.GetCustomAttributes(typeof(TestRunCallbackAttribute), false);
                }
                catch
                {
                    continue;
                }

                for (int j = 0; j < attrs.Length; j++)
                {
                    if (attrs[j] is TestRunCallbackAttribute cbAttr)
                    {
                        try
                        {
                            var cb = cbAttr.ConstructCallback();
                            if (cb != null)
                                m_AssemblyCallbacks.Add(cb);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogException(ex);
                        }
                    }
                }
            }
        }

        private void NotifyRunStarted(ITest root)
        {
            for (int i = 0; i < m_AssemblyCallbacks.Count; i++)
            {
                try { m_AssemblyCallbacks[i].RunStarted(root); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            m_OnRunStarted?.Invoke(root);
        }

        private void NotifyTestStarted(ITest test)
        {
            for (int i = 0; i < m_AssemblyCallbacks.Count; i++)
            {
                try { m_AssemblyCallbacks[i].TestStarted(test); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            m_OnTestStarted?.Invoke(test);
        }

        private void NotifyTestFinished(ITestResult result)
        {
            for (int i = 0; i < m_AssemblyCallbacks.Count; i++)
            {
                try { m_AssemblyCallbacks[i].TestFinished(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            m_OnTestFinished?.Invoke(result);
        }

        private void NotifyRunFinished(ITestResult result)
        {
            for (int i = 0; i < m_AssemblyCallbacks.Count; i++)
            {
                try { m_AssemblyCallbacks[i].RunFinished(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            m_OnRunFinished?.Invoke(result);
        }

        private sealed class FixtureLifecycleHooks
        {
            public readonly List<MethodInfo> UnityOneTimeSetUps = new List<MethodInfo>();
            public readonly List<MethodInfo> OneTimeSetUps = new List<MethodInfo>();
            public readonly List<MethodInfo> UnitySetUps = new List<MethodInfo>();
            public readonly List<MethodInfo> SetUps = new List<MethodInfo>();
            public readonly List<MethodInfo> TearDowns = new List<MethodInfo>();
            public readonly List<MethodInfo> UnityTearDowns = new List<MethodInfo>();
            public readonly List<MethodInfo> OneTimeTearDowns = new List<MethodInfo>();
            public readonly List<MethodInfo> UnityOneTimeTearDowns = new List<MethodInfo>();

            public static FixtureLifecycleHooks ForType(Type fixtureType)
            {
                var hooks = new FixtureLifecycleHooks();
                if (fixtureType == null)
                    return hooks;

                // Collect inheritance chain base-first
                var chain = new List<Type>();
                for (var t = fixtureType; t != null && t != typeof(object); t = t.BaseType)
                {
                    chain.Add(t);
                }
                chain.Reverse();

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

                static void AddDeduplicated(List<MethodInfo> list, Dictionary<MethodInfo, int> baseIndexMap, MethodInfo candidate)
                {
                    var baseDef = candidate.GetBaseDefinition();
                    if (baseIndexMap.TryGetValue(baseDef, out int existingIdx))
                    {
                        // Replace base method with most-derived override in place to avoid double invocation
                        list[existingIdx] = candidate;
                    }
                    else
                    {
                        baseIndexMap[baseDef] = list.Count;
                        list.Add(candidate);
                    }
                }

                var uotsMap = new Dictionary<MethodInfo, int>();
                var otsMap = new Dictionary<MethodInfo, int>();
                var usMap = new Dictionary<MethodInfo, int>();
                var sMap = new Dictionary<MethodInfo, int>();
                var tdMap = new Dictionary<MethodInfo, int>();
                var utdMap = new Dictionary<MethodInfo, int>();
                var otdMap = new Dictionary<MethodInfo, int>();
                var uotdMap = new Dictionary<MethodInfo, int>();

                for (int c = 0; c < chain.Count; c++)
                {
                    var methods = chain[c].GetMethods(flags);
                    for (int m = 0; m < methods.Length; m++)
                    {
                        var mi = methods[m];
                        if (mi.GetParameters().Length != 0)
                            continue;

                        if (mi.IsDefined(typeof(UnityOneTimeSetUpAttribute), true))
                            AddDeduplicated(hooks.UnityOneTimeSetUps, uotsMap, mi);
                        if (mi.IsDefined(typeof(OneTimeSetUpAttribute), true))
                            AddDeduplicated(hooks.OneTimeSetUps, otsMap, mi);
                        if (mi.IsDefined(typeof(UnitySetUpAttribute), true))
                            AddDeduplicated(hooks.UnitySetUps, usMap, mi);
                        if (mi.IsDefined(typeof(SetUpAttribute), true))
                            AddDeduplicated(hooks.SetUps, sMap, mi);
                        if (mi.IsDefined(typeof(TearDownAttribute), true))
                            AddDeduplicated(hooks.TearDowns, tdMap, mi);
                        if (mi.IsDefined(typeof(UnityTearDownAttribute), true))
                            AddDeduplicated(hooks.UnityTearDowns, utdMap, mi);
                        if (mi.IsDefined(typeof(OneTimeTearDownAttribute), true))
                            AddDeduplicated(hooks.OneTimeTearDowns, otdMap, mi);
                        if (mi.IsDefined(typeof(UnityOneTimeTearDownAttribute), true))
                            AddDeduplicated(hooks.UnityOneTimeTearDowns, uotdMap, mi);
                    }
                }

                // Teardown hooks execute derived-first
                hooks.TearDowns.Reverse();
                hooks.UnityTearDowns.Reverse();
                hooks.OneTimeTearDowns.Reverse();
                hooks.UnityOneTimeTearDowns.Reverse();

                return hooks;
            }
        }
    }
}
