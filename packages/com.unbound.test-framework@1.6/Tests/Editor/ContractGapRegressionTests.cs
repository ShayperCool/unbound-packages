// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEditor.TestRunner.CommandLineParser;
using UnityEditor.TestTools.TestRunner;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEditor.TestTools.TestRunner.TestRun;
using UnityEngine;
using UnityEngine.TestRunner.NUnitExtensions;
using UnityEngine.TestRunner.NUnitExtensions.Runner;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Logging;
using UnityEngine.TestTools.TestRunner;
using UnityEngine.TestTools.TestRunner.GUI;
using ApiTestMode = UnityEditor.TestTools.TestRunner.Api.TestMode;
using ApiTestStatus = UnityEditor.TestTools.TestRunner.Api.TestStatus;
using NUnitTestStatus = NUnit.Framework.Interfaces.TestStatus;

namespace UnityEditor.TestRunner.Tests
{
    public class ContractGapRegressionTests
    {
        private sealed class CustomOption : ICommandLineOption
        {
            public string ArgName { get; }
            public string LastValue { get; private set; }
            public int CallCount { get; private set; }

            public CustomOption(string argName)
            {
                ArgName = argName;
            }

            public void ApplyValue(string value)
            {
                CallCount++;
                LastValue = value;
            }
        }

        private sealed class StubTestResultAdaptor : ITestResultAdaptor
        {
            public ITestAdaptor Test { get; set; }
            public string Name { get; set; }
            public string FullName { get; set; }
            public string ResultState { get; set; }
            public ApiTestStatus TestStatus { get; set; }
            public double Duration { get; set; }
            public DateTime StartTime { get; set; }
            public DateTime EndTime { get; set; }
            public string Message { get; set; }
            public string StackTrace { get; set; }
            public int AssertCount { get; set; }
            public int FailCount { get; set; }
            public int PassCount { get; set; }
            public int SkipCount { get; set; }
            public int InconclusiveCount { get; set; }
            public bool HasChildren { get; set; }
            public IEnumerable<ITestResultAdaptor> Children { get; set; } = Array.Empty<ITestResultAdaptor>();
            public string Output { get; set; }
            public TNode XmlNode { get; set; }

            public TNode ToXml() => XmlNode;
        }

        [Test]
        public void CommandLineOptionSet_ParsesFlagsStringsArraysCustomOptionsAndIgnoresUnknown()
        {
            bool bareFlag = false;
            string stringVal = null;
            string[] arrayVal = null;
            string[] emptyArrayVal = new[] { "sentinel" };
            string missingTrailingVal = "sentinel";
            var custom = new CustomOption("customOpt");

            var optionSet = new CommandLineOptionSet(
                new CommandLineOption("runTests", () => bareFlag = true),
                new CommandLineOption("testPlatform", s => stringVal = s),
                new CommandLineOption("testCategory", arr => arrayVal = arr),
                new CommandLineOption("emptyList", arr => emptyArrayVal = arr),
                new CommandLineOption("trailing", s => missingTrailingVal = s),
                custom);

            optionSet.Parse(new[]
            {
                "-unknownFlag", "ignoredValue",
                "-runTests",
                "-testPlatform", "EditMode",
                "-testCategory", "Unit;Integration;;Smoke",
                "-emptyList", "-customOpt", "customVal",
                "-RunTests", // case-sensitive mismatch ignored
                "-trailing"
            });

            Assert.That(bareFlag, Is.True);
            Assert.That(stringVal, Is.EqualTo("EditMode"));
            Assert.That(arrayVal, Is.EqualTo(new[] { "Unit", "Integration", "Smoke" }));
            Assert.That(emptyArrayVal, Is.Empty);
            Assert.That(custom.CallCount, Is.EqualTo(1));
            Assert.That(custom.LastValue, Is.EqualTo("customVal"));
            Assert.That(missingTrailingVal, Is.Null);
        }

        [Test]
        public void CommandLineOption_GuardsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new CommandLineOption(null, (Action)(() => { })));
            Assert.Throws<ArgumentNullException>(() => new CommandLineOption("a", (Action)null));
            Assert.Throws<ArgumentNullException>(() => new CommandLineOption("a", (Action<string>)null));
            Assert.Throws<ArgumentNullException>(() => new CommandLineOption("a", (Action<string[]>)null));

