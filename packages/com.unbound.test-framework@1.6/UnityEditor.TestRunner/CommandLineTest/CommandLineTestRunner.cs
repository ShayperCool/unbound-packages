// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.TestRunner.CommandLineParser;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.TestRunner;
using UnityEngine.TestTools.TestRunner.Callbacks;
using UnityEngine.TestTools.TestRunner.GUI;
using ApiExecutionSettings = UnityEditor.TestTools.TestRunner.Api.ExecutionSettings;
using ApiTestMode = UnityEditor.TestTools.TestRunner.Api.TestMode;
using EngineTestMode = UnityEngine.TestTools.TestMode;

namespace UnityEditor.TestTools.TestRunner.CommandLineTest
{
    [InitializeOnLoad]
    internal static class CommandLineTestRunner
    {
        private const string kSessionCliPendingPlayMode = "Unbound.TestRunner.CliPendingPlayMode";
        private const string kSessionCliStarted = "Unbound.TestRunner.CliStarted";
        private const string kSessionCliResultsPath = "Unbound.TestRunner.CliResultsPath";
        private const string kSessionCliFilter = "Unbound.TestRunner.CliFilter";
        private const string kSessionCliCategory = "Unbound.TestRunner.CliCategory";
        private const string kSessionCliAssemblies = "Unbound.TestRunner.CliAssemblies";
        private const string kSessionCliOrderedFile = "Unbound.TestRunner.CliOrderedFile";

        private static bool s_PlayModeLaunchTriggered;
        private static bool s_EditModeLaunchTriggered;

        static CommandLineTestRunner()
        {
            var args = Environment.GetCommandLineArgs();
            if (args == null || args.Length == 0)
                return;

            bool runTests = false;
            string testPlatform = "EditMode";
            string resultsPath = null;
            string[] testFilter = null;
            string[] testCategory = null;
            string[] assemblyNames = null;
            string orderedListFile = null;
            bool runSynchronously = false;
            int heartbeatTimeout = 600;

            var optionSet = new CommandLineOptionSet(
                new CommandLineOption("runTests", () => runTests = true),
                new CommandLineOption("testPlatform", v => { if (!string.IsNullOrEmpty(v)) testPlatform = v; }),
                new CommandLineOption("testResults", v => resultsPath = v),
                new CommandLineOption("testFilter", v => testFilter = v),
                new CommandLineOption("testCategory", v => testCategory = v),
                new CommandLineOption("assemblyNames", v => assemblyNames = v),
                new CommandLineOption("orderedTestListFile", v => orderedListFile = v),
                new CommandLineOption("runSynchronously", () => runSynchronously = true),
                new CommandLineOption("playerHeartbeatTimeout", v =>
                {
                    if (int.TryParse(v, out int parsed) && parsed > 0)
                        heartbeatTimeout = parsed;
                }));

            optionSet.Parse(args);

            if (!runTests)
                return;

            if (string.IsNullOrEmpty(resultsPath))
            {
                resultsPath = Path.Combine(Application.persistentDataPath, "TestResults.xml");
            }

            if (string.Equals(testPlatform, "PlayMode", StringComparison.OrdinalIgnoreCase))
            {
                HandlePlayModeCli(resultsPath, testFilter, testCategory, assemblyNames, orderedListFile);
            }
            else if (string.Equals(testPlatform, "EditMode", StringComparison.OrdinalIgnoreCase)
                || string.Equals(testPlatform, "Editor", StringComparison.OrdinalIgnoreCase))
            {
                HandleEditModeCli(resultsPath, testFilter, testCategory, assemblyNames, orderedListFile, runSynchronously, heartbeatTimeout);
            }
            else
            {
                Debug.LogError($"Unsupported -testPlatform value '{testPlatform}'. Supported platforms in Editor batchmode are EditMode and PlayMode.");
                EditorApplication.Exit(3);
            }
        }

