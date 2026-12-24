// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;

namespace UnityEngine.Localization.Pseudo
{
    public partial class Message
    {
        private readonly List<MessageFragment> m_Fragments = new List<MessageFragment>();
        private string m_Original = string.Empty;

        public List<MessageFragment> Fragments => m_Fragments;

        public string Original => m_Original;

        public int Length
        {
            get
            {
                int total = 0;
                for (int i = 0; i < m_Fragments.Count; i++)
                {
                    if (m_Fragments[i] != null)
                        total += m_Fragments[i].Length;
                }
                return total;
            }
        }

        public Message() { }

        internal void Initialize(string original)
        {
            m_Original = original ?? string.Empty;
            m_Fragments.Clear();
            if (m_Original.Length > 0)
                m_Fragments.Add(CreateTextFragment(m_Original));
        }

        public ReadOnlyMessageFragment CreateReadonlyTextFragment(string original)
        {
            var f = new ReadOnlyMessageFragment();
            f.Initialize(original ?? string.Empty, 0, (original ?? string.Empty).Length);
            return f;
        }

        public ReadOnlyMessageFragment CreateReadonlyTextFragment(string original, int start, int end)
        {
            var f = new ReadOnlyMessageFragment();
            f.Initialize(original ?? string.Empty, start, end);
            return f;
        }

        public WritableMessageFragment CreateTextFragment(string original)
        {
            var f = new WritableMessageFragment();
            f.Initialize(original ?? string.Empty, 0, (original ?? string.Empty).Length);
            return f;
        }

        public WritableMessageFragment CreateTextFragment(string original, int start, int end)
        {
            var f = new WritableMessageFragment();
            f.Initialize(original ?? string.Empty, start, end);
            return f;
        }

        public void ReleaseFragment(MessageFragment fragment) { }

        public void ReplaceFragment(MessageFragment original, MessageFragment replacement)
        {
            int idx = m_Fragments.IndexOf(original);
            if (idx >= 0)
                m_Fragments[idx] = replacement;
        }

        public override string ToString()
        {
            if (m_Fragments.Count == 0)
                return string.Empty;
            if (m_Fragments.Count == 1)
                return m_Fragments[0]?.ToString() ?? string.Empty;
            var sb = new StringBuilder(Length);
            for (int i = 0; i < m_Fragments.Count; i++)
                m_Fragments[i]?.BuildMessage(sb);
            return sb.ToString();
        }
    }
}