            var opt = new CommandLineOption("flag", () => { });
            Assert.That(opt.ArgName, Is.EqualTo("flag"));
        }

        [Test]
        public void ResultsWriter_WritesValidNUnit3XmlToStreamAndNestedFile()
        {
            var inner = new TNode("test-suite");
            inner.AddAttribute("name", "SampleSuite");
            inner.AddAttribute("result", "Passed");

            var start = new DateTime(2026, 12, 23, 4, 0, 0, DateTimeKind.Utc);
            var end = start.AddSeconds(1.25);

            var result = new StubTestResultAdaptor
            {
                Name = "SampleSuite",
                FullName = "SampleSuite",
                ResultState = "Passed",
                TestStatus = ApiTestStatus.Passed,
                Duration = 1.25,
                StartTime = start,
                EndTime = end,
                PassCount = 3,
                FailCount = 0,
                SkipCount = 1,
                InconclusiveCount = 0,
                AssertCount = 7,
                XmlNode = inner
            };

            var writer = new ResultsWriter();
            Assert.Throws<ArgumentNullException>(() => writer.WriteResultToFile(null, "/tmp/x.xml"));
            Assert.Throws<ArgumentException>(() => writer.WriteResultToFile(result, ""));
            using (var dummyStream = new MemoryStream())
            using (var dummyWriter = new StreamWriter(dummyStream))
            {
                Assert.Throws<ArgumentNullException>(() => writer.WriteResultToStream(null, dummyWriter));
            }
            Assert.Throws<ArgumentNullException>(() => writer.WriteResultToStream(result, null));

            // 1. Stream output with custom settings
            using (var ms = new MemoryStream())
            using (var sw = new StreamWriter(ms, new UTF8Encoding(false), 1024, leaveOpen: true))
            {
                writer.WriteResultToStream(result, sw, new XmlWriterSettings { Indent = false, Encoding = new UTF8Encoding(false) });
                sw.Flush();
                ms.Position = 0;
                var doc = new XmlDocument();
                doc.Load(ms);

                var root = doc.DocumentElement;
                Assert.That(root, Is.Not.Null);
                Assert.That(root.Name, Is.EqualTo("test-run"));
                Assert.That(root.GetAttribute("result"), Is.EqualTo("Passed"));
                Assert.That(root.GetAttribute("total"), Is.EqualTo("4"));
                Assert.That(root.GetAttribute("passed"), Is.EqualTo("3"));
                Assert.That(root.GetAttribute("skipped"), Is.EqualTo("1"));
                Assert.That(root.GetAttribute("asserts"), Is.EqualTo("7"));
                Assert.That(root.SelectSingleNode("test-suite[@name='SampleSuite']"), Is.Not.Null);
            }

            // 2. File output creating nested parent directory
            string tempDir = Path.Combine(Path.GetTempPath(), "unbound-tf-writer-" + Guid.NewGuid().ToString("N"));
            string xmlPath = Path.Combine(tempDir, "nested", "results.xml");
            try
            {
                writer.WriteResultToFile(result, xmlPath);
                Assert.That(File.Exists(xmlPath), Is.True);

                var doc = new XmlDocument();
                doc.Load(xmlPath);
                Assert.That(doc.DocumentElement?.Name, Is.EqualTo("test-run"));
                Assert.That(doc.DocumentElement?.GetAttribute("passed"), Is.EqualTo("3"));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void TestExtensions_CoversAll14ExtensionMethodsAndDuplicateDisambiguation()
        {
            var asm = new TestAssembly("/fake/dir/MyTests.dll");
            asm.Properties.Add(PropertyNames.Category, "AssemblyCat");

            var suite = new TestSuite("MyNamespace.MyFixture");
            suite.Properties.Add(PropertyNames.Category, "SuiteCat");
            suite.Properties.Add(PropertyNames.Category, "AssemblyCat"); // duplicate should be deduped
            asm.Add(suite);

            var dupA = new TestSuite("MyNamespace.MyFixture.DupCase");
            dupA.Properties.Add(PropertyNames.Category, "LeafCat");
            dupA.Properties.Set(PropertyNames.SkipReason, "Skipped for test");
            dupA.Properties.Set(TestExtensions.RepeatIterationProperty, 3);
            dupA.Properties.Set(TestExtensions.RetryIterationProperty, 2);

            var dupB = new TestSuite("MyNamespace.MyFixture.DupCase");
            var unique = new TestSuite("MyNamespace.MyFixture.UniqueCase");

            suite.Add(dupA);
            suite.Add(dupB);
            suite.Add(unique);

            // Categories walk parent chain and deduplicate
            var cats = dupA.GetAllCategoriesFromTest();
            Assert.That(cats, Is.EquivalentTo(new[] { "LeafCat", "SuiteCat", "AssemblyCat" }));
            Assert.That(cats.Count, Is.EqualTo(3));

            // ParseForNameDuplicates assigns 0, 1 to duplicates and leaves unique untouched
            asm.ParseForNameDuplicates();
            Assert.That(dupA.HasChildIndex(), Is.True);
            Assert.That(dupA.GetChildIndex(), Is.EqualTo(0));
            Assert.That(dupB.HasChildIndex(), Is.True);
            Assert.That(dupB.GetChildIndex(), Is.EqualTo(1));
            Assert.That(unique.HasChildIndex(), Is.False);
            Assert.That(unique.GetChildIndex(), Is.EqualTo(-1));

            // FullName, FullNameWithoutDllPath, UniqueName
            Assert.That(dupA.GetFullName(), Is.EqualTo("MyNamespace.MyFixture.DupCase[0]"));
            Assert.That(dupB.GetFullName(), Is.EqualTo("MyNamespace.MyFixture.DupCase[1]"));
            Assert.That(unique.GetFullName(), Is.EqualTo("MyNamespace.MyFixture.UniqueCase"));
            Assert.That(asm.GetFullNameWithoutDllPath(), Is.EqualTo("MyTests.dll"));
            Assert.That(unique.GetFullNameWithoutDllPath(), Is.EqualTo("MyNamespace.MyFixture.UniqueCase"));
            Assert.That(asm.GetUniqueName(), Is.EqualTo("[MyTests.dll]"));
            Assert.That(dupA.GetUniqueName(), Is.EqualTo("[MyTests.dll][MyNamespace.MyFixture.DupCase[0]]"));

            // Parent helpers
            Assert.That(dupA.GetParentId(), Is.EqualTo(suite.Id));
            Assert.That(dupA.GetParentFullName(), Is.EqualTo(suite.FullName));
            Assert.That(dupA.GetParentUniqueName(), Is.EqualTo(suite.GetUniqueName()));
            Assert.That(asm.GetParentId(), Is.Null);
            Assert.That(asm.GetParentFullName(), Is.Null);
            Assert.That(asm.GetParentUniqueName(), Is.Null);

            // SkipReason, Repeat/Retry iterations, Platform property bag
            Assert.That(dupA.GetSkipReason(), Is.EqualTo("Skipped for test"));
            Assert.That(unique.GetSkipReason(), Is.Null);
            Assert.That(dupA.GetRepeatIteration(), Is.EqualTo(3));
            Assert.That(dupA.GetRetryIteration(), Is.EqualTo(2));
            Assert.That(unique.GetRepeatIteration(), Is.EqualTo(0));
            Assert.That(unique.GetRetryIteration(), Is.EqualTo(0));

            dupA.ApplyPlatformToPropertyBag(TestPlatform.PlayMode);
            Assert.That(dupA.Properties.Get(TestExtensions.PlatformProperty), Is.EqualTo("PlayMode"));

            // Null safety
            ITest nullTest = null;
            Assert.That(nullTest.GetAllCategoriesFromTest(), Is.Empty);
            Assert.That(nullTest.GetChildIndex(), Is.EqualTo(-1));
            Assert.That(nullTest.HasChildIndex(), Is.False);
            Assert.That(nullTest.GetFullName(), Is.EqualTo(string.Empty));
            Assert.That(nullTest.GetFullNameWithoutDllPath(), Is.EqualTo(string.Empty));
            Assert.That(nullTest.GetUniqueName(), Is.EqualTo(string.Empty));
            Assert.That(nullTest.GetSkipReason(), Is.Null);
        }

        [UnityTest]
        public IEnumerator TestRunnerApi_InternalRetrieveTestListWithExecutionSettings_FiltersCorrectly()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            try
            {
                var settings = new ExecutionSettings(new Filter
                {
                    testMode = ApiTestMode.EditMode,
                    assemblyNames = new[] { "UnityEditor.TestRunner.Tests" },
                    groupNames = new[] { nameof(ContractGapRegressionTests) }
                });

                ITestAdaptor root = null;
                api.RetrieveTestList(settings, adaptor => root = adaptor);

                int frames = 0;
                while (root == null && frames < 120)
                {
                    frames++;
                    yield return null;
                }

                Assert.That(root, Is.Not.Null, "RetrieveTestList(ExecutionSettings, Action<ITestAdaptor>) did not invoke callback.");
                Assert.That(root.TestMode, Is.EqualTo(ApiTestMode.EditMode));
                Assert.That(root.TestCaseCount, Is.GreaterThan(0));

                bool foundSelf = ContainsLeafNamed(root, nameof(TestRunnerApi_InternalRetrieveTestListWithExecutionSettings_FiltersCorrectly));
                Assert.That(foundSelf, Is.True, "Expected filtered test tree to contain current test method.");

                // Also verify null ExecutionSettings defaults safely to EditMode without throwing
                ITestAdaptor nullSettingsRoot = null;
                api.RetrieveTestList((ExecutionSettings)null, adaptor => nullSettingsRoot = adaptor);
                frames = 0;
                while (nullSettingsRoot == null && frames < 120)
                {
                    frames++;
                    yield return null;
                }

                Assert.That(nullSettingsRoot, Is.Not.Null);
                Assert.That(nullSettingsRoot.TestMode, Is.EqualTo(ApiTestMode.EditMode));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(api);
            }
        }

        [Test]
        public void CrossAssemblySerializedFields_RoundTripCleanlyViaJsonUtility()
        {
            // 1. ExecutionSettings.featureFlags
            var es = new ExecutionSettings(new Filter { testMode = ApiTestMode.PlayMode })
            {
                runSynchronously = true,
                playerHeartbeatTimeout = 777,
                featureFlags = new FeatureFlags
                {
                    fileCleanUpCheck = true,
                    requiresSplashScreen = true,
                    strictDomainReload = true,
                    disableNestedEnumeratorBugfix = true
                }
            };

            var esRestored = JsonUtility.FromJson<ExecutionSettings>(JsonUtility.ToJson(es));
            Assert.That(esRestored.featureFlags, Is.Not.Null);
            Assert.That(esRestored.featureFlags.fileCleanUpCheck, Is.True);
            Assert.That(esRestored.featureFlags.requiresSplashScreen, Is.True);
            Assert.That(esRestored.featureFlags.strictDomainReload, Is.True);
            Assert.That(esRestored.featureFlags.disableNestedEnumeratorBugfix, Is.True);

            // 2. TestJobData.{setUpTearDownState, outerUnityTestActionState, enumerableTestState, PlayModeSettings, RetryRepeatState}
            var job = new TestJobData
            {
                guid = "job-123",
                startTime = "2026-12-23T04:00:00Z",
                taskPC = 4,
                isRunning = true,
                executionSettings = es,
                setUpTearDownState = new BeforeAfterTestCommandState
                {
                    NextBeforeStepIndex = 2,
                    NextBeforeStepPc = 5,
                    TestHasRun = true,
                    CurrentTestResultStatus = NUnitTestStatus.Passed,
                    CurrentTestMessage = "setup-ok",
                    ShouldRestore = true
                },
                outerUnityTestActionState = new BeforeAfterTestCommandState
                {
                    NextAfterStepIndex = 1,
                    NextAfterStepPc = 3,
                    TestAfterStarted = true,
                    Output = "outer-out",
                    ShouldRestore = true
                },
                enumerableTestState = new EnumerableTestState { Repeat = 4, Retry = 2 },
                PlayModeSettings = new PlaymodeTestsControllerSettings
                {
                    sceneBased = true,
                    originalScene = "Assets/Orig.unity",
                    bootstrapScene = "Assets/Boot.unity",
                    orderedTestNames = new[] { "T1", "T2" },
                    featureFlags = new FeatureFlags { strictDomainReload = true },
                    retryCount = 3,
                    repeatCount = 5,
                    automated = true,
                    randomOrderSeed = 99
                },
                RetryRepeatState = new EnumerableTestState { Repeat = 7, Retry = 6 }
            };
            job.taskInfoStack.Push(new TaskInfo { index = 1, stopBeforeIndex = 2, pc = 3, taskMode = TaskMode.Normal });

            var jobRestored = JsonUtility.FromJson<TestJobData>(JsonUtility.ToJson(job));
            Assert.That(jobRestored.setUpTearDownState, Is.Not.Null);
            Assert.That(jobRestored.setUpTearDownState.NextBeforeStepIndex, Is.EqualTo(2));
            Assert.That(jobRestored.setUpTearDownState.CurrentTestMessage, Is.EqualTo("setup-ok"));
            Assert.That(jobRestored.outerUnityTestActionState, Is.Not.Null);
            Assert.That(jobRestored.outerUnityTestActionState.TestAfterStarted, Is.True);
            Assert.That(jobRestored.outerUnityTestActionState.Output, Is.EqualTo("outer-out"));
            Assert.That(jobRestored.enumerableTestState, Is.Not.Null);
            Assert.That(jobRestored.enumerableTestState.Repeat, Is.EqualTo(4));
            Assert.That(jobRestored.enumerableTestState.Retry, Is.EqualTo(2));
            Assert.That(jobRestored.PlayModeSettings, Is.Not.Null);
            Assert.That(jobRestored.PlayModeSettings.originalScene, Is.EqualTo("Assets/Orig.unity"));
            Assert.That(jobRestored.PlayModeSettings.repeatCount, Is.EqualTo(5));
            Assert.That(jobRestored.PlayModeSettings.featureFlags.strictDomainReload, Is.True);
            Assert.That(jobRestored.RetryRepeatState, Is.Not.Null);
            Assert.That(jobRestored.RetryRepeatState.Repeat, Is.EqualTo(7));
            Assert.That(jobRestored.RetryRepeatState.Retry, Is.EqualTo(6));
            Assert.That(jobRestored.taskInfoStack.Count, Is.EqualTo(1));
            Assert.That(jobRestored.taskInfoStack.Peek().pc, Is.EqualTo(3));

            // 3. TestRunnerStateSerializer.m_ExpectedLogs
            var stateSerializer = new TestRunnerStateSerializer();
            var exactLog = new LogMatch { LogType = LogType.Warning, Message = "exact-warning" };
            var regexLog = new LogMatch { LogType = LogType.Error, MessageRegex = new Regex("^err-[0-9]+$") };
            stateSerializer.SaveContext(null, new[] { exactLog, regexLog }, 123456L, DateTime.UtcNow, "captured-out");

            var stateRestored = JsonUtility.FromJson<TestRunnerStateSerializer>(JsonUtility.ToJson(stateSerializer));
            Assert.That(stateRestored.ShouldRestore(), Is.True);
            Assert.That(stateRestored.StartTicks, Is.EqualTo(123456L));
            Assert.That(stateRestored.output, Is.EqualTo("captured-out"));
            var restoredLogs = stateRestored.RestoreExpectedLogs();
            Assert.That(restoredLogs.Length, Is.EqualTo(2));
            Assert.That(restoredLogs[0].Matches(LogType.Warning, "exact-warning"), Is.True);
            Assert.That(restoredLogs[0].Matches(LogType.Error, "exact-warning"), Is.False);
            Assert.That(restoredLogs[1].Matches(LogType.Error, "err-42"), Is.True);
            Assert.That(restoredLogs[1].Matches(LogType.Error, "err-abc"), Is.False);
        }

        private static bool ContainsLeafNamed(ITestAdaptor node, string name)
        {
            if (node == null)
                return false;
            if (!node.HasChildren && string.Equals(node.Name, name, StringComparison.Ordinal))
                return true;
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    if (ContainsLeafNamed(child, name))
                        return true;
                }
            }
            return false;
        }
    }
}
