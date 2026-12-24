// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using NUnit.Framework.Interfaces;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Logging;
using UnityEngine.TestTools.TestRunner;

namespace UnityEditor.TestRunner.TestLaunchers
{
    internal static class FilePathMetaInfo
    {
        [Serializable]
        internal class FileReference
        {
            public string FilePath;
            public int LineNumber;
        }
    }
}

namespace UnityEditor.TestTools.TestRunner.Api
{
    [Serializable]
    internal class TestRunProgress
    {
        [SerializeField]
        public string RunGuid;

        [SerializeField]
        public ExecutionSettings ExecutionSettings;

        [SerializeField]
        public bool HasFinished;

        [SerializeField]
        public float Progress;

        [SerializeField]
        public string CurrentStepName;

        [SerializeField]
        public string CurrentStageName;
    }
}

namespace UnityEditor.TestTools.TestRunner
{
    [Serializable]
    internal class ApplePlatformSetup
    {
        [SerializeField]
        private bool m_Stripping;

        public void Setup()
        {
            m_Stripping = PlayerSettings.stripEngineCode;
        }

        public void PostBuildAction()
        {
            PlayerSettings.stripEngineCode = m_Stripping;
        }
    }

    [Serializable]
    internal class PlatformSpecificSetup
    {
        [SerializeField]
        private ApplePlatformSetup m_AppleiOSPlatformSetup = new ApplePlatformSetup();

        [SerializeField]
        private ApplePlatformSetup m_AppleTvOSPlatformSetup = new ApplePlatformSetup();

        [SerializeField]
        private BuildTarget m_Target;

        public PlatformSpecificSetup()
        {
        }

        public PlatformSpecificSetup(BuildTarget target)
        {
            m_Target = target;
        }

        public void Setup()
        {
            if (m_Target == BuildTarget.iOS)
                m_AppleiOSPlatformSetup.Setup();
            else if (m_Target == BuildTarget.tvOS)
                m_AppleTvOSPlatformSetup.Setup();
        }

        public void PostBuildAction()
        {
            if (m_Target == BuildTarget.iOS)
                m_AppleiOSPlatformSetup.PostBuildAction();
            else if (m_Target == BuildTarget.tvOS)
                m_AppleTvOSPlatformSetup.PostBuildAction();
        }
    }

    [Serializable]
    internal abstract class TestLauncherBase
    {
        public abstract void Run();
    }

    [Serializable]
    internal abstract class RuntimeTestLauncherBase : TestLauncherBase
    {
    }

    [Serializable]
    internal class PlayerLauncher : RuntimeTestLauncherBase
    {
        public override void Run()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            try
            {
                api.Execute(new ExecutionSettings(new Filter { testMode = Api.TestMode.PlayMode }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(api);
            }
        }
    }

    [Serializable]
    internal class TestResultSerializer
    {
        [SerializeField] public string id;
        [SerializeField] public string fullName;
        [SerializeField] public double duration;
        [SerializeField] public string label;
        [SerializeField] public string message;
        [SerializeField] public string output;
        [SerializeField] public string site;
        [SerializeField] public string stacktrace;
        [SerializeField] public double startTimeAO;
        [SerializeField] public double endTimeAO;
        [SerializeField] public string status;
        [SerializeField] public string uniqueName;

        public static TestResultSerializer MakeFromTestResult(ITestResult result)
        {
            if (result == null)
                return new TestResultSerializer();

            return new TestResultSerializer
            {
                id = result.Test?.Id,
                fullName = result.FullName,
                duration = result.Duration,
                label = result.ResultState?.Label,
                message = result.Message,
                output = result.Output,
                site = result.ResultState?.Site.ToString(),
                stacktrace = result.StackTrace,
                startTimeAO = result.StartTime.ToOADate(),
                endTimeAO = result.EndTime.ToOADate(),
                status = result.ResultState?.Status.ToString(),
                uniqueName = result.Test?.FullName
            };
        }
    }

    [Serializable]
    internal class TestRunnerStateSerializer
    {
        [SerializeField] private HideFlags m_OriginalHideFlags;
        [SerializeField] private bool m_ShouldRestore;
        [SerializeField] private string m_TestObjectTypeName;
        [SerializeField] private ScriptableObject m_TestObject;
        [SerializeField] private string m_TestObjectTxt;
        [SerializeField] public long StartTicks;
        [SerializeField] public double StartTimeOA;
        [SerializeField] public string output;
        [SerializeField] private LogMatch[] m_ExpectedLogs;

        public bool ShouldRestore() => m_ShouldRestore;

