using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using JetBrains.Annotations;

namespace UnityEditor.ShaderGraph
{
    public class ShaderStringBuilder : IDisposable
    {
        [ThreadStatic] private static Stack<StringBuilder> t_Pool;
        private static readonly string[] s_Indents = BuildIndentCache();

        private StringBuilder m_Builder;
        private int m_IndentationLevel;
        private readonly bool m_HumanReadable;
        private bool m_NeedsIndent = true;

        private static Stack<StringBuilder> GetPool()
        {
            if (t_Pool == null)
                t_Pool = new Stack<StringBuilder>(8);
            return t_Pool;
        }

        private static string[] BuildIndentCache()
        {
            var arr = new string[16];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = new string(' ', i * 4);
            return arr;
        }

        public ShaderStringBuilder(int indentationLevel = 0, int stringBuilderSize = 8192, bool humanReadable = false)
        {
            m_IndentationLevel = Math.Max(0, indentationLevel);
            m_HumanReadable = humanReadable;
            var pool = GetPool();
            if (pool.Count > 0)
            {
                m_Builder = pool.Pop();
                m_Builder.Clear();
                if (m_Builder.Capacity < stringBuilderSize)
                    m_Builder.EnsureCapacity(stringBuilderSize);
            }
            else
            {
                m_Builder = new StringBuilder(stringBuilderSize);
            }
        }

        public void TryAppendIndentation()
        {
            if (!m_NeedsIndent)
                return;
            m_NeedsIndent = false;
            int level = m_IndentationLevel;
            if (level <= 0)
                return;
            if (level < s_Indents.Length)
                m_Builder.Append(s_Indents[level]);
            else
                m_Builder.Append(' ', level * 4);
        }

        public void Append(string value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            TryAppendIndentation();
            m_Builder.Append(value);
        }

        public void Append(string value, int start, int count)
        {
            if (string.IsNullOrEmpty(value) || count <= 0)
                return;
            TryAppendIndentation();
            m_Builder.Append(value, start, count);
        }

        [StringFormatMethod("formatString")]
        public void Append(string formatString, params object[] args)
        {
            TryAppendIndentation();
            m_Builder.AppendFormat(CultureInfo.InvariantCulture, formatString, args);
        }

        public void AppendNewLine()
        {
            m_Builder.Append('\n');
            m_NeedsIndent = true;
        }

        public void AppendSpaces(int count)
        {
            if (count > 0)
                m_Builder.Append(' ', count);
        }

        public void AppendLine(string value)
        {
            TryAppendIndentation();
            if (!string.IsNullOrEmpty(value))
                m_Builder.Append(value);
            AppendNewLine();
        }

        [StringFormatMethod("formatString")]
        public void AppendLine(string formatString, params object[] args)
        {
            TryAppendIndentation();
            m_Builder.AppendFormat(CultureInfo.InvariantCulture, formatString, args);
            AppendNewLine();
        }

        public void AppendLines(string lines)
        {
            if (string.IsNullOrEmpty(lines))
                return;
            int start = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == '\n')
                {
                    int len = i - start;
                    if (len > 0 && lines[start + len - 1] == '\r')
                        len--;
                    TryAppendIndentation();
                    if (len > 0)
                        m_Builder.Append(lines, start, len);
                    AppendNewLine();
                    start = i + 1;
                }
            }
            if (start < lines.Length)
            {
                TryAppendIndentation();
                m_Builder.Append(lines, start, lines.Length - start);
                AppendNewLine();
            }
        }

        public void AddLine(string v0)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2, string v3)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            m_Builder.Append(v3);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2, string v3, string v4)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            m_Builder.Append(v3);
            m_Builder.Append(v4);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2, string v3, string v4, string v5)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            m_Builder.Append(v3);
            m_Builder.Append(v4);
            m_Builder.Append(v5);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2, string v3, string v4, string v5, string v6)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            m_Builder.Append(v3);
            m_Builder.Append(v4);
            m_Builder.Append(v5);
            m_Builder.Append(v6);
            AppendNewLine();
        }

        public void AddLine(string v0, string v1, string v2, string v3, string v4, string v5, string v6, string v7)
        {
            TryAppendIndentation();
            m_Builder.Append(v0);
            m_Builder.Append(v1);
            m_Builder.Append(v2);
            m_Builder.Append(v3);
            m_Builder.Append(v4);
            m_Builder.Append(v5);
            m_Builder.Append(v6);
            m_Builder.Append(v7);
            AppendNewLine();
        }

        public void IncreaseIndent() => m_IndentationLevel++;
        public void IncreaseIndent(int level) => m_IndentationLevel += level;
        public void DecreaseIndent() => m_IndentationLevel = Math.Max(0, m_IndentationLevel - 1);
        public void DecreaseIndent(int level) => m_IndentationLevel = Math.Max(0, m_IndentationLevel - level);

        public IDisposable IndentScope() => new Scope(this, false, false);
        public IDisposable BlockScope() => new Scope(this, true, false);
        public IDisposable BlockSemicolonScope() => new Scope(this, true, true);

        public void Concat(ShaderStringBuilder other)
        {
            if (other == null || other.m_Builder == null || other.m_Builder.Length == 0)
                return;
            m_Builder.Append(other.m_Builder);
            m_NeedsIndent = m_Builder.Length > 0 && m_Builder[m_Builder.Length - 1] == '\n';
        }

        public void Replace(string oldValue, string newValue, int start, int end)
        {
            if (m_Builder == null || string.IsNullOrEmpty(oldValue))
                return;
            int s = Math.Max(0, start);
            int len = Math.Max(0, Math.Min(end, m_Builder.Length) - s);
            if (len > 0)
                m_Builder.Replace(oldValue, newValue ?? string.Empty, s, len);
        }

        public void ReplaceInCurrentMapping(string oldValue, string newValue)
        {
            if (m_Builder == null || string.IsNullOrEmpty(oldValue))
                return;
            m_Builder.Replace(oldValue, newValue ?? string.Empty);
        }

        public string ToCodeBlock() => ToString();
        public override string ToString() => m_Builder != null ? m_Builder.ToString() : string.Empty;
        public string ToString(int startIndex, int length) => m_Builder != null ? m_Builder.ToString(startIndex, length) : string.Empty;

        public void Dispose()
        {
            if (m_Builder != null)
            {
                var pool = GetPool();
                if (pool.Count < 16 && m_Builder.Capacity <= 262144)
                {
                    m_Builder.Clear();
                    pool.Push(m_Builder);
                }
                m_Builder = null;
            }
        }

        private sealed class Scope : IDisposable
        {
            private readonly ShaderStringBuilder m_Builder;
            private readonly bool m_Braces;
            private readonly bool m_Semicolon;
            private bool m_Disposed;

            public Scope(ShaderStringBuilder builder, bool braces, bool semicolon)
            {
                m_Builder = builder;
                m_Braces = braces;
                m_Semicolon = semicolon;
                if (m_Braces)
                    m_Builder.AppendLine("{");
                m_Builder.IncreaseIndent();
            }

            public void Dispose()
            {
                if (m_Disposed)
                    return;
                m_Disposed = true;
                m_Builder.DecreaseIndent();
                if (m_Braces)
                    m_Builder.AppendLine(m_Semicolon ? "};" : "}");
            }
        }
    }
}
