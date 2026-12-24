// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class Selector : FormatItem
    {
        internal int operatorStart;
        internal int selectorIndex;
        private string m_Operator;

        public string Operator
        {
            get
            {
                if (m_Operator == null && baseString != null)
                {
                    int len = startIndex - operatorStart;
                    m_Operator = len > 0 ? baseString.Substring(operatorStart, len) : string.Empty;
                }
                return m_Operator ?? string.Empty;
            }
        }

        public int SelectorIndex => selectorIndex;

        public Selector() { }

        public override void Clear()
        {
            base.Clear();
            operatorStart = 0;
            selectorIndex = 0;
            m_Operator = null;
        }
    }
}
