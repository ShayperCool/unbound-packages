// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Text.RegularExpressions;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class IsMatchFormatter : FormatterBase, IFormatterLiteralExtractor
    {
        private static readonly string[] k_DefaultNames = { "ismatch" };

        public override string[] DefaultNames => k_DefaultNames;

        public RegexOptions RegexOptions { get; set; }

        public IsMatchFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            string pattern = formattingInfo.FormatterOptions;
            var format = formattingInfo.Format;
            if (string.IsNullOrEmpty(pattern) || format == null)
                return false;

            var parts = format.Split('|');
            if (parts.Count != 2)
                return false;

            string text = formattingInfo.CurrentValue?.ToString() ?? string.Empty;
            bool match = Regex.IsMatch(text, pattern, RegexOptions);
            formattingInfo.Write(match ? parts[0] : parts[1], formattingInfo.CurrentValue);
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
