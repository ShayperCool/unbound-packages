// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using NUnit.Framework.Internal.Commands;
using UnityEngine.Scripting;

namespace UnityEngine.TestTools
{
    public interface IEditModeTestYieldInstruction
    {
        bool ExpectDomainReload { get; }
        bool ExpectedPlaymodeState { get; }
        IEnumerator Perform();
    }

    public interface IMonoBehaviourTest
    {
        bool IsTestFinished { get; }
    }

    public interface IOuterUnityTestAction
    {
        IEnumerator BeforeTest(ITest test);
        IEnumerator AfterTest(ITest test);
    }

    public class MonoBehaviourTest<T> : CustomYieldInstruction where T : MonoBehaviour, IMonoBehaviourTest
    {
        public T component { get; }
        public GameObject gameObject { get; }

        public MonoBehaviourTest(bool dontDestroyOnLoad = true)
        {
            var go = new GameObject("MonoBehaviourTest: " + typeof(T).FullName);
            component = go.AddComponent<T>();
            if (dontDestroyOnLoad && Application.isPlaying)
            {
                Object.DontDestroyOnLoad(go);
            }
            gameObject = go;
        }

        public override bool keepWaiting => component != null && !component.IsTestFinished;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class UnitySetUpAttribute : NUnitAttribute
    {
        public UnitySetUpAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class UnityTearDownAttribute : NUnitAttribute
    {
        public UnityTearDownAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class UnityOneTimeSetUpAttribute : NUnitAttribute
    {
        public UnityOneTimeSetUpAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class UnityOneTimeTearDownAttribute : NUnitAttribute
    {
        public UnityOneTimeTearDownAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class UnityTestAttribute : CombiningStrategyAttribute, ISimpleTestBuilder, IImplyFixture, IApplyToTest, ITestBuilder
    {
        private readonly NUnitTestCaseBuilder m_Builder = new NUnitTestCaseBuilder();

        public UnityTestAttribute()
            : base(new CombinatorialStrategy(), new ParameterDataSourceProvider())
        {
        }

        public new void ApplyToTest(Test test)
        {
            if (test == null)
                return;

            base.ApplyToTest(test);
            test.Properties.Set("_JOINTYPE", "UnityCombinatorial");

            if (test is TestMethod tm)
            {
                ValidateUnityTestReturnType(tm, tm.Method);
            }
            else if (test is ParameterizedMethodSuite pms)
            {
                for (int i = 0; i < pms.Tests.Count; i++)
                {
                    if (pms.Tests[i] is TestMethod childTm)
                    {
                        ValidateUnityTestReturnType(childTm, childTm.Method);
                    }
                }
            }
        }

        TestMethod ISimpleTestBuilder.BuildFrom(IMethodInfo method, Test suite)
        {
            var testMethod = m_Builder.BuildTestMethod(method, suite, null);
            ValidateUnityTestReturnType(testMethod, method);
            testMethod.Properties.Set("_JOINTYPE", "UnityCombinatorial");
            return testMethod;
        }

        IEnumerable<TestMethod> ITestBuilder.BuildFrom(IMethodInfo method, Test suite)
        {
            // If another ITestBuilder (e.g. [TestCase], [TestCaseSource], [Sequential], [Pairwise])
            // is present on the same method, defer case generation to it and let ApplyToTest validate IEnumerator.
            var builders = method.GetCustomAttributes<ITestBuilder>(false);
            if (builders != null)
            {
                for (int i = 0; i < builders.Length; i++)
                {
                    if (builders[i] != null && !(builders[i] is UnityTestAttribute))
                        yield break;
                }
            }

            var parameters = method.GetParameters();
            if (parameters.Length == 0)
            {
                yield return ((ISimpleTestBuilder)this).BuildFrom(method, suite);
                yield break;
            }

            foreach (var built in base.BuildFrom(method, suite))
            {
                ValidateUnityTestReturnType(built, method);
                built.Properties.Set("_JOINTYPE", "UnityCombinatorial");
                yield return built;
            }
        }

        private static void ValidateUnityTestReturnType(TestMethod testMethod, IMethodInfo method)
        {
            if (method.ReturnType.Type == typeof(IEnumerator))
            {
                if (testMethod.RunState == RunState.NotRunnable)
                {
                    var reason = testMethod.Properties.Get(PropertyNames.SkipReason) as string;
                    if (!string.IsNullOrEmpty(reason) && reason.IndexOf("non-void", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        testMethod.RunState = RunState.Runnable;
                        if (testMethod.Properties.ContainsKey(PropertyNames.SkipReason))
                        {
                            testMethod.Properties[PropertyNames.SkipReason].Clear();
                        }
                    }
                }
            }
            else
            {
                testMethod.RunState = RunState.NotRunnable;
                testMethod.Properties.Set(PropertyNames.SkipReason, "Method marked with [UnityTest] must return IEnumerator.");
            }
        }
    }

    [Preserve]
    public class PreservedValuesAttribute : ValuesAttribute
    {
        public PreservedValuesAttribute(params object[] args)
            : base(args)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class TestMustExpectAllLogsAttribute : Attribute
    {
        public bool MustExpect { get; }

        public TestMustExpectAllLogsAttribute(bool mustExpect = true)
        {
            MustExpect = mustExpect;
        }
    }

    public class ConditionalIgnoreAttribute : NUnitAttribute, IApplyToTest
    {
        private static readonly Dictionary<string, bool> s_ConditionMap = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly string m_ConditionKey;
        private readonly string m_IgnoreReason;

        public ConditionalIgnoreAttribute(string conditionKey, string ignoreReason)
        {
            m_ConditionKey = conditionKey;
            m_IgnoreReason = ignoreReason;
        }

        public static void AddConditionalIgnoreMapping(string key, bool value)
        {
            if (key == null)
                return;
            s_ConditionMap[key] = value;
        }

        public void ApplyToTest(Test test)
        {
            if (test == null || m_ConditionKey == null)
                return;

            if (s_ConditionMap.TryGetValue(m_ConditionKey, out bool shouldIgnore) && shouldIgnore)
            {
                test.RunState = RunState.Ignored;
                test.Properties.Set(PropertyNames.SkipReason, m_IgnoreReason ?? string.Empty);
            }
        }
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public class ParametrizedIgnoreAttribute : NUnitAttribute, IWrapTestMethod
    {
        public object[] Arguments { get; }
        public string Reason { get; set; }

        public ParametrizedIgnoreAttribute(params object[] arguments)
        {
            Arguments = arguments ?? Array.Empty<object>();
        }

        public TestCommand Wrap(TestCommand command)
        {
            if (command == null)
                return null;

            return new ParametrizedIgnoreCommand(command, Arguments, Reason);
        }

        internal bool MatchesArguments(object[] testArgs)
        {
            if (testArgs == null)
                return Arguments.Length == 0;
            if (testArgs.Length != Arguments.Length)
                return false;

            for (int i = 0; i < Arguments.Length; i++)
            {
                if (!Equals(Arguments[i], testArgs[i]))
                    return false;
            }
            return true;
        }

        private sealed class ParametrizedIgnoreCommand : DelegatingTestCommand
        {
            private readonly object[] m_IgnoredArguments;
            private readonly string m_Reason;

            public ParametrizedIgnoreCommand(TestCommand innerCommand, object[] ignoredArguments, string reason)
                : base(innerCommand)
            {
                m_IgnoredArguments = ignoredArguments;
                m_Reason = reason;
            }

            public override TestResult Execute(ITestExecutionContext context)
            {
                var testArgs = (Test as TestMethod)?.parms?.Arguments;
                if (ArgumentsEqual(m_IgnoredArguments, testArgs))
                {
                    context.CurrentResult.SetResult(ResultState.Ignored, m_Reason ?? string.Empty);
                    return context.CurrentResult;
                }

                return innerCommand.Execute(context);
            }

            private static bool ArgumentsEqual(object[] expected, object[] actual)
            {
                if (expected == null || expected.Length == 0)
                    return actual == null || actual.Length == 0;
                if (actual == null || expected.Length != actual.Length)
                    return false;
                for (int i = 0; i < expected.Length; i++)
                {
                    if (!Equals(expected[i], actual[i]))
                        return false;
                }
                return true;
            }
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class UnityPlatformAttribute : NUnitAttribute, IApplyToTest
    {
        public RuntimePlatform[] include { get; set; }
        public RuntimePlatform[] exclude { get; set; }

        public UnityPlatformAttribute()
        {
        }

        public UnityPlatformAttribute(params RuntimePlatform[] include)
        {
            this.include = include;
        }

        public void ApplyToTest(Test test)
        {
            if (test == null || test.RunState == RunState.NotRunnable || test.RunState == RunState.Ignored)
                return;

            var currentPlatform = Application.platform;
            if (!IsPlatformSupported(currentPlatform))
            {
                test.RunState = RunState.Skipped;
                test.Properties.Set(PropertyNames.SkipReason, $"Only supported on specified platforms (current: {currentPlatform}).");
            }
        }

        internal bool IsPlatformSupported(RuntimePlatform currentPlatform)
        {
            if (exclude != null && exclude.Length > 0)
            {
                for (int i = 0; i < exclude.Length; i++)
                {
                    if (exclude[i] == currentPlatform)
                        return false;
                }
            }

            if (include != null && include.Length > 0)
            {
                for (int i = 0; i < include.Length; i++)
                {
                    if (include[i] == currentPlatform)
                        return true;
                }
                return false;
            }

            return true;
        }
    }
}
