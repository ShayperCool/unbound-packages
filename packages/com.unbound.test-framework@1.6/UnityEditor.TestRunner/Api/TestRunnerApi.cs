// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.TestRunner;
using UnityEngine.TestTools.TestRunner.Callbacks;
using UnityEngine.TestTools.TestRunner.GUI;
using CompilationAssembly = UnityEditor.Compilation.Assembly;
using CompilationAssemblyFlags = UnityEditor.Compilation.AssemblyFlags;
using EngineTestMode = UnityEngine.TestTools.TestMode;

namespace UnityEditor.TestTools.TestRunner.Api
{
    public class TestRunnerApi : ScriptableObject, ITestRunnerApi
    {
        private static readonly Dictionary<string, ActiveRun> s_ActiveRuns = new Dictionary<string, ActiveRun>(StringComparer.Ordinal);
        private static readonly Queue<Action> s_PendingRetrievals = new Queue<Action>();
        private static bool s_RetrievalUpdateHooked;

        private sealed class ActiveRun
        {
            public string Guid;
            public TestMode Mode;
            public UnityTestExecutionEngine Engine;
            public Stack<IEnumerator> EditModeStack;
            public PlaymodeTestsController PlayModeController;
            public ITestRunSettings OverloadSettings;
            public List<Action> CleanupActions;
            public bool Completed;
        }

        public TestRunnerApi()
        {
        }

        public string Execute(ExecutionSettings executionSettings)
        {
            if (executionSettings == null)
                throw new ArgumentNullException(nameof(executionSettings));

            string runGuid = Guid.NewGuid().ToString();
            var filters = NormalizeFilters(executionSettings);
            var mode = ResolveEffectiveTestMode(filters);

            var active = new ActiveRun
            {
                Guid = runGuid,
                Mode = mode,
                OverloadSettings = executionSettings.overloadTestRunSettings,
                CleanupActions = new List<Action>()
            };
            s_ActiveRuns[runGuid] = active;

            try
            {
                active.OverloadSettings?.Apply();
            }
            catch (Exception ex)
            {
                CallbacksHolder.instance.NotifyError($"Failed to apply ITestRunSettings: {ex}");
                FinishActiveRun(active);
                return runGuid;
            }

            bool runEdit = (mode & TestMode.EditMode) != 0;
            bool runPlay = (mode & TestMode.PlayMode) != 0;

            try
            {
                if (runEdit && runPlay)
                {
                    // Run EditMode phase first, then chain seamlessly into PlayMode under the same run.
                    StartEditModeRun(active, executionSettings, filters, onPhaseComplete: () =>
                    {
                        if (active.Completed)
                            return;
                        try
                        {
                            StartPlayModeRun(active, executionSettings, filters);
                        }
                        catch (Exception ex)
                        {
                            CallbacksHolder.instance.NotifyError(ex.ToString());
                            FinishActiveRun(active);
                        }
                    });
                }
                else if (runPlay)
                {
                    StartPlayModeRun(active, executionSettings, filters);
                }
                else
                {
                    StartEditModeRun(active, executionSettings, filters, onPhaseComplete: null);
                }
            }
            catch (Exception ex)
            {
                CallbacksHolder.instance.NotifyError(ex.ToString());
                FinishActiveRun(active);
            }

            return runGuid;
        }

        public static bool CancelTestRun(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return false;

            if (!s_ActiveRuns.TryGetValue(guid, out var active) || active.Completed)
                return false;

            active.Engine?.Cancel();
            active.PlayModeController?.CancelRun();
            FinishActiveRun(active);
            return true;
        }

        public void RegisterCallbacks<T>(T testCallbacks, int priority = 0) where T : ICallbacks
        {
            RegisterTestCallback(testCallbacks, priority);
        }

        public void UnregisterCallbacks<T>(T testCallbacks) where T : ICallbacks
        {
            UnregisterTestCallback(testCallbacks);
        }

