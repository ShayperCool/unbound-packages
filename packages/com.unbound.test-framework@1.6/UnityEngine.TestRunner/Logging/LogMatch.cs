// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Text.RegularExpressions;

namespace UnityEngine.TestTools.Logging
{
    [Serializable]
    internal class LogMatch
    {
        [SerializeField]
        private bool m_UseRegex;

        [SerializeField]
        private string m_Message;

        [SerializeField]
        private string m_MessageRegex;

        [SerializeField]
        private string m_LogType;

        [NonSerialized]
        private Regex m_CompiledRegex;

        [NonSerialized]
        private LogType? m_ParsedLogType;

        public string Message
        {
            get => m_Message;
            set
            {
                m_Message = value;
                m_UseRegex = false;
                m_MessageRegex = null;
                m_CompiledRegex = null;
            }
        }

        public Regex MessageRegex
        {
            get
            {
                if (!m_UseRegex)
                    return null;
                if (m_CompiledRegex == null && m_MessageRegex != null)
                    m_CompiledRegex = new Regex(m_MessageRegex);
                return m_CompiledRegex;
            }
            set
            {
                m_CompiledRegex = value;
                if (value != null)
                {
                    m_MessageRegex = value.ToString();
                    m_UseRegex = true;
                }
                else
                {
                    m_MessageRegex = null;
                    m_UseRegex = false;
                }
            }
        }

        public LogType? LogType
        {
            get
            {
                if (!m_ParsedLogType.HasValue && !string.IsNullOrEmpty(m_LogType))
                {
                    if (Enum.TryParse<LogType>(m_LogType, out var parsed))
                        m_ParsedLogType = parsed;
                }
                return m_ParsedLogType;
            }
            set
            {
                m_ParsedLogType = value;
                m_LogType = value.HasValue ? value.Value.ToString() : null;
            }
        }

        public bool Matches(LogType type, string message)
        {
            var expectedType = LogType;
            if (expectedType.HasValue && expectedType.Value != type)
                return false;

            if (m_UseRegex)
            {
                var rx = MessageRegex;
                return rx != null && rx.IsMatch(message ?? string.Empty);
            }

            return string.Equals(m_Message, message, StringComparison.Ordinal);
        }

        public override string ToString()
        {
            string pattern = m_UseRegex ? m_MessageRegex : m_Message;
            return $"[{m_LogType}] {pattern}";
        }
    }
}
