using System;
using System.Collections.Generic;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public enum LogLevel
    {
        Error = 0,
        Warning = 1,
        Info = 2,
        Verbose = 3
    }

    public interface IBuildLogger : IContextObject
    {
        void AddEntry(LogLevel level, string msg);
        void BeginBuildStep(LogLevel level, string stepName, bool subStepsCanBeThreaded);
        void EndBuildStep();
    }

    public struct ScopedBuildStep : IDisposable
    {
        private readonly IBuildLogger m_Log;

        internal ScopedBuildStep(IBuildLogger log, LogLevel level, string stepName, bool multiThreaded)
        {
            m_Log = log;
            m_Log?.BeginBuildStep(level, stepName, multiThreaded);
        }

        internal ScopedBuildStep(IBuildLogger log, LogLevel level, string stepName, string context)
        {
            m_Log = log;
            if (m_Log != null)
            {
                m_Log.BeginBuildStep(level, stepName, false);
                if (!string.IsNullOrEmpty(context))
                    m_Log.AddEntry(level, context);
            }
        }

        void IDisposable.Dispose()
        {
            m_Log?.EndBuildStep();
        }
    }

    public static class BuildLoggerExternsions
    {
        public static void AddEntrySafe(this IBuildLogger log, LogLevel level, string msg)
        {
            log?.AddEntry(level, msg);
        }

        public static ScopedBuildStep ScopedStep(this IBuildLogger log, LogLevel level, string stepName, bool multiThreaded = false)
        {
            return new ScopedBuildStep(log, level, stepName, multiThreaded);
        }

        public static ScopedBuildStep ScopedStep(this IBuildLogger log, LogLevel level, string stepName, string context)
        {
            return new ScopedBuildStep(log, level, stepName, context);
        }
    }

    internal struct DeferredEvent
    {
        public string Name;
        public long StartTicks;
        public long DurationTicks;
        public int ThreadId;
        public LogLevel Level;
        public string Message;
    }

    internal interface IDeferredBuildLogger
    {
        void HandleDeferredEventStream(IEnumerable<DeferredEvent> events);
    }
}