        public static void RegisterTestCallback<T>(T testCallbacks, int priority = 0) where T : ICallbacks
        {
            CallbacksHolder.instance.Add(testCallbacks, priority);
        }

        public static void UnregisterTestCallback<T>(T testCallbacks) where T : ICallbacks
        {
            CallbacksHolder.instance.Remove(testCallbacks);
        }

        public void RetrieveTestList(TestMode testMode, Action<ITestAdaptor> callback)
        {
            if (callback == null)
                return;

            var settings = new ExecutionSettings(new Filter { testMode = testMode });
            RetrieveTestList(settings, callback);
        }

        internal void RetrieveTestList(ExecutionSettings executionSettings, Action<ITestAdaptor> callback)
        {
            if (callback == null)
                return;

            var filters = NormalizeFilters(executionSettings);
            var mode = ResolveEffectiveTestMode(filters);

            s_PendingRetrievals.Enqueue(() =>
            {
                try
                {
                    var adaptor = BuildAdaptorTree(mode, executionSettings);
                    callback(adaptor);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    CallbacksHolder.instance.NotifyError(ex.ToString());
                }
            });

            if (!s_RetrievalUpdateHooked)
            {
                s_RetrievalUpdateHooked = true;
                EditorApplication.update += ProcessPendingRetrievals;
            }
        }

        public static void SaveResultToFile(ITestResultAdaptor results, string xmlFilePath)
        {
            var writer = new ResultsWriter();
            writer.WriteResultToFile(results, xmlFilePath);
        }

        private static void ProcessPendingRetrievals()
        {
            if (s_PendingRetrievals.Count == 0)
            {
                EditorApplication.update -= ProcessPendingRetrievals;
                s_RetrievalUpdateHooked = false;
                return;
            }

            int count = s_PendingRetrievals.Count;
            for (int i = 0; i < count; i++)
            {
                var action = s_PendingRetrievals.Dequeue();
                action();
            }

            if (s_PendingRetrievals.Count == 0)
            {
                EditorApplication.update -= ProcessPendingRetrievals;
                s_RetrievalUpdateHooked = false;
            }
        }

        internal static ITestAdaptor BuildAdaptorTree(TestMode mode, ExecutionSettings executionSettings = null)
        {
            bool includeEdit = (mode & TestMode.EditMode) != 0;
            bool includePlay = (mode & TestMode.PlayMode) != 0;
            if (!includeEdit && !includePlay)
                includeEdit = true;

            var rootName = GetProjectRootName();

            if (includeEdit && includePlay)
            {
                var combinedRoot = new TestSuite(rootName);
                var editAsms = DiscoverTestAssemblies(TestMode.EditMode);
                var editFilters = ToRuntimeFilters(executionSettings, TestMode.EditMode);
                var editTree = UnityTestExecutionEngine.BuildTestTree(
                    rootName, editAsms, TestPlatform.EditMode, isEditorOnly: true,
                    editFilters, executionSettings?.orderedTestNames, executionSettings?.randomOrderSeed ?? 0);
                for (int i = 0; i < editTree.Tests.Count; i++)
                {
                    if (editTree.Tests[i] is Test childTest)
                        combinedRoot.Add(childTest);
                }

                var playAsms = DiscoverTestAssemblies(TestMode.PlayMode);
                var playFilters = ToRuntimeFilters(executionSettings, TestMode.PlayMode);
                var playTree = UnityTestExecutionEngine.BuildTestTree(
                    rootName, playAsms, TestPlatform.PlayMode, isEditorOnly: false,
                    playFilters, executionSettings?.orderedTestNames, executionSettings?.randomOrderSeed ?? 0);
                for (int i = 0; i < playTree.Tests.Count; i++)
                {
                    if (playTree.Tests[i] is Test childTest)
                        combinedRoot.Add(childTest);
                }

                return new TestAdaptor(combinedRoot, TestMode.EditMode | TestMode.PlayMode);
            }

            bool isPlayMode = includePlay;
            var singleMode = isPlayMode ? TestMode.PlayMode : TestMode.EditMode;
            var assemblies = DiscoverTestAssemblies(singleMode);
            var runtimeFilters = ToRuntimeFilters(executionSettings, singleMode);
            var root = UnityTestExecutionEngine.BuildTestTree(
                rootName,
                assemblies,
                isPlayMode ? TestPlatform.PlayMode : TestPlatform.EditMode,
                isEditorOnly: !isPlayMode,
                runtimeFilters,
                executionSettings?.orderedTestNames,
                executionSettings?.randomOrderSeed ?? 0);

            return new TestAdaptor(root, singleMode);
        }

