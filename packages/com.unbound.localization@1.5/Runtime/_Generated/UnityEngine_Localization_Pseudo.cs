// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Text;

namespace UnityEngine.Localization.Pseudo
{
    public abstract partial class MessageFragment
    {
        protected string m_OriginalString = string.Empty;
        protected int m_StartIndex;
        protected int m_EndIndex;

        public Message Message { get; internal set; }

        public virtual int Length => m_EndIndex - m_StartIndex;

        public virtual char this[int index] => m_OriginalString[m_StartIndex + index];

        internal virtual void Initialize(string original, int start, int end, Message message = null)
        {
            Message = message;
            m_OriginalString = original ?? string.Empty;
            m_StartIndex = Math.Max(0, start);
            m_EndIndex = Math.Min(m_OriginalString.Length, Math.Max(m_StartIndex, end));
        }

        public ReadOnlyMessageFragment CreateReadonlyTextFragment(int start, int end)
        {
            var f = new ReadOnlyMessageFragment();
            f.Initialize(m_OriginalString, m_StartIndex + start, m_StartIndex + end, Message);
            return f;
        }

        public WritableMessageFragment CreateTextFragment(int start, int end)
        {
            var f = new WritableMessageFragment();
            f.Initialize(m_OriginalString, m_StartIndex + start, m_StartIndex + end, Message);
            return f;
        }

        public virtual void BuildMessage(StringBuilder builder)
        {
            if (builder != null && m_EndIndex > m_StartIndex)
                builder.Append(m_OriginalString, m_StartIndex, m_EndIndex - m_StartIndex);
        }

        public override string ToString()
        {
            return m_EndIndex > m_StartIndex ? m_OriginalString.Substring(m_StartIndex, m_EndIndex - m_StartIndex) : string.Empty;
        }
    }

    public partial class ReadOnlyMessageFragment : MessageFragment
    {
        public string Text => ToString();

        public ReadOnlyMessageFragment() { }
    }

    public partial class WritableMessageFragment : MessageFragment
    {
        private readonly StringBuilder m_Builder = new StringBuilder();

        public string Text
        {
            get => m_Builder.ToString();
            set => SetText(value);
        }

        public override int Length => m_Builder.Length;

        public new char this[int index]
        {
            get => m_Builder[index];
            set => m_Builder[index] = value;
        }

        public WritableMessageFragment() { }

        internal override void Initialize(string original, int start, int end, Message message = null)
        {
            base.Initialize(original, start, end, message);
            m_Builder.Clear();
            if (m_EndIndex > m_StartIndex)
                m_Builder.Append(m_OriginalString, m_StartIndex, m_EndIndex - m_StartIndex);
        }

        public void SetText(string text)
        {
            m_Builder.Clear();
            if (!string.IsNullOrEmpty(text))
                m_Builder.Append(text);
        }

        public void Append(char c) => m_Builder.Append(c);
        public void Append(string s) => m_Builder.Append(s);
        public void Insert(int index, string s) => m_Builder.Insert(index, s);
        public void Insert(int index, char c) => m_Builder.Insert(index, c);

        public override void BuildMessage(StringBuilder builder)
        {
            builder?.Append(m_Builder);
        }

        public override string ToString() => m_Builder.ToString();
    }
}
