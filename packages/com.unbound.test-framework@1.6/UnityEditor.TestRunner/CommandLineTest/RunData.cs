// MIT License - Copyright (c) 2026 Unbound Contributors

using System;

namespace UnityEditor.TestTools.TestRunner.CommandLineTest
{
    [Serializable]
    internal class ExecutionSettings
    {
        public string TestResultsFile;
        public string DeviceLogsDirectory;
    }

    internal class RunData : ScriptableSingleton<RunData>
    {
        public bool isRunning;
        public string testResultsFile;
    }
}
