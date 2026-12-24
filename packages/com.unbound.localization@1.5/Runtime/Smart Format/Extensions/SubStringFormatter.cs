// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class SubStringFormatter : FormatterBase
    {
        public enum SubStringOutOfRangeBehavior
        {
            ReturnEmptyString = 0,
            ReturnStartIndexToEndOfString = 1,
            ThrowException = 2,
        }

        private static readonly string[] k_DefaultNames = { "substr" };

        [SerializeField]
        private char m_ParameterDelimiter = ',';

        [SerializeField]
        private string m_NullDisplayString = string.Empty;

        [SerializeField]
        private SubStringOutOfRangeBehavior m_OutOfRangeBehavior = SubStringOutOfRangeBehavior.ReturnEmptyString;

        public override string[] DefaultNames => k_DefaultNames;

        public char ParameterDelimiter
        {
            get => m_ParameterDelimiter;
            set => m_ParameterDelimiter = value;
        }

        public string NullDisplayString
        {
            get => m_NullDisplayString;
            set => m_NullDisplayString = value;
        }

        public SubStringOutOfRangeBehavior OutOfRangeBehavior
        {
            get => m_OutOfRangeBehavior;
            set => m_OutOfRangeBehavior = value;
        }

        public SubStringFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            string opts = formattingInfo.FormatterOptions;
            if (string.IsNullOrEmpty(opts))
                return false;

            if (formattingInfo.CurrentValue == null)
            {
                formattingInfo.Write(m_NullDisplayString ?? string.Empty);
                return true;
            }

            string text = formattingInfo.CurrentValue.ToString() ?? string.Empty;
            char delim = m_ParameterDelimiter == '\0' ? ',' : m_ParameterDelimiter;
            string[] parts = opts.Split(delim);
            if (parts.Length < 1 || !int.TryParse(parts[0].Trim(), out int start))
                return false;

            if (start < 0)
                start = text.Length + start;

            if (start < 0 || start >= text.Length)
            {
                if (m_OutOfRangeBehavior == SubStringOutOfRangeBehavior.ThrowException)
                    throw new ArgumentOutOfRangeException(nameof(start));
                formattingInfo.Write(string.Empty);
                return true;
            }

            if (parts.Length == 1)
            {
                formattingInfo.Write(text.Substring(start));
                return true;
            }

            if (!int.TryParse(parts[1].Trim(), out int length))
                return false;

            if (length < 0)
                length = Math.Max(0, (text.Length - start) + length);

            if (start + length > text.Length)
            {
                switch (m_OutOfRangeBehavior)
                {
                    case SubStringOutOfRangeBehavior.ThrowException:
                        throw new ArgumentOutOfRangeException(nameof(length));
                    case SubStringOutOfRangeBehavior.ReturnStartIndexToEndOfString:
                        formattingInfo.Write(text.Substring(start));
                        return true;
                    default:
                        formattingInfo.Write(string.Empty);
                        return true;
                }
            }

            formattingInfo.Write(text.Substring(start, length));
            return true;
        }
    }
}
