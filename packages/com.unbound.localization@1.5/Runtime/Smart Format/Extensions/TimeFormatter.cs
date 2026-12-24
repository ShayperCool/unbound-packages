// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Utilities;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class TimeFormatter : FormatterBase
    {
        private static readonly string[] k_DefaultNames = { "timespan", "time", "" };

        [SerializeField]
        private TimeSpanFormatOptions m_DefaultFormatOptions;

        public override string[] DefaultNames => k_DefaultNames;

        public TimeSpanFormatOptions DefaultFormatOptions
        {
            get => m_DefaultFormatOptions;
            set => m_DefaultFormatOptions = value;
        }

        public string DefaultTwoLetterISOLanguageName { get; set; } = "en";

        public TimeFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            if (formattingInfo.CurrentValue is not TimeSpan ts)
                return false;

            string formatterName = formattingInfo.Placeholder?.FormatterName ?? string.Empty;
            string formatText = formattingInfo.Format != null ? formattingInfo.Format.GetLiteralText() : string.Empty;
            string options = !string.IsNullOrEmpty(formattingInfo.FormatterOptions) ? formattingInfo.FormatterOptions : formatText;

            // When invoked unnamed (""), let DefaultFormatter handle standard TimeSpan format strings like "mm\:ss", "c", "g", "G", or empty
            if (string.IsNullOrEmpty(formatterName))
            {
                if (string.IsNullOrEmpty(options) || !LooksLikeSmartTimeOptions(options))
                    return false;
            }

            bool abbr = options.IndexOf("abbr", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        options.IndexOf("short", StringComparison.OrdinalIgnoreCase) >= 0;

            var parts = new List<string>(4);
            TimeSpan abs = ts.Duration();
            if (abs.Days > 0)
                parts.Add(abbr ? $"{abs.Days}d" : (abs.Days == 1 ? "1 day" : $"{abs.Days} days"));
            if (abs.Hours > 0)
                parts.Add(abbr ? $"{abs.Hours}h" : (abs.Hours == 1 ? "1 hour" : $"{abs.Hours} hours"));
            if (abs.Minutes > 0)
                parts.Add(abbr ? $"{abs.Minutes}m" : (abs.Minutes == 1 ? "1 minute" : $"{abs.Minutes} minutes"));
            if (abs.Seconds > 0 || parts.Count == 0)
                parts.Add(abbr ? $"{abs.Seconds}s" : (abs.Seconds == 1 ? "1 second" : $"{abs.Seconds} seconds"));

            formattingInfo.Write(string.Join(" ", parts));
            return true;
        }

        private static bool LooksLikeSmartTimeOptions(string opts)
        {
            return opts.IndexOf("auto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("short", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("abbr", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("noless", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("hour", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("min", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("sec", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("day", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   opts.IndexOf("week", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
