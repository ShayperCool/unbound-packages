using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    [Serializable]
    public class BuildLog : IBuildLogger, IDeferredBuildLogger
    {
        [Serializable]
        internal class LogEntry
        {
            public LogLevel Level;
            public string Message;
        }

        [Serializable]
        internal class LogStep
        {
            public string Name;
            public LogLevel Level;
            public long StartUs;
            public long DurationUs;
            public int ThreadId;
            public List<LogEntry> Entries = new List<LogEntry>();
        }

        private readonly object m_Lock = new object();
        private readonly long m_OriginTicks;
        private readonly Dictionary<string, string> m_MetaData = new Dictionary<string, string>();
        private readonly List<LogStep> m_CompletedSteps = new List<LogStep>();
        private readonly Dictionary<int, Stack<LogStep>> m_ActiveStepsByThread = new Dictionary<int, Stack<LogStep>>();
        private readonly List<LogEntry> m_RootEntries = new List<LogEntry>();
        private readonly bool m_OnThread;

        public BuildLog()
            : this(false)
        {
        }

        public BuildLog(bool onThread)
        {
            m_OnThread = onThread;
            m_OriginTicks = Stopwatch.GetTimestamp();
        }

        public void AddMetaData(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
                return;

            lock (m_Lock)
            {
                m_MetaData[key] = value ?? string.Empty;
            }
        }

        public void BeginBuildStep(LogLevel level, string stepName, bool multiThreaded)
        {
            int tid = Thread.CurrentThread.ManagedThreadId;
            lock (m_Lock)
            {
                if (!m_ActiveStepsByThread.TryGetValue(tid, out var stack))
                {
                    stack = new Stack<LogStep>();
                    m_ActiveStepsByThread[tid] = stack;
                }

                var step = new LogStep
                {
                    Name = stepName ?? string.Empty,
                    Level = level,
                    StartUs = ElapsedMicros(),
                    ThreadId = tid
                };
                stack.Push(step);
            }
        }

        public void EndBuildStep()
        {
            int tid = Thread.CurrentThread.ManagedThreadId;
            lock (m_Lock)
            {
                if (!m_ActiveStepsByThread.TryGetValue(tid, out var stack) || stack.Count == 0)
                    return;

                var step = stack.Pop();
                long nowUs = ElapsedMicros();
                step.DurationUs = Math.Max(0L, nowUs - step.StartUs);
                m_CompletedSteps.Add(step);
            }
        }

        public void AddEntry(LogLevel level, string msg)
        {
            string formatted = FormatEntryMessage(level, msg);
            var entry = new LogEntry { Level = level, Message = formatted };
            int tid = Thread.CurrentThread.ManagedThreadId;

            lock (m_Lock)
            {
                if (m_ActiveStepsByThread.TryGetValue(tid, out var stack) && stack.Count > 0)
                    stack.Peek().Entries.Add(entry);
                else
                    m_RootEntries.Add(entry);
            }
        }

        void IDeferredBuildLogger.HandleDeferredEventStream(IEnumerable<DeferredEvent> events)
        {
            if (events == null)
                return;

            lock (m_Lock)
            {
                foreach (var ev in events)
                {
                    var step = new LogStep
                    {
                        Name = ev.Name ?? string.Empty,
                        Level = ev.Level,
                        StartUs = TicksToMicros(ev.StartTicks - m_OriginTicks),
                        DurationUs = Math.Max(0L, TicksToMicros(ev.DurationTicks)),
                        ThreadId = ev.ThreadId
                    };
                    if (!string.IsNullOrEmpty(ev.Message))
                        step.Entries.Add(new LogEntry { Level = ev.Level, Message = FormatEntryMessage(ev.Level, ev.Message) });
                    m_CompletedSteps.Add(step);
                }
            }
        }

        public string FormatForTraceEventProfiler()
        {
            lock (m_Lock)
            {
                var sb = new StringBuilder(1024);
                sb.Append("{\n");
                AppendJsonField(sb, "Date", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), trailingComma: true);
                AppendJsonField(sb, "UnityVersion", Application.unityVersion ?? "6000.0.71f1", trailingComma: true);
                AppendJsonField(sb, "com.unity.scriptablebuildpipeline", "2.6.2", trailingComma: true);

                foreach (var kvp in m_MetaData)
                    AppendJsonField(sb, kvp.Key, kvp.Value, trailingComma: true);

                sb.Append("  \"traceEvents\": [\n");
                bool hasRoot = m_RootEntries.Count > 0;
                int totalSteps = m_CompletedSteps.Count + (hasRoot ? 1 : 0);
                int written = 0;

                if (hasRoot)
                {
                    var rootStep = new LogStep
                    {
                        Name = "BuildLog",
                        Level = LogLevel.Info,
                        StartUs = 0,
                        DurationUs = ElapsedMicros(),
                        ThreadId = Thread.CurrentThread.ManagedThreadId,
                        Entries = m_RootEntries
                    };
                    written++;
                    AppendTraceStep(sb, rootStep, trailingComma: written < totalSteps);
                }

                for (int i = 0; i < m_CompletedSteps.Count; i++)
                {
                    written++;
                    AppendTraceStep(sb, m_CompletedSteps[i], trailingComma: written < totalSteps);
                }

                sb.Append("  ]\n");
                sb.Append("}\n");
                return sb.ToString();
            }
        }

        private static void AppendTraceStep(StringBuilder sb, LogStep step, bool trailingComma)
        {
            sb.Append("    {\"name\": \"");
            AppendJsonEscaped(sb, step.Name);
            sb.Append("\", \"ph\": \"X\", \"dur\": ");
            sb.Append(step.DurationUs.ToString(CultureInfo.InvariantCulture));
            sb.Append(", \"tid\": ");
            sb.Append(step.ThreadId.ToString(CultureInfo.InvariantCulture));
            sb.Append(", \"ts\": ");
            sb.Append(step.StartUs.ToString(CultureInfo.InvariantCulture));
            sb.Append(", \"pid\": 1");

            if (step.Entries.Count > 0)
            {
                sb.Append(", \"args\": {\"Messages\": \"");
                for (int j = 0; j < step.Entries.Count; j++)
                {
                    if (j > 0)
                        sb.Append("\\n");
                    AppendJsonEscaped(sb, step.Entries[j].Message);
                }
                sb.Append("\"}");
            }

            sb.Append(trailingComma ? "},\n" : "}\n");
        }

        private long ElapsedMicros()
        {
            return TicksToMicros(Stopwatch.GetTimestamp() - m_OriginTicks);
        }

        private static long TicksToMicros(long ticks)
        {
            if (ticks <= 0)
                return 0L;
            return (long)(ticks * (1_000_000.0 / Stopwatch.Frequency));
        }

        private static string FormatEntryMessage(LogLevel level, string msg)
        {
            msg ??= string.Empty;
            switch (level)
            {
                case LogLevel.Warning:
                    return "Warning: " + msg;
                case LogLevel.Error:
                    return "Error: " + msg;
                default:
                    return msg;
            }
        }

        private static void AppendJsonField(StringBuilder sb, string key, string value, bool trailingComma)
        {
            sb.Append("  \"");
            AppendJsonEscaped(sb, key);
            sb.Append("\": \"");
            AppendJsonEscaped(sb, value);
            sb.Append(trailingComma ? "\",\n" : "\"\n");
        }

        private static void AppendJsonEscaped(StringBuilder sb, string value)
        {
            if (string.IsNullOrEmpty(value))
                return;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.AppendFormat(CultureInfo.InvariantCulture, "\\u{0:x4}", (int)c);
                        else
                            sb.Append(c);
                        break;
                }
            }
        }
    }
}