        internal static List<System.Reflection.Assembly> DiscoverTestAssemblies(TestMode mode)
        {
            bool wantEditor = (mode & TestMode.EditMode) != 0;
            bool wantPlay = (mode & TestMode.PlayMode) != 0;
            if (!wantEditor && !wantPlay)
                wantEditor = true;

            var matchedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CompilationAssembly[] compiled = null;
            try
            {
                compiled = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            }
            catch
            {
                compiled = null;
            }

            var loaded = AppDomain.CurrentDomain.GetAssemblies();
            var result = new List<System.Reflection.Assembly>();
            var addedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (compiled != null && compiled.Length > 0)
            {
                for (int i = 0; i < compiled.Length; i++)
                {
                    var a = compiled[i];
                    if (a == null || IsFrameworkAssemblyName(a.name))
                        continue;

                    if (!ReferencesTestFramework(a))
                        continue;

                    bool isEditorAsm = (a.flags & CompilationAssemblyFlags.EditorAssembly) != 0;
                    if ((wantEditor && isEditorAsm) || (wantPlay && !isEditorAsm))
                    {
                        matchedNames.Add(a.name);
                    }
                }

                if (matchedNames.Count > 0)
                {
                    for (int i = 0; i < loaded.Length; i++)
                    {
                        var asm = loaded[i];
                        if (asm.IsDynamic)
                            continue;
                        var name = asm.GetName().Name;
                        if (!string.IsNullOrEmpty(name) && matchedNames.Contains(name) && addedNames.Add(name))
                        {
                            result.Add(asm);
                        }
                    }
                }
            }
            else
            {
                // Fallback strictly when CompilationPipeline metadata is unavailable
                for (int i = 0; i < loaded.Length; i++)
                {
                    var asm = loaded[i];
                    if (asm.IsDynamic)
                        continue;
                    var name = asm.GetName().Name;
                    if (string.IsNullOrEmpty(name) || IsFrameworkAssemblyName(name))
                        continue;

                    AssemblyName[] refs;
                    try { refs = asm.GetReferencedAssemblies(); }
                    catch { continue; }

                    bool refsTest = false;
                    bool refsEditor = false;
                    for (int r = 0; r < refs.Length; r++)
                    {
                        var rn = refs[r].Name;
                        if (string.Equals(rn, "UnityEngine.TestRunner", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(rn, "nunit.framework", StringComparison.OrdinalIgnoreCase))
                        {
                            refsTest = true;
                        }
                        if (string.Equals(rn, "UnityEditor.TestRunner", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(rn, "UnityEditor", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(rn, "UnityEditor.CoreModule", StringComparison.OrdinalIgnoreCase))
                        {
                            refsEditor = true;
                        }
                    }

                    if (!refsTest)
                        continue;

                    if ((wantEditor && refsEditor) || (wantPlay && !refsEditor))
                    {
                        if (addedNames.Add(name))
                            result.Add(asm);
                    }
                }
            }

            result.Sort((a, b) => string.Compare(a.GetName().Name, b.GetName().Name, StringComparison.Ordinal));
            return result;
        }

        private static bool ReferencesTestFramework(CompilationAssembly a)
        {
            if (a.assemblyReferences != null)
            {
                for (int i = 0; i < a.assemblyReferences.Length; i++)
                {
                    var r = a.assemblyReferences[i];
                    if (r != null && (string.Equals(r.name, "UnityEngine.TestRunner", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(r.name, "UnityEditor.TestRunner", StringComparison.OrdinalIgnoreCase)))
                    {
                        return true;
                    }
                }
            }

            if (a.compiledAssemblyReferences != null)
            {
                for (int i = 0; i < a.compiledAssemblyReferences.Length; i++)
                {
                    var p = a.compiledAssemblyReferences[i];
                    if (!string.IsNullOrEmpty(p) && p.EndsWith("nunit.framework.dll", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        private static bool IsFrameworkAssemblyName(string name)
        {
            return string.Equals(name, "UnityEngine.TestRunner", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "UnityEditor.TestRunner", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "nunit.framework", StringComparison.OrdinalIgnoreCase);
        }

        private void StartEditModeRun(ActiveRun active, ExecutionSettings settings, Filter[] filters, Action onPhaseComplete)
        {
            var assemblies = DiscoverTestAssemblies(TestMode.EditMode);
            var runtimeFilters = ToRuntimeFilters(settings, TestMode.EditMode);
            var root = UnityTestExecutionEngine.BuildTestTree(
                GetProjectRootName(),
                assemblies,
                TestPlatform.EditMode,
                isEditorOnly: true,
                runtimeFilters,
                settings.orderedTestNames,
                settings.randomOrderSeed);

            var testData = new TestData(EngineTestMode.EditMode, Application.platform, CollectLeafTests(root));
            RunPrebuildSetups(root, testData, active.CleanupActions);

            var adaptorCache = new TestAdaptorCache(root, TestMode.EditMode);

            var engine = new UnityTestExecutionEngine(
                isPlayMode: false,
                onRunStarted: t => CallbacksHolder.instance.NotifyRunStarted(adaptorCache.Resolve(t)),
                onTestStarted: t => CallbacksHolder.instance.NotifyTestStarted(adaptorCache.Resolve(t)),
                onTestFinished: r => CallbacksHolder.instance.NotifyTestFinished(adaptorCache.WrapResult(r)),
                onRunFinished: r =>
                {
                    var adaptor = adaptorCache.WrapResult(r);
                    if (onPhaseComplete != null)
                    {
                        CallbacksHolder.instance.NotifyRunFinished(adaptor);
                        onPhaseComplete();
                    }
                    else
                    {
                        FinishActiveRun(active);
                        CallbacksHolder.instance.NotifyRunFinished(adaptor);
                    }
                });

            active.Engine = engine;
            var routine = engine.ExecuteSuiteCoroutine(root);

            if (settings.runSynchronously)
            {
                UnityTestExecutionEngine.DrainSynchronously(routine);
            }
            else
            {
                active.EditModeStack = new Stack<IEnumerator>(8);
                active.EditModeStack.Push(routine);

                void Tick()
                {
                    if (active.Completed || active.EditModeStack == null)
                    {
                        EditorApplication.update -= Tick;
                        return;
                    }

                    bool stillRunning = UnityTestExecutionEngine.StepFlattenedOnce(active.EditModeStack);
                    if (!stillRunning)
                    {
                        EditorApplication.update -= Tick;
                        if (onPhaseComplete == null && !active.Completed)
                            FinishActiveRun(active);
                    }
                }

                EditorApplication.update += Tick;
            }
        }

        private void StartPlayModeRun(ActiveRun active, ExecutionSettings settings, Filter[] filters)
        {
            var assemblies = DiscoverTestAssemblies(TestMode.PlayMode);
            var asmNames = new List<string>(assemblies.Count);
            for (int i = 0; i < assemblies.Count; i++)
                asmNames.Add(assemblies[i].GetName().Name);

            var runtimeFilters = ToRuntimeFilters(settings, TestMode.PlayMode);
            var previewRoot = UnityTestExecutionEngine.BuildTestTree(
                GetProjectRootName(),
                assemblies,
                TestPlatform.PlayMode,
                isEditorOnly: false,
                runtimeFilters,
                settings.orderedTestNames,
                settings.randomOrderSeed);
            var testData = new TestData(EngineTestMode.PlayMode, Application.platform, CollectLeafTests(previewRoot));
            RunPrebuildSetups(previewRoot, testData, active.CleanupActions);

            void LaunchInPlayMode()
            {
                if (active.Completed)
                    return;

                var go = new GameObject(PlaymodeTestsController.kPlaymodeTestControllerName);
                if (Application.isPlaying)
                    DontDestroyOnLoad(go);

                var controller = go.AddComponent<PlaymodeTestsController>();
                var runnerCb = go.AddComponent<PlayModeRunnerCallback>();
                controller.AssembliesWithTests = asmNames;
                controller.settings = new PlaymodeTestsControllerSettings
                {
                    filters = runtimeFilters,
                    orderedTestNames = settings.orderedTestNames,
                    featureFlags = settings.featureFlags ?? new UnityEngine.TestRunner.NUnitExtensions.Runner.FeatureFlags(),
                    randomOrderSeed = settings.randomOrderSeed,
                    automated = true
                };
                controller.RunInfrastructureHasRegistered = true;

                TestAdaptorCache adaptorCache = null;
                controller.runStartedEvent.AddListener(t =>
                {
                    runnerCb.OnRunStarted(t);
                    adaptorCache = new TestAdaptorCache(t, TestMode.PlayMode);
                    CallbacksHolder.instance.NotifyRunStarted(adaptorCache.Root);
                });
                controller.testStartedEvent.AddListener(t =>
                {
                    runnerCb.TestStarted(t);
                    CallbacksHolder.instance.NotifyTestStarted(adaptorCache != null ? adaptorCache.Resolve(t) : new TestAdaptor(t, TestMode.PlayMode));
                });
                controller.testFinishedEvent.AddListener(r =>
                {
                    runnerCb.TestFinished(r);
                    CallbacksHolder.instance.NotifyTestFinished(adaptorCache != null ? adaptorCache.WrapResult(r) : new TestResultAdaptor(r, TestMode.PlayMode));
                });
                controller.runFinishedEvent.AddListener(r => runnerCb.RunFinished(r));

                controller.OnCompleted = r =>
                {
                    active.PlayModeController = null;
                    var adaptor = r != null ? (adaptorCache != null ? adaptorCache.WrapResult(r) : new TestResultAdaptor(r, TestMode.PlayMode)) : null;
                    FinishActiveRun(active);
                    if (adaptor != null)
                        CallbacksHolder.instance.NotifyRunFinished(adaptor);
                    if (go != null)
                        Destroy(go);
                };

                active.PlayModeController = controller;
                controller.BeginRun();
            }

            if (EditorApplication.isPlaying)
            {
                LaunchInPlayMode();
            }
            else
            {
                void OnStateChanged(PlayModeStateChange change)
                {
                    if (change == PlayModeStateChange.EnteredPlayMode)
                    {
                        EditorApplication.playModeStateChanged -= OnStateChanged;
                        try
                        {
                            LaunchInPlayMode();
                        }
                        catch (Exception ex)
                        {
                            CallbacksHolder.instance.NotifyError(ex.ToString());
                            FinishActiveRun(active);
                        }
                    }
                }
                EditorApplication.playModeStateChanged += OnStateChanged;
                EditorApplication.EnterPlaymode();
            }
        }

        private static void FinishActiveRun(ActiveRun active)
        {
            if (active == null || active.Completed)
                return;
            active.Completed = true;
            s_ActiveRuns.Remove(active.Guid);

            if (active.EditModeStack != null)
            {
                UnityTestExecutionEngine.DisposeCoroutineStack(active.EditModeStack);
                active.EditModeStack = null;
            }

            var ctrl = active.PlayModeController;
            active.PlayModeController = null;
            if (ctrl != null)
            {
                ctrl.CancelRun();
                if (ctrl.gameObject != null)
                {
                    if (Application.isPlaying)
                        Destroy(ctrl.gameObject);
                    else
                        DestroyImmediate(ctrl.gameObject);
                }
            }

            RunCleanupActions(active.CleanupActions);

            if (active.OverloadSettings != null)
            {
                try { active.OverloadSettings.Dispose(); }
                catch (Exception ex) { Debug.LogException(ex); }
                active.OverloadSettings = null;
            }
        }

        internal static void RunCleanupActions(List<Action> cleanupActions)
        {
            if (cleanupActions == null)
                return;
            for (int i = cleanupActions.Count - 1; i >= 0; i--)
            {
                try { cleanupActions[i](); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            cleanupActions.Clear();
        }

        private static Filter[] NormalizeFilters(ExecutionSettings settings)
        {
            if (settings == null)
                return Array.Empty<Filter>();
            if (settings.filters != null && settings.filters.Length > 0)
                return settings.filters;
            if (settings.filter != null)
                return new[] { settings.filter };
            return Array.Empty<Filter>();
        }

        private static TestMode ResolveEffectiveTestMode(Filter[] filters)
        {
            TestMode mode = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null)
                    mode |= filters[i].testMode;
            }
            return mode == 0 ? TestMode.EditMode : mode;
        }

        private static RuntimeTestRunnerFilter[] ToRuntimeFilters(ExecutionSettings settings, TestMode targetMode)
        {
            var filters = NormalizeFilters(settings);
            if (filters.Length == 0)
                return null;
            bool syncOnly = settings != null && settings.runSynchronously;
            var matched = new List<RuntimeTestRunnerFilter>(filters.Length);
            for (int i = 0; i < filters.Length; i++)
            {
                var f = filters[i];
                if (f == null || f.testMode == 0 || (f.testMode & targetMode) != 0)
                {
                    matched.Add(f?.ToRuntimeTestRunnerFilter(syncOnly));
                }
            }
            return matched.Count > 0 ? matched.ToArray() : null;
        }

        internal static string GetProjectRootName()
        {
            var dataPath = Application.dataPath;
            if (!string.IsNullOrEmpty(dataPath))
            {
                string trimmed = dataPath.TrimEnd('/', '\\');
                string parentPath = Path.GetDirectoryName(trimmed);
                if (!string.IsNullOrEmpty(parentPath))
                {
                    string folderName = Path.GetFileName(parentPath);
                    if (!string.IsNullOrEmpty(folderName))
                        return folderName;
                }
            }
            return string.IsNullOrEmpty(Application.productName) ? "Tests" : Application.productName;
        }

        internal static List<ITest> CollectLeafTests(ITest root)
        {
            var list = new List<ITest>();
            CollectLeafTestsRecursive(root, list);
            return list;
        }

        private static void CollectLeafTestsRecursive(ITest node, List<ITest> leaves)
        {
            if (node == null) return;
            if (!node.IsSuite)
            {
                leaves.Add(node);
                return;
            }
            if (node.HasChildren)
            {
                var tests = node.Tests;
                for (int i = 0; i < tests.Count; i++)
                    CollectLeafTestsRecursive(tests[i], leaves);
            }
        }

        internal static void RunPrebuildSetups(ITest root, TestData testData, List<Action> cleanupActions)
        {
            var setupTypes = new HashSet<Type>();
            var setupWithDataTypes = new HashSet<Type>();
            var cleanupTypes = new HashSet<Type>();
            var cleanupWithDataTypes = new HashSet<Type>();

            var leaves = CollectLeafTests(root);
            for (int i = 0; i < leaves.Count; i++)
            {
                var mi = leaves[i].Method?.MethodInfo;
                var fixtureType = leaves[i].TypeInfo?.Type ?? mi?.DeclaringType;

                // Direct interface implementation on test fixture classes
                if (fixtureType != null && !fixtureType.IsAbstract)
                {
                    if (typeof(IPrebuildSetup).IsAssignableFrom(fixtureType))
                        setupTypes.Add(fixtureType);
                    if (typeof(IPrebuildSetupWithTestData).IsAssignableFrom(fixtureType))
                        setupWithDataTypes.Add(fixtureType);
                    if (typeof(IPostBuildCleanup).IsAssignableFrom(fixtureType))
                        cleanupTypes.Add(fixtureType);
                    if (typeof(IPostbuildCleanupWithTestData).IsAssignableFrom(fixtureType))
                        cleanupWithDataTypes.Add(fixtureType);
                }

                CollectHookAttributes(mi, setupTypes, setupWithDataTypes, cleanupTypes, cleanupWithDataTypes);
                CollectHookAttributes(fixtureType, setupTypes, setupWithDataTypes, cleanupTypes, cleanupWithDataTypes);
                CollectHookAttributes(fixtureType?.Assembly, setupTypes, setupWithDataTypes, cleanupTypes, cleanupWithDataTypes);
            }

            // Register cleanup actions before executing Setup() so any throwing Setup() still runs cleanups.
            if (cleanupActions != null)
            {
                foreach (var t in cleanupTypes)
                {
                    if (typeof(IPostBuildCleanup).IsAssignableFrom(t) && !t.IsAbstract)
                    {
                        var captured = t;
                        cleanupActions.Add(() => ((IPostBuildCleanup)Activator.CreateInstance(captured)).Cleanup());
                    }
                }
                foreach (var t in cleanupWithDataTypes)
                {
                    if (typeof(IPostbuildCleanupWithTestData).IsAssignableFrom(t) && !t.IsAbstract)
                    {
                        var captured = t;
                        cleanupActions.Add(() => ((IPostbuildCleanupWithTestData)Activator.CreateInstance(captured)).Cleanup(testData));
                    }
                }
            }

            foreach (var t in setupTypes)
            {
                if (typeof(IPrebuildSetup).IsAssignableFrom(t) && !t.IsAbstract)
                {
                    ((IPrebuildSetup)Activator.CreateInstance(t)).Setup();
                }
            }
            foreach (var t in setupWithDataTypes)
            {
                if (typeof(IPrebuildSetupWithTestData).IsAssignableFrom(t) && !t.IsAbstract)
                {
                    ((IPrebuildSetupWithTestData)Activator.CreateInstance(t)).Setup(testData);
                }
            }
        }

        private static void CollectHookAttributes(
            ICustomAttributeProvider provider,
            HashSet<Type> setupTypes,
            HashSet<Type> setupWithDataTypes,
            HashSet<Type> cleanupTypes,
            HashSet<Type> cleanupWithDataTypes)
        {
            if (provider == null) return;
            object[] attrs;
            try { attrs = provider.GetCustomAttributes(true); }
            catch { return; }

            for (int i = 0; i < attrs.Length; i++)
            {
                switch (attrs[i])
                {
                    case PrebuildSetupAttribute a:
                        TryAddType(a.TargetClass ?? ResolveTypeByName(a.TargetClassName), setupTypes);
                        break;
                    case PrebuildSetupWithTestDataAttribute a:
                        TryAddType(a.TargetClass ?? ResolveTypeByName(a.TargetClassName), setupWithDataTypes);
                        break;
                    case PostBuildCleanupAttribute a:
                        TryAddType(a.TargetClass ?? ResolveTypeByName(a.TargetClassName), cleanupTypes);
                        break;
                    case PostBuildCleanupWithTestDataAttribute a:
                        TryAddType(a.TargetClass ?? ResolveTypeByName(a.TargetClassName), cleanupWithDataTypes);
                        break;
                }
            }
        }

        private static void TryAddType(Type t, HashSet<Type> set)
        {
            if (t != null) set.Add(t);
        }

        private static Type ResolveTypeByName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;
            var t = Type.GetType(typeName, false);
            if (t != null)
                return t;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].IsDynamic) continue;
                t = assemblies[i].GetType(typeName, false);
                if (t != null) return t;
            }
            return null;
        }
    }
}