        public void SaveContext(object testObject, LogMatch[] expectedLogs, long startTicks, DateTime startTime, string capturedOutput)
        {
            m_ShouldRestore = true;
            StartTicks = startTicks;
            StartTimeOA = startTime.ToOADate();
            output = capturedOutput;
            m_ExpectedLogs = expectedLogs;

            if (testObject is ScriptableObject so)
            {
                m_TestObject = so;
                m_OriginalHideFlags = so.hideFlags;
                m_TestObjectTypeName = so.GetType().AssemblyQualifiedName;
                m_TestObjectTxt = JsonUtility.ToJson(so);
            }
            else if (testObject != null)
            {
                m_TestObject = null;
                m_TestObjectTypeName = testObject.GetType().AssemblyQualifiedName;
                m_TestObjectTxt = JsonUtility.ToJson(testObject);
            }
        }

        public LogMatch[] RestoreExpectedLogs()
        {
            return m_ExpectedLogs ?? Array.Empty<LogMatch>();
        }
    }
}

namespace UnityEditor.TestTools.TestRunner.TestRun
{
    internal enum TaskMode
    {
        Normal = 0,
        Canceled = 1,
        Error = 2
    }

    [Serializable]
    internal class RunProgress
    {
        [SerializeField] public float progressPrTest;
        [SerializeField] public float progress;
        [SerializeField] public string stageName;
        [SerializeField] public string stepName;
    }

    [Serializable]
    internal class TaskInfo
    {
        [SerializeField] public int index;
        [SerializeField] public int stopBeforeIndex;
        [SerializeField] public int pc;
        [SerializeField] public TaskMode taskMode;
    }

    [Serializable]
    internal class TestProgress
    {
        [SerializeField] public string CurrentTest;
        [SerializeField] public string[] AllTestsToRun;
        [SerializeField] public List<string> RemainingTests = new List<string>();
        [SerializeField] public List<string> CompletedTests = new List<string>();
    }

    [Serializable]
    internal class TestJobData : ISerializationCallbackReceiver
    {
        [Serializable]
        internal class SavedProjectSettings
        {
            public bool runInBackgroundValue;
            public bool consoleErrorPaused;
        }

        [SerializeField] public string guid;
        [SerializeField] public string startTime;
        [SerializeField] public int taskPC;
        [SerializeField] public bool isRunning;
        [SerializeField] public ExecutionSettings executionSettings;
        [SerializeField] public RunProgress runProgress = new RunProgress();
        [SerializeField] public string[] existingFiles;
        [SerializeField] public int undoGroup;
        [SerializeField] public EditModeRunner editModeRunner;
        [SerializeField] public BeforeAfterTestCommandState setUpTearDownState;
        [SerializeField] public BeforeAfterTestCommandState outerUnityTestActionState;
        [SerializeField] public TestRunnerStateSerializer testRunnerStateSerializer;
        [SerializeField] public EnumerableTestState enumerableTestState;
        [SerializeField] private TaskInfo[] savedTaskInfoStack;
        [SerializeField] public TestProgress testProgress = new TestProgress();
        [SerializeField] public string InitTestScenePath;
        [SerializeField] public PlaymodeTestsController PlaymodeTestsController;
        [SerializeField] public PlaymodeTestsControllerSettings PlayModeSettings;
        [SerializeField] public PlatformSpecificSetup PlatformSpecificSetup;
        [SerializeField] public EnumerableTestState RetryRepeatState;
        [SerializeField] public SavedProjectSettings OriginalProjectSettings = new SavedProjectSettings();
        [SerializeField] public int UserApplicationIdleTime;
        [SerializeField] public int UserInteractionMode;

        [NonSerialized] public Stack<TaskInfo> taskInfoStack = new Stack<TaskInfo>();
        [NonSerialized] public bool isHandledByRunner;
        [NonSerialized] public SceneSetup[] SceneSetup;
        [NonSerialized] public object[] Tasks;
        [NonSerialized] public ITest testTree;
        [NonSerialized] public object testFilter;
        [NonSerialized] public ITest[] filteredTests;
        [NonSerialized] public TestStartedEvent TestStartedEvent;
        [NonSerialized] public TestFinishedEvent TestFinishedEvent;
        [NonSerialized] public RunStartedEvent RunStartedEvent;
        [NonSerialized] public RunFinishedEvent RunFinishedEvent;
        [NonSerialized] public object Context;
        [NonSerialized] public object ConstructDelegator;
        [NonSerialized] public List<ITestResult> TestResults;
        [NonSerialized] public Scene InitTestScene;
        [NonSerialized] public BuildPlayerOptions PlayerBuildOptions;
        [NonSerialized] public RuntimePlatform? TargetRuntimePlatform;

        public void OnBeforeSerialize()
        {
            savedTaskInfoStack = taskInfoStack != null ? taskInfoStack.ToArray() : Array.Empty<TaskInfo>();
        }

        public void OnAfterDeserialize()
        {
            taskInfoStack = new Stack<TaskInfo>();
            if (savedTaskInfoStack != null)
            {
                for (int i = savedTaskInfoStack.Length - 1; i >= 0; i--)
                {
                    if (savedTaskInfoStack[i] != null)
                        taskInfoStack.Push(savedTaskInfoStack[i]);
                }
            }
        }
    }
}
