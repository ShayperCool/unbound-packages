// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Core.Parsing;
using UnityEngine.Localization.SmartFormat.Core.Settings;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class ListFormatter : FormatterBase, IFormatterLiteralExtractor, ISource
    {
        private static readonly string[] k_DefaultNames = { "list", "l", "" };

        [SerializeField]
        [SerializeReference]
        private SmartSettings m_SmartSettings;

        [NonSerialized]
        private int m_CollectionIndex = -1;

        public override string[] DefaultNames => k_DefaultNames;

        public ListFormatter(SmartFormatter formatter)
        {
            m_SmartSettings = formatter?.Settings;
        }

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            object current = selectorInfo.CurrentValue;
            string selector = selectorInfo.SelectorText;

            if (selector == "index" && m_CollectionIndex >= 0)
            {
                selectorInfo.Result = m_CollectionIndex;
                return true;
            }

            if (selectorInfo.SelectorIndex > 0 && current is IList list && int.TryParse(selector, out int idx))
            {
                if (idx >= 0 && idx < list.Count)
                {
                    selectorInfo.Result = list[idx];
                    return true;
                }
            }

            return false;
        }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            object current = formattingInfo.CurrentValue;

            if (format == null || current == null || current is string)
                return false;

            if (current is not IEnumerable enumerable)
                return false;

            IList items;
            if (current is IList existingList)
            {
                items = existingList;
            }
            else
            {
                var temp = new List<object>();
                foreach (var x in enumerable)
                    temp.Add(x);
                items = temp;
            }

            var parameters = format.Split('|', 4);
            Format itemFormat = parameters[0];
            string spacer = parameters.Count >= 2 ? parameters[1].GetLiteralText() : string.Empty;
            string lastSpacer = parameters.Count >= 3 ? parameters[2].GetLiteralText() : spacer;
            string twoSpacer = parameters.Count >= 4 ? parameters[3].GetLiteralText() : lastSpacer;

            int count = items.Count;
            int prevIndex = m_CollectionIndex;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    m_CollectionIndex = i;
                    if (i > 0)
                    {
                        if (count == 2)
                            formattingInfo.Write(twoSpacer);
                        else if (i == count - 1)
                            formattingInfo.Write(lastSpacer);
                        else
                            formattingInfo.Write(spacer);
                    }
                    formattingInfo.Write(itemFormat, items[i]);
                }
            }
            finally
            {
                m_CollectionIndex = prevIndex;
            }

            return true;
        }

        public void WriteAllLiterals(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return;
            var parts = format.Split('|');
            for (int i = 0; i < parts.Count; i++)
                formattingInfo.Write(parts[i], null);
        }
    }
}
