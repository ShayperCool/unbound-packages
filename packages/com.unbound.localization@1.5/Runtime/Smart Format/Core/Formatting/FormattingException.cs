// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Core.Parsing;

namespace UnityEngine.Localization.SmartFormat.Core.Formatting
{
    public partial class FormattingException : Exception
    {
        public FormatItem ErrorItem { get; }
        public string Format { get; }
        public int Index { get; }
        public string Issue { get; }

        public FormattingException(FormatItem errorItem, Exception formatException, int index)
            : base(formatException?.Message, formatException)
        {
            ErrorItem = errorItem;
            Format = errorItem?.baseString;
            Issue = formatException?.Message;
            Index = index;
        }

        public FormattingException(FormatItem errorItem, string issue, int index)
            : base(issue)
        {
            ErrorItem = errorItem;
            Format = errorItem?.baseString;
            Issue = issue;
            Index = index;
        }

        public override string Message =>
            $"Error parsing format string: {Issue} at {Index}";
    }
}
