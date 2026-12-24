// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class ParsingErrors : Exception
    {
        public partial class ParsingIssue
        {
            public string Issue { get; }
            public int Index { get; }
            public int Length { get; }

            public ParsingIssue(string issue, int index, int length)
            {
                Issue = issue;
                Index = index;
                Length = length;
            }
        }

        private Format m_Result;
        private readonly List<ParsingIssue> m_Issues = new List<ParsingIssue>();

        public List<ParsingIssue> Issues => m_Issues;
        public bool HasIssues => m_Issues.Count > 0;

        public string MessageShort
        {
            get
            {
                if (m_Issues.Count == 0)
                    return string.Empty;
                if (m_Issues.Count == 1)
                    return m_Issues[0].Issue;
                var sb = new StringBuilder();
                for (int i = 0; i < m_Issues.Count; i++)
                {
                    if (i > 0) sb.Append("; ");
                    sb.Append(m_Issues[i].Issue);
                }
                return sb.ToString();
            }
        }

        public override string Message =>
            $"Error parsing format string: {MessageShort} ({m_Issues.Count} issue(s))";

        public ParsingErrors() { }

        public void Init(Format result)
        {
            m_Result = result;
            m_Issues.Clear();
        }

        public void AddIssue(string issue, int startIndex, int endIndex)
        {
            m_Issues.Add(new ParsingIssue(issue, startIndex, Math.Max(0, endIndex - startIndex)));
        }

        public void Clear()
        {
            m_Result = null;
            m_Issues.Clear();
        }
    }
}
