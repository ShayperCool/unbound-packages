// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Globalization;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Utilities;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class PluralLocalizationFormatter : FormatterBase, IFormatterLiteralExtractor
    {
        private static readonly string[] k_DefaultNames = { "plural", "p", "" };

        [SerializeField]
        private string m_DefaultTwoLetterISOLanguageName = "en";

        public override string[] DefaultNames => k_DefaultNames;

        public string DefaultTwoLetterISOLanguageName
        {
            get => m_DefaultTwoLetterISOLanguageName;
            set => m_DefaultTwoLetterISOLanguageName = value;
        }

        public PluralLocalizationFormatter() { }

        protected virtual PluralRules.PluralRuleDelegate GetPluralRule(IFormattingInfo formattingInfo)
        {
            string lang = formattingInfo.FormatterOptions;
            if (!string.IsNullOrEmpty(lang))
            {
                int dash = lang.IndexOf('-');
                if (dash > 0)
                    lang = lang.Substring(0, dash);
                return PluralRules.GetPluralRule(lang);
            }

            if (formattingInfo.FormatDetails?.Provider is CultureInfo ci && !string.IsNullOrEmpty(ci.TwoLetterISOLanguageName))
                return PluralRules.GetPluralRule(ci.TwoLetterISOLanguageName);

            return PluralRules.GetPluralRule(string.IsNullOrEmpty(m_DefaultTwoLetterISOLanguageName) ? "en" : m_DefaultTwoLetterISOLanguageName);
        }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return false;

            // Do not steal unnamed conditional formats like {0:>=10?High|Low}
            bool isUnnamed = string.IsNullOrEmpty(formattingInfo.Placeholder?.FormatterName);
            if (isUnnamed && format.IndexOf('?') >= 0)
                return false;

            if (!TryConvertToDecimal(formattingInfo.CurrentValue, out decimal value))
                return false;

            var pluralWords = format.Split('|');
            if (pluralWords.Count <= 1)
                return false;

            var rule = GetPluralRule(formattingInfo);
            int idx = rule(value, pluralWords.Count);
            if (idx < 0 || idx >= pluralWords.Count)
                idx = pluralWords.Count - 1;

            formattingInfo.Write(pluralWords[idx], formattingInfo.CurrentValue);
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

        internal static bool TryConvertToDecimal(object obj, out decimal value)
        {
            switch (obj)
            {
                case int i: value = i; return true;
                case long l: value = l; return true;
                case float f:
                    if (float.IsNaN(f) || float.IsInfinity(f) || f <= (float)decimal.MinValue || f >= (float)decimal.MaxValue)
                    {
                        value = 0m;
                        return false;
                    }
                    value = (decimal)f;
                    return true;
                case double d:
                    if (double.IsNaN(d) || double.IsInfinity(d) || d <= (double)decimal.MinValue || d >= (double)decimal.MaxValue)
                    {
                        value = 0m;
                        return false;
                    }
                    value = (decimal)d;
                    return true;
                case decimal m: value = m; return true;
                case short s: value = s; return true;
                case ushort us: value = us; return true;
                case byte b: value = b; return true;
                case sbyte sb: value = sb; return true;
                case uint ui: value = ui; return true;
                case ulong ul: value = ul; return true;
                default:
                    value = 0m;
                    return false;
            }
        }
    }
}
