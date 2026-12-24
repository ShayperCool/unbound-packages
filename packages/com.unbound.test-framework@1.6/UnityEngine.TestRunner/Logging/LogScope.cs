// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.TestTools.TestRunner;

namespace UnityEngine.TestTools.Logging
{
    internal readonly struct CapturedLogEvent
    {
        public readonly LogType LogType;
        public readonly string Message;
        public readonly string StackTrace;

        public CapturedLogEvent(LogType logType, string message, string stackTrace)
        {
            LogType = logType;
            Message = message;
            StackTrace = stackTrace;
        }
    }

    internal sealed class LogScope : IDisposable
    {
        private static readonly Stack<LogScope> s_ActiveScopes = new Stack<LogScope>(4);
        private static LogScope s_Current;
        private static bool s_FallbackIgnoreFailingMessages;

        private readonly object m_Lock = new object();
        private readonly Queue<LogMatch> m_ExpectedLogs = new Queue<LogMatch>(8);
        private readonly Queue<CapturedLogEvent> m_UnexpectedLogs = new Queue<CapturedLogEvent>(8);
        private readonly Queue<CapturedLogEvent> m_FailingLogs = new Queue<CapturedLogEvent>(4);
        private readonly StringBuilder m_CapturedOutput = new StringBuilder(256);

        private bool m_IgnoreFailingMessages;
        private bool m_Disposed;

        public static LogScope Current => s_Current;

        public static bool IgnoreFailingMessagesStatic
        {
            get => s_Current != null ? s_Current.m_IgnoreFailingMessages : s_FallbackIgnoreFailingMessages;
            set
            {
                if (s_Current != null)
                {
                    s_Current.m_IgnoreFailingMessages = value;
                }
                else
                {
                    s_FallbackIgnoreFailingMessages = value;
                }
            }
        }

        public bool IgnoreFailingMessages
        {
            get => m_IgnoreFailingMessages;
            set => m_IgnoreFailingMessages = value;
        }

        public LogScope()
        {
            m_IgnoreFailingMessages = false;
            s_FallbackIgnoreFailingMessages = false;
            s_ActiveScopes.Push(this);
            s_Current = this;
            Application.logMessageReceivedThreaded += OnLogReceived;
        }

        public void ResetForTest()
        {
            lock (m_Lock)
            {
                m_IgnoreFailingMessages = false;
                m_ExpectedLogs.Clear();
                m_UnexpectedLogs.Clear();
                m_FailingLogs.Clear();
                m_CapturedOutput.Clear();
            }
        }

        public void AddExpected(LogMatch match)
        {
            lock (m_Lock)
            {
                m_ExpectedLogs.Enqueue(match);
            }
        }

        public LogMatch[] SnapshotExpectedLogs()
        {
            lock (m_Lock)
            {
                return m_ExpectedLogs.Count == 0 ? Array.Empty<LogMatch>() : m_ExpectedLogs.ToArray();
            }
        }

        public void RestoreExpectedLogs(LogMatch[] expected)
        {
            lock (m_Lock)
            {
                m_ExpectedLogs.Clear();
                if (expected == null) return;
                for (int i = 0; i < expected.Length; i++)
                {
                    if (expected[i] != null)
                        m_ExpectedLogs.Enqueue(expected[i]);
                }
            }
        }

        public string GetCapturedOutput()
        {
            lock (m_Lock)
            {
                return m_CapturedOutput.Length == 0 ? string.Empty : m_CapturedOutput.ToString();
            }
        }

        public void NoUnexpectedReceived()
        {
            CapturedLogEvent? unexpected = null;
            lock (m_Lock)
            {
                if (m_UnexpectedLogs.Count > 0)
                {
                    unexpected = m_UnexpectedLogs.Dequeue();
                    m_UnexpectedLogs.Clear();
                }
            }

            if (unexpected.HasValue)
            {
                throw new UnhandledLogMessageException(unexpected.Value.LogType, unexpected.Value.Message);
            }
        }

        public bool TryGetFailingLog(out CapturedLogEvent failingLog)
        {
            lock (m_Lock)
            {
                if (!m_IgnoreFailingMessages && m_FailingLogs.Count > 0)
                {
                    failingLog = m_FailingLogs.Dequeue();
                    return true;
                }
            }
            failingLog = default;
            return false;
        }

        public bool TryGetUnexpectedLog(out CapturedLogEvent unexpectedLog)
        {
            lock (m_Lock)
            {
                if (m_UnexpectedLogs.Count > 0)
                {
                    unexpectedLog = m_UnexpectedLogs.Dequeue();
                    return true;
                }
            }
            unexpectedLog = default;
            return false;
        }

        public bool TryGetUnfulfilledExpectedLog(out LogMatch expectedLog)
        {
            lock (m_Lock)
            {
                if (m_ExpectedLogs.Count > 0)
                {
                    expectedLog = m_ExpectedLogs.Dequeue();
                    return true;
                }
            }
            expectedLog = null;
            return false;
        }

        private void OnLogReceived(string condition, string stackTrace, LogType type)
        {
            lock (m_Lock)
            {
                if (m_CapturedOutput.Length > 0)
                    m_CapturedOutput.Append('\n');
                m_CapturedOutput.Append(condition);

                if (m_ExpectedLogs.Count > 0)
                {
                    var nextExpected = m_ExpectedLogs.Peek();
                    if (nextExpected.Matches(type, condition))
                    {
                        m_ExpectedLogs.Dequeue();
                        return;
                    }
                }

                var ev = new CapturedLogEvent(type, condition ?? string.Empty, stackTrace ?? string.Empty);
                m_UnexpectedLogs.Enqueue(ev);

                if (!m_IgnoreFailingMessages && IsFailingLogType(type))
                {
                    m_FailingLogs.Enqueue(ev);
                }
            }
        }

        private static bool IsFailingLogType(LogType type)
        {
            return type == LogType.Error || type == LogType.Assert || type == LogType.Exception;
        }

        public void Dispose()
        {
            if (m_Disposed) return;
            m_Disposed = true;
            Application.logMessageReceivedThreaded -= OnLogReceived;

            lock (m_Lock)
            {
                m_ExpectedLogs.Clear();
                m_UnexpectedLogs.Clear();
                m_FailingLogs.Clear();
                m_CapturedOutput.Clear();
            }

            if (s_ActiveScopes.Count > 0 && ReferenceEquals(s_ActiveScopes.Peek(), this))
            {
                s_ActiveScopes.Pop();
            }
            else if (s_ActiveScopes.Count > 0)
            {
                // Unwind if disposed out of order
                var temp = new Stack<LogScope>(s_ActiveScopes.Count);
                while (s_ActiveScopes.Count > 0)
                {
                    var top = s_ActiveScopes.Pop();
                    if (!ReferenceEquals(top, this))
                        temp.Push(top);
                }
                while (temp.Count > 0)
                    s_ActiveScopes.Push(temp.Pop());
            }

            s_Current = s_ActiveScopes.Count > 0 ? s_ActiveScopes.Peek() : null;
        }
    }
}
