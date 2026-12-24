// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class Format : FormatItem
    {
        public Placeholder parent;
        private readonly List<FormatItem> m_Items = new List<FormatItem>();
        private char m_CachedSplitChar;
        private int m_CachedSplitMaxCount;
        private IList<Format> m_CachedSplits;

        public bool HasNested { get; set; }
        public List<FormatItem> Items => m_Items;

        public Format() { }

        public override void Clear()
        {
            base.Clear();
            parent = null;
            HasNested = false;
            m_Items.Clear();
            m_CachedSplits = null;
            m_CachedSplitChar = '\0';
            m_CachedSplitMaxCount = 0;
        }

        public void ReleaseToPool() { }

        public string GetLiteralText()
        {
            if (m_Items.Count == 0)
                return string.Empty;
            if (m_Items.Count == 1 && m_Items[0] is LiteralText single)
                return single.ToString();
            var sb = new StringBuilder();
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i] is LiteralText lit)
                    sb.Append(lit.ToString());
            }
            return sb.ToString();
        }

        public int IndexOf(char search) => IndexOf(search, 0);

        public int IndexOf(char search, int startIndex)
        {
            int relStart = this.startIndex + startIndex;
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i] is not LiteralText lit)
                    continue;
                if (lit.endIndex <= relStart)
                    continue;
                int s = Math.Max(lit.startIndex, relStart);
                int idx = baseString.IndexOf(search, s, lit.endIndex - s);
                if (idx >= 0)
                    return idx - this.startIndex;
            }
            return -1;
        }

        public Format Substring(int startIndex)
        {
            return Substring(startIndex, (endIndex - this.startIndex) - startIndex);
        }

        public Format Substring(int startIndex, int length)
        {
            int absStart = this.startIndex + startIndex;
            int absEnd = absStart + length;
            var sub = new Format();
            sub.Init(SmartSettings, parent, baseString, absStart, absEnd);
            sub.parent = parent;

            for (int i = 0; i < m_Items.Count; i++)
            {
                var item = m_Items[i];
                if (item.endIndex <= absStart)
                    continue;
                if (item.startIndex >= absEnd)
                    break;

                if (item is LiteralText lit)
                {
                    int cs = Math.Max(lit.startIndex, absStart);
                    int ce = Math.Min(lit.endIndex, absEnd);
                    if (cs == lit.startIndex && ce == lit.endIndex)
                    {
                        sub.Items.Add(lit);
                    }
                    else
                    {
                        var clipped = new LiteralText();
                        clipped.Init(SmartSettings, sub, baseString, cs, ce);
                        sub.Items.Add(clipped);
                    }
                }
                else
                {
                    sub.Items.Add(item);
                    sub.HasNested = true;
                }
            }

            return sub;
        }

        public IList<Format> Split(char search) => Split(search, -1);

        public IList<Format> Split(char search, int maxCount)
        {
            if (m_CachedSplits != null && m_CachedSplitChar == search && m_CachedSplitMaxCount == maxCount)
                return m_CachedSplits;

            var result = new List<Format>();
            int pos = 0;
            int totalLen = endIndex - startIndex;
            while (maxCount < 0 || result.Count < maxCount - 1)
            {
                int idx = IndexOf(search, pos);
                if (idx < 0)
                    break;
                result.Add(Substring(pos, idx - pos));
                pos = idx + 1;
            }
            result.Add(Substring(pos, totalLen - pos));

            m_CachedSplitChar = search;
            m_CachedSplitMaxCount = maxCount;
            m_CachedSplits = result;
            return result;
        }

        public override string ToString() => RawText;
    }
}