        private static void HandleEditModeCli(
            string resultsPath,
            string[] testFilter,
            string[] testCategory,
            string[] assemblyNames,
            string orderedListFile,
            bool runSynchronously,
            int heartbeatTimeout)
        {
            if (SessionState.GetBool(kSessionCliStarted, false) || s_EditModeLaunchTriggered)
                return;

            s_EditModeLaunchTriggered = true;
            SessionState.SetBool(kSessionCliStarted, true);

            void LaunchEditMode()
            {
                EditorApplication.update -= LaunchEditMode;

                try
                {
                    var filter = new Filter
                    {
                        testMode = ApiTestMode.EditMode,
                        groupNames = testFilter,
                        categoryNames = testCategory,
                        assemblyNames = assemblyNames
                    };

                    var settings = new ApiExecutionSettings(filter)
                    {
                        runSynchronously = runSynchronously,
                        playerHeartbeatTimeout = heartbeatTimeout,
                        orderedTestNames = ReadOrderedTestList(orderedListFile)
                    };

                    var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                    var saver = ScriptableObject.CreateInstance<ResultsSavingCallbacks>();
                    saver.ResultFilePath = resultsPath;
                    saver.ExitOnCompletion = true;

                    var logger = ScriptableObject.CreateInstance<LogSavingCallbacks>();
                    api.RegisterCallbacks(logger, priority: 10);
                    api.RegisterCallbacks(saver, priority: -10);

                    api.Execute(settings);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    EditorApplication.Exit(3);
                }
            }

            EditorApplication.update += LaunchEditMode;
        }

        private static void HandlePlayModeCli(
            string resultsPath,
            string[] testFilter,
            string[] testCategory,
            string[] assemblyNames,
            string orderedListFile)
        {
            if (!SessionState.GetBool(kSessionCliStarted, false))
            {
                SessionState.SetBool(kSessionCliStarted, true);
                SessionState.SetBool(kSessionCliPendingPlayMode, true);
                SessionState.SetString(kSessionCliResultsPath, resultsPath ?? string.Empty);
                SessionState.SetString(kSessionCliFilter, testFilter != null ? string.Join(";", testFilter) : string.Empty);
                SessionState.SetString(kSessionCliCategory, testCategory != null ? string.Join(";", testCategory) : string.Empty);
                SessionState.SetString(kSessionCliAssemblies, assemblyNames != null ? string.Join(";", assemblyNames) : string.Empty);
                SessionState.SetString(kSessionCliOrderedFile, orderedListFile ?? string.Empty);

                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

                void EnterPlay()
                {
                    EditorApplication.update -= EnterPlay;
                    if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        EditorApplication.EnterPlaymode();
                    }
                    else if (EditorApplication.isPlaying)
                    {
                        LaunchPlayModeControllerIfPending();
                    }
                }

                EditorApplication.update += EnterPlay;
                return;
            }

            if (SessionState.GetBool(kSessionCliPendingPlayMode, false))
            {
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                EditorApplication.update += PollForPlayModeReady;
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                LaunchPlayModeControllerIfPending();
            }
        }

