// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.TestRunner.TestLaunchers
{
    internal class RemotePlayerLogController : ScriptableSingleton<RemotePlayerLogController>
    {
        private BuildTarget m_BuildTarget;
        private string m_LogDirectory;
        private StreamWriter m_Writer;

        internal BuildTarget BuildTarget => m_BuildTarget;

        public void SetBuildTarget(BuildTarget buildTarget)
        {
            m_BuildTarget = buildTarget;
        }

        public void SetLogsDirectory(string dir)
        {
            m_LogDirectory = dir;
        }

        public void StartLogWriters()
        {
            if (string.IsNullOrEmpty(m_LogDirectory))
                return;

            Directory.CreateDirectory(m_LogDirectory);
            string path = Path.Combine(m_LogDirectory, "DeviceLogs.txt");
            m_Writer = new StreamWriter(path, true);
        }

        public void StopLogWriters()
        {
            if (m_Writer != null)
            {
                m_Writer.Flush();
                m_Writer.Dispose();
                m_Writer = null;
            }
        }

        public void WriteLog(string message)
        {
            m_Writer?.WriteLine(message);
        }
    }
}
