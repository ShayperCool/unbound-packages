// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Settings;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public abstract partial class FormatItem
    {
        protected SmartSettings SmartSettings;
        public string baseString;
        public int startIndex;
        public int endIndex;
        protected string m_RawText;

        public FormatItem Parent { get; private set; }

        public string RawText
        {
            get
            {
                if (m_RawText == null && baseString != null)
                {
                    int len = endIndex - startIndex;
                    m_RawText = len > 0 ? baseString.Substring(startIndex, len) : string.Empty;
                }
                return m_RawText ?? string.Empty;
            }
        }

        public void Init(SmartSettings smartSettings, FormatItem parent, int startIndex)
        {
            Init(smartSettings, parent, parent?.baseString, startIndex, startIndex);
        }

        public void Init(SmartSettings smartSettings, FormatItem parent, int startIndex, int endIndex)
        {
            Init(smartSettings, parent, parent?.baseString, startIndex, endIndex);
        }

        public void Init(SmartSettings smartSettings, FormatItem parent, string baseString, int startIndex, int endIndex)
        {
            SmartSettings = smartSettings;
            Parent = parent;
            this.baseString = baseString;
            this.startIndex = startIndex;
            this.endIndex = endIndex;
            m_RawText = null;
        }

        public virtual void Clear()
        {
            SmartSettings = null;
            Parent = null;
            baseString = null;
            startIndex = 0;
            endIndex = 0;
            m_RawText = null;
        }

        public IEnumerable<char> ToEnumerable()
        {
            if (baseString == null)
                yield break;
            for (int i = startIndex; i < endIndex; i++)
                yield return baseString[i];
        }

        public override string ToString() => RawText;
    }
}
