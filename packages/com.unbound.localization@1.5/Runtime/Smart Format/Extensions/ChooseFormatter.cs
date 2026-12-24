// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class ChooseFormatter : FormatterBase, IFormatterLiteralExtractor
    {
        private static readonly string[] k_DefaultNames = { "choose", "c" };

        [SerializeField]
        private char m_SplitChar = '|';

        public override string[] DefaultNames => k_DefaultNames;

        public char SplitChar
        {
            get => m_SplitChar;
            set => m_SplitChar = value;
        }

        public ChooseFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            string optionsStr = formattingInfo.FormatterOptions;
            var format = formattingInfo.Format;
            if (string.IsNullOrEmpty(optionsStr) || format == null)
                return false;

            char split = m_SplitChar == '\0' ? '|' : m_SplitChar;
            string[] chooseOptions = optionsStr.Split(split);
            var chooseFormats = format.Split(split);

            if (chooseFormats.Count < chooseOptions.Length)
                throw formattingInfo.FormattingException("Not enough choose format options.");

            object current = formattingInfo.CurrentValue;
            string currentStr = current != null ? current.ToString() : "null";
            var cmp = formattingInfo.FormatDetails?.Settings?.GetCaseSensitivityComparison() ?? StringComparison.Ordinal;

            int chosenIndex = -1;
            for (int i = 0; i < chooseOptions.Length; i++)
            {
                if (string.Equals(chooseOptions[i], currentStr, cmp))
                {
                    chosenIndex = i;
                    break;
                }
            }

            if (chosenIndex < 0)
            {
                if (chooseFormats.Count > chooseOptions.Length)
                    chosenIndex = chooseFormats.Count - 1;
                else
                    throw formattingInfo.FormattingException($"\"{currentStr}\" is not a valid choose option.");
            }

            formattingInfo.Write(chooseFormats[chosenIndex], current);
            return true;
        }

        public void WriteAllLiterals(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return;
            char split = m_SplitChar == '\0' ? '|' : m_SplitChar;
            var parts = format.Split(split);
            for (int i = 0; i < parts.Count; i++)
                formattingInfo.Write(parts[i], null);
        }
    }
}