        private static void PollForPlayModeReady()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.update -= PollForPlayModeReady;
                LaunchPlayModeControllerIfPending();
            }
        }

        private static void LaunchPlayModeControllerIfPending()
        {
            if (s_PlayModeLaunchTriggered || !SessionState.GetBool(kSessionCliPendingPlayMode, false))
                return;

            s_PlayModeLaunchTriggered = true;
            SessionState.SetBool(kSessionCliPendingPlayMode, false);

            string resultsPath = SessionState.GetString(kSessionCliResultsPath, string.Empty);
            string[] testFilter = SplitSemicolon(SessionState.GetString(kSessionCliFilter, string.Empty));
            string[] testCategory = SplitSemicolon(SessionState.GetString(kSessionCliCategory, string.Empty));
            string[] assemblyNames = SplitSemicolon(SessionState.GetString(kSessionCliAssemblies, string.Empty));
            string orderedFile = SessionState.GetString(kSessionCliOrderedFile, string.Empty);

            var cleanupActions = new List<Action>();

            try
            {
                var assemblies = TestRunnerApi.DiscoverTestAssemblies(ApiTestMode.PlayMode);
                var asmNames = new List<string>(assemblies.Count);
                for (int i = 0; i < assemblies.Count; i++)
                    asmNames.Add(assemblies[i].GetName().Name);

                var runtimeFilter = new RuntimeTestRunnerFilter
                {
                    testMode = TestPlatform.PlayMode,
                    groupNames = testFilter,
                    categoryNames = testCategory,
                    assemblyNames = assemblyNames
                };

                var orderedNames = ReadOrderedTestList(orderedFile);
                var previewRoot = UnityTestExecutionEngine.BuildTestTree(
                    TestRunnerApi.GetProjectRootName(),
                    assemblies,
                    TestPlatform.PlayMode,
                    isEditorOnly: false,
                    new[] { runtimeFilter },
                    orderedNames,
                    0);
                var testData = new TestData(EngineTestMode.PlayMode, Application.platform, TestRunnerApi.CollectLeafTests(previewRoot));
                TestRunnerApi.RunPrebuildSetups(previewRoot, testData, cleanupActions);

                var go = new GameObject(PlaymodeTestsController.kPlaymodeTestControllerName);
                UnityEngine.Object.DontDestroyOnLoad(go);

                var controller = go.AddComponent<PlaymodeTestsController>();
                var runnerCb = go.AddComponent<PlayModeRunnerCallback>();
                controller.AssembliesWithTests = asmNames;
                controller.settings = new PlaymodeTestsControllerSettings
                {
                    filters = new[] { runtimeFilter },
                    orderedTestNames = orderedNames,
                    automated = true
                };
                controller.RunInfrastructureHasRegistered = true;

                TestAdaptorCache adaptorCache = null;
                controller.runStartedEvent.AddListener(t =>
                {
                    runnerCb.OnRunStarted(t);
                    adaptorCache = new TestAdaptorCache(t, ApiTestMode.PlayMode);
                    CallbacksHolder.instance.NotifyRunStarted(adaptorCache.Root);
                });
                controller.testStartedEvent.AddListener(t =>
                {
                    runnerCb.TestStarted(t);
                    CallbacksHolder.instance.NotifyTestStarted(adaptorCache != null ? adaptorCache.Resolve(t) : new TestAdaptor(t, ApiTestMode.PlayMode));
                });
                controller.testFinishedEvent.AddListener(r =>
                {
                    runnerCb.TestFinished(r);
                    CallbacksHolder.instance.NotifyTestFinished(adaptorCache != null ? adaptorCache.WrapResult(r) : new TestResultAdaptor(r, ApiTestMode.PlayMode));
                });
                controller.runFinishedEvent.AddListener(r => runnerCb.RunFinished(r));

                controller.OnCompleted = r =>
                {
                    try
                    {
                        var adaptor = r != null
                            ? (adaptorCache != null ? adaptorCache.WrapResult(r) : new TestResultAdaptor(r, ApiTestMode.PlayMode))
                            : null;
                        if (adaptor != null)
                        {
                            CallbacksHolder.instance.NotifyRunFinished(adaptor);
                            if (!string.IsNullOrEmpty(resultsPath))
                            {
                                Debug.Log($"Saving results to: {resultsPath}");
                                TestRunnerApi.SaveResultToFile(adaptor, resultsPath);
                            }
                        }

                        TestRunnerApi.RunCleanupActions(cleanupActions);
                        ClearSessionKeys();
                        int exitCode = (adaptor != null && adaptor.FailCount > 0) ? 2 : 0;
                        EditorApplication.Exit(exitCode);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        TestRunnerApi.RunCleanupActions(cleanupActions);
                        ClearSessionKeys();
                        EditorApplication.Exit(3);
                    }
                };

                controller.BeginRun();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                TestRunnerApi.RunCleanupActions(cleanupActions);
                ClearSessionKeys();
                EditorApplication.Exit(3);
            }
        }

        private static void ClearSessionKeys()
        {
            SessionState.EraseBool(kSessionCliPendingPlayMode);
            SessionState.EraseBool(kSessionCliStarted);
            SessionState.EraseString(kSessionCliResultsPath);
            SessionState.EraseString(kSessionCliFilter);
            SessionState.EraseString(kSessionCliCategory);
            SessionState.EraseString(kSessionCliAssemblies);
            SessionState.EraseString(kSessionCliOrderedFile);
        }

        private static string[] SplitSemicolon(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return null;
            var parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts : null;
        }

        private static string[] ReadOrderedTestList(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;
            return File.ReadAllLines(path);
        }
    }
}
