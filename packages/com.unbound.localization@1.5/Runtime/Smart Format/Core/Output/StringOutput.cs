// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Text;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Core.Output
{
    public partial class StringOutput : IOutput
    {
        private readonly StringBuilder m_Output;

        public StringOutput()
        {
            m_Output = new StringBuilder();
        }

        public StringOutput(int capacity)
        {
            m_Output = new StringBuilder(capacity);
        }

        public StringOutput(StringBuilder output)
        {
            m_Output = output ?? new StringBuilder();
        }

        public void SetCapacity(int capacity)
        {
            m_Output.EnsureCapacity(capacity);
        }

        public void Clear()
        {
            m_Output.Clear();
        }

        public void Write(string text, IFormattingInfo formattingInfo)
        {
            if (text != null)
                m_Output.Append(text);
        }

        public void Write(string text, int startIndex, int length, IFormattingInfo formattingInfo)
        {
            if (text != null && length > 0)
                m_Output.Append(text, startIndex, length);
        }

        public override string ToString() => m_Output.ToString();
    }
}
